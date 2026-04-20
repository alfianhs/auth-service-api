using AuthService.Api.Common.Results;
using AuthService.Api.Common.Utilities;
using AuthService.Api.Configurations;
using AuthService.Api.Infrastructure.Database;
using AuthService.Api.Infrastructure.Services;
using AuthService.Api.Modules.Auth.DTOs;
using AuthService.Api.Modules.Auth.Emails.Models;
using AuthService.Api.Modules.Auth.Entities;
using AuthService.Api.Modules.Users.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using UserDto = AuthService.Api.Modules.Users.DTOs;

namespace AuthService.Api.Modules.Auth.Services;

public interface IAuthService
{
    Task<ServiceResult<UserDto.DetailResponseDto?>> RegisterAsync(RegisterRequestDto request);
    Task<ServiceResult<UserDto.DetailResponseDto?>> VerifyEmailAsync(string token);
    Task<ServiceResult<LoginResponseDto?>> LoginAsync(LoginRequestDto request);
    Task<ServiceResult<UserDto.DetailResponseDto?>> GetMeAsync(string token);
    Task<ServiceResult<LoginResponseDto?>> RefreshTokenAsync(RefreshTokenRequestDto request);
    Task<ServiceResult<object?>> PasswordRecoveryAsync(PasswordRecoveryRequestDto request);
    Task<ServiceResult<UserDto.DetailResponseDto?>> ResetPasswordAsync(ResetPasswordRequestDto request);
    Task<ServiceResult<object?>> LogoutAsync(string token);
}

public class AuthService : IAuthService
{
    private readonly AppDbContext _dbContext;
    private readonly IEmailTemplateRendererService _emailTemplateRendererService;
    private readonly string _frontEndUrl;
    private readonly IEmailSmtpService _emailSmtpService;
    private readonly IEmailJobQueueService _emailJobQueueService;
    private readonly IJwtService _jwtService;
    private readonly IRefreshTokenService _refreshTokenService;

    public AuthService(
        AppDbContext dbContext,
        IJwtService jwtService,
        IEmailTemplateRendererService emailTemplateRendererService,
        IOptions<AppConfiguration> appConfiguration,
        IEmailSmtpService emailSmtpService,
        IEmailJobQueueService backgroundJobQueueService,
        IRefreshTokenService refreshTokenService
    )
    {
        _dbContext = dbContext;
        _jwtService = jwtService;
        _emailTemplateRendererService = emailTemplateRendererService;
        _frontEndUrl = appConfiguration.Value.FrontEndUrl;
        _emailSmtpService = emailSmtpService;
        _emailJobQueueService = backgroundJobQueueService;
        _refreshTokenService = refreshTokenService;
    }

    public async Task<ServiceResult<UserDto.DetailResponseDto?>> RegisterAsync(RegisterRequestDto request)
    {
        bool isUserExist = await _dbContext.Users.Where(x => x.Email == request.Email && x.DeletedAt == null).AnyAsync();
        if (isUserExist)
        {
            return ServiceResult<UserDto.DetailResponseDto?>.Failure("User with this Email already exists");
        }

        // Create user
        User newUser = new User
        {
            Name = request.Name,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            IsEmailVerified = false
        };
        _dbContext.Users.Add(newUser);

        // Create email verification
        string verificationToken = RandomGeneratorUtility.GenerateRandomString(64);
        EmailVerification emailVerification = new EmailVerification
        {
            UserId = newUser.Id,
            Token = verificationToken,
            ExpiredAt = DateTime.UtcNow.AddMinutes(15) // Token valid for 15 minutes
        };
        _dbContext.EmailVerifications.Add(emailVerification);

        // Save changes
        await _dbContext.SaveChangesAsync();

        // Send verification email in bg
        await _emailJobQueueService.QueueAsync(async (smtp, cancellationToken) =>
        {
            VerifyEmailTemplateModel emailModel = new VerifyEmailTemplateModel
            {
                UserName = newUser.Name,
                VerificationUrl = $"{_frontEndUrl}/verify-email?token={emailVerification.Token}"
            };

            // Render email template
            string emailBody = await _emailTemplateRendererService.RenderTemplateAsync(emailModel, "Modules/Auth/Emails/Templates/VerifyEmailTemplate");

            // Build email message
            var emailMessage = await _emailSmtpService.CreateEmailMessageAsync(new EmailSmtpRequestDto
            {
                To = new List<string> { newUser.Email },
                Subject = "Verify your email",
                HtmlBody = emailBody
            });

            // Send email
            await smtp.SendAsync(emailMessage, cancellationToken);
        });

        return ServiceResult<UserDto.DetailResponseDto?>.Success(new UserDto.DetailResponseDto
        {
            Id = newUser.Id,
            Name = newUser.Name,
            Email = newUser.Email,
            IsEmailVerified = newUser.IsEmailVerified,
            CreatedAt = newUser.CreatedAt,
            UpdatedAt = newUser.UpdatedAt
        });
    }

    public async Task<ServiceResult<UserDto.DetailResponseDto?>> VerifyEmailAsync(string token)
    {
        // Find email verification by token
        EmailVerification? emailVerification = await _dbContext.EmailVerifications.Where(x => x.Token == token && x.DeletedAt == null).FirstOrDefaultAsync();
        if (emailVerification == null)
        {
            return ServiceResult<UserDto.DetailResponseDto?>.Failure("Invalid token");
        }

        // Check if token is expired
        if (emailVerification.ExpiredAt < DateTime.UtcNow)
        {
            return ServiceResult<UserDto.DetailResponseDto?>.Failure("Token has expired");
        }

        // Check if token has been used
        if (emailVerification.UsedAt != null)
        {
            return ServiceResult<UserDto.DetailResponseDto?>.Failure("Token has already been used");
        }

        // Check if user exists
        User? user = await _dbContext.Users.Where(x => x.Id == emailVerification.UserId).FirstOrDefaultAsync();
        if (user == null)
        {
            return ServiceResult<UserDto.DetailResponseDto?>.Failure("User not found");
        }

        // Mark token as used
        DateTime now = DateTime.UtcNow;
        emailVerification.UsedAt = now;
        emailVerification.UpdatedAt = now;

        // Mark user's email as verified
        user.IsEmailVerified = true;
        user.EmailVerifiedAt = now;
        user.UpdatedAt = now;

        // Save changes
        await _dbContext.SaveChangesAsync();

        return ServiceResult<UserDto.DetailResponseDto?>.Success(new UserDto.DetailResponseDto{
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            IsEmailVerified = user.IsEmailVerified,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        });
    }

    public async Task<ServiceResult<LoginResponseDto?>> LoginAsync(LoginRequestDto request)
    {
        // Check if user with email exists
        User? user = await _dbContext.Users.AsNoTracking().Where(x => x.Email == request.Email && x.DeletedAt == null).FirstOrDefaultAsync();
        if (user == null)
        {
            return ServiceResult<LoginResponseDto?>.Failure("Invalid Email or Password");
        }

        // Check if user's email is verified
        if (!user.IsEmailVerified)
        {
            return ServiceResult<LoginResponseDto?>.Failure("Email is not verified");
        }

        // Check if password is correct
        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return ServiceResult<LoginResponseDto?>.Failure("Invalid Email or Password");
        }

        DateTime now = DateTime.UtcNow;

        // Create Refresh Token
        (string rawRefreshToken, DateTime refreshTokenExpiry) = _refreshTokenService.GenerateRawTokenWithExpiry(now);
        RefreshToken refreshToken = new RefreshToken
        {
            UserId = user.Id,
            Token = _refreshTokenService.HashToken(rawRefreshToken),
            ExpiredAt = refreshTokenExpiry
        };
        _dbContext.RefreshTokens.Add(refreshToken);

        // Save changes
        await _dbContext.SaveChangesAsync();

        return ServiceResult<LoginResponseDto?>.Success(new LoginResponseDto
        {
            AccessToken = _jwtService.GenerateToken(user.Id, now),
            RefreshToken = rawRefreshToken,
            ExpiredAt = _jwtService.GetTokenExpiredAt(now),
            User = new UserDto.DetailResponseDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                IsEmailVerified = user.IsEmailVerified,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt
            }
        });
    }

    public async Task<ServiceResult<UserDto.DetailResponseDto?>> GetMeAsync(string token)
    {
        Guid? userId = _jwtService.GetUserIdByToken(token);
        if (userId == null)
        {
            return ServiceResult<UserDto.DetailResponseDto?>.Failure("Invalid token");
        }

        User? user = await _dbContext.Users.AsNoTracking().Where(x => x.Id == userId && x.DeletedAt == null).FirstOrDefaultAsync();
        if (user == null)
        {
            return ServiceResult<UserDto.DetailResponseDto?>.Failure("User not found");
        }

        return ServiceResult<UserDto.DetailResponseDto?>.Success(new UserDto.DetailResponseDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            IsEmailVerified = user.IsEmailVerified,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        });
    }

    public async Task<ServiceResult<LoginResponseDto?>> RefreshTokenAsync(RefreshTokenRequestDto request)
    {
        string hashedToken = _refreshTokenService.HashToken(request.Token);
        RefreshToken? existingRefreshToken = await _dbContext.RefreshTokens.Where(x => x.Token == hashedToken && x.DeletedAt == null).FirstOrDefaultAsync();
        if (existingRefreshToken == null || existingRefreshToken.ExpiredAt < DateTime.UtcNow)
        {
            return ServiceResult<LoginResponseDto?>.Failure("Invalid refresh token");
        }

        // Detect if refresh token has been revoked
        if (existingRefreshToken.RevokedAt != null)
        {
            // Revoke all user's refresh tokens (possible token reuse detected)
            List<RefreshToken> userRefreshTokens = await _dbContext.RefreshTokens.Where(x => x.UserId == existingRefreshToken.UserId && x.DeletedAt == null).ToListAsync();
            foreach (var refreshToken in userRefreshTokens)
            {
                refreshToken.RevokedAt = DateTime.UtcNow;
                refreshToken.UpdatedAt = DateTime.UtcNow;
            }

            // Save changes
            await _dbContext.SaveChangesAsync();
            return ServiceResult<LoginResponseDto?>.Failure("Invalid refresh token");
        }

        User? user = await _dbContext.Users.AsNoTracking().Where(x => x.Id == existingRefreshToken.UserId && x.DeletedAt == null).FirstOrDefaultAsync();
        if (user == null)
        {
            return ServiceResult<LoginResponseDto?>.Failure("User not found");
        }

        DateTime now = DateTime.UtcNow;

        // Rotate refresh token
        (string newRawRefreshToken, DateTime newRefreshTokenExpiry) = _refreshTokenService.GenerateRawTokenWithExpiry(now);
        existingRefreshToken.RevokedAt = now;
        existingRefreshToken.ReplacedByToken = _refreshTokenService.HashToken(newRawRefreshToken);
        existingRefreshToken.UpdatedAt = now;

        // Create new refresh token
        RefreshToken newRefreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            Token = _refreshTokenService.HashToken(newRawRefreshToken),
            ExpiredAt = newRefreshTokenExpiry
        };
        _dbContext.RefreshTokens.Add(newRefreshTokenEntity);

        // Save changes
        await _dbContext.SaveChangesAsync();

        return ServiceResult<LoginResponseDto?>.Success(new LoginResponseDto
        {
            AccessToken = _jwtService.GenerateToken(user.Id, now),
            RefreshToken = newRawRefreshToken,
            ExpiredAt = _jwtService.GetTokenExpiredAt(now),
            User = new UserDto.DetailResponseDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                IsEmailVerified = user.IsEmailVerified,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt
            }
        });
    }

    public async Task<ServiceResult<object?>> PasswordRecoveryAsync(PasswordRecoveryRequestDto request)
    {
        User? user = await _dbContext.Users.AsNoTracking().Where(x => x.Email == request.Email && x.DeletedAt == null).FirstOrDefaultAsync();
        if (user == null)
        {
            return ServiceResult<object?>.Failure("User with this email not found");
        }

        // Rate limit check: max 3 requests in last 15 minutes
        DateTime windowStart = DateTime.UtcNow.AddMinutes(-15);
        int recentAttempts = await _dbContext.PasswordResets
            .CountAsync(x => x.UserId == user.Id && x.CreatedAt >= windowStart && x.DeletedAt == null);

        if (recentAttempts >= 3)
            return ServiceResult<object?>.Failure("Too many recovery attempts. Please try again later.");

        // Generate password recovery token
        PasswordReset passwordReset = new PasswordReset
        {
            UserId = user.Id,
            Token = RandomGeneratorUtility.GenerateRandomString(64),
            ExpiredAt = DateTime.UtcNow.AddMinutes(15) // Token valid for 15 minutes
        };
        _dbContext.PasswordResets.Add(passwordReset);

        // Save changes
        await _dbContext.SaveChangesAsync();

        // Send password recovery email in bg
        await _emailJobQueueService.QueueAsync(async (smtp, cancellationToken) =>
        {
            PasswordRecoveryTemplateModel emailModel = new PasswordRecoveryTemplateModel
            {
                UserName = user.Name,
                Email = user.Email,
                ExpireMinutes = 15,
                RecoveryUrl = $"{_frontEndUrl}/reset-password?token={passwordReset.Token}"
            };

            // Render email template
            string emailBody = await _emailTemplateRendererService.RenderTemplateAsync(emailModel, "Modules/Auth/Emails/Templates/PasswordRecoveryTemplate");

            // Build email message
            var emailMessage = await _emailSmtpService.CreateEmailMessageAsync(new EmailSmtpRequestDto
            {
                To = new List<string> { user.Email },
                Subject = "Password Recovery",
                HtmlBody = emailBody
            });

            // Send email
            await smtp.SendAsync(emailMessage, cancellationToken);
        });

        return ServiceResult<object?>.Success(null);
    }

    public async Task<ServiceResult<UserDto.DetailResponseDto?>> ResetPasswordAsync(ResetPasswordRequestDto request)
    {
        // Find password reset by token
        PasswordReset? passwordReset = await _dbContext.PasswordResets.Where(x => x.Token == request.Token && x.DeletedAt == null).FirstOrDefaultAsync();
        if (passwordReset == null)
        {
            return ServiceResult<UserDto.DetailResponseDto?>.Failure("Invalid token");
        }

        // Check if token is expired
        if (passwordReset.ExpiredAt < DateTime.UtcNow)
        {
            return ServiceResult<UserDto.DetailResponseDto?>.Failure("Token has expired");
        }

        // Check if token has been used
        if (passwordReset.UsedAt != null)
        {
            return ServiceResult<UserDto.DetailResponseDto?>.Failure("Token has already been used");
        }

        // Check if user exists
        User? user = await _dbContext.Users.Where(x => x.Id == passwordReset.UserId).FirstOrDefaultAsync();
        if (user == null)
        {
            return ServiceResult<UserDto.DetailResponseDto?>.Failure("User not found");
        }

        // Delete all existing password reset tokens for this user
        List<PasswordReset> userPasswordResets = await _dbContext.PasswordResets.Where(x => x.UserId == user.Id && x.DeletedAt == null && x.Id != passwordReset.Id).ToListAsync();
        foreach (var existingPasswordReset in userPasswordResets)
        {
            existingPasswordReset.DeletedAt = DateTime.UtcNow;
            existingPasswordReset.UpdatedAt = DateTime.UtcNow;
        }

        // Mark token as used
        DateTime now = DateTime.UtcNow;
        passwordReset.UsedAt = now;
        passwordReset.UpdatedAt = now;

        // Update user's password
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.UpdatedAt = now;

        // Save changes
        await _dbContext.SaveChangesAsync();

        return ServiceResult<UserDto.DetailResponseDto?>.Success(new UserDto.DetailResponseDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            IsEmailVerified = user.IsEmailVerified,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        });
    }

    public async Task<ServiceResult<object?>> LogoutAsync(string token)
    {
        Guid? userId = _jwtService.GetUserIdByToken(token);
        if (userId == null)
        {
            return ServiceResult<object?>.Failure("Invalid token");
        }

        List<RefreshToken> userRefreshTokens = await _dbContext.RefreshTokens.Where(x => x.UserId == userId && x.RevokedAt == null && x.DeletedAt == null).ToListAsync();
        foreach (var refreshToken in userRefreshTokens)
        {
            refreshToken.RevokedAt = DateTime.UtcNow;
            refreshToken.UpdatedAt = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync();
        return ServiceResult<object?>.Success(null);
    }
}