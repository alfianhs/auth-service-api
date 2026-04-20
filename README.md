# AuthService

A simple authentication backend API built with ASP.NET Core, featuring JWT authentication, refresh tokens, email verification, and password reset.

## Features

- JWT access token authentication
- Refresh token rotation
- Email verification on registration
- Password reset via email

## Tech Stack

- **ASP.NET Core** — Web API framework
- **Entity Framework Core** — ORM and database migrations
- **SQL Server** — Database
- **MailKit** — Email sending
- **FluentValidation** — Request validation

---

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- [SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) (or SQL Server Express)
- [Docker](https://www.docker.com/) _(optional)_
- [Make](https://www.gnu.org/software/make/) _(optional, for Makefile commands)_

---

## Getting Started

### 1. Clone the repository

```bash
git clone https://github.com/alfianhs/auth-service-api.git
cd auth-service-api
```

### 2. Configure environment

Copy the example config and fill in your values:

```bash
cp src/Api/appsettings.example.json src/Api/appsettings.json
```

Edit `src/Api/appsettings.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "Environment": "Development",
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost, 1433;Initial Catalog=your_db_name;User ID=sa;Password=your_db_password;TrustServerCertificate=True;Connection Timeout=30;"
  },
  "Jwt": {
    "Issuer": "AuthService",
    "Audience": "AuthService",
    "SecretKey": "secret-128-bit-key-here",
    "ExpiryInMinutes": 60
  },
  "RefreshToken": {
    "SecretKey": "secret-refresh",
    "ExpiryInDays": 7
  },
  "FrontEndUrl": "http://localhost:3000",
  "Email": {
    "Host": "smtp.example.com",
    "Port": 587,
    "Tls": true,
    "Auth": true,
    "From": "no-reply@example.com",
    "Username": "username",
    "Password": "password"
  }
}
```

### 3. Run database migrations

```bash
make migrate-up
```

Or without Make:

```bash
dotnet ef database update --context AppDbContext --project src/Api/Api.csproj
```

### 4. Run the API

```bash
make watch-api
```

Or without Make:

```bash
dotnet watch --project src/Api/Api.csproj
```

The API will be available at `http://localhost:5218`.
If the appsettings.json environment set to 'Development', You can access the swagger documentations at `http://localhost:5218/swagger/index.html`.

---

## Available Make Commands

| Command | Description |
|---|---|
| `make build-api` | Build the API project |
| `make watch-api` | Run the API in watch mode |
| `make migration name=MigrationName` | Add a new migration |
| `make migration-remove` | Remove the latest migration |
| `make migrate-up` | Apply all pending migrations |
| `make migrate-down target=MigrationName` | Rollback to a specific migration |

---

## Running with Docker

### 1. Build the image

```bash
docker build -t authservice .
```

### 2. Run the container

When your app runs inside Docker, `localhost` refers to the container itself — not your host machine. So you need a special address to reach SQL Server running on your PC.

**Windows / Mac** — use `host.docker.internal`:

```bash
docker run -p 8080:8080 --name authservice -d \
  -e ConnectionStrings__DefaultConnection="Server=host.docker.internal, 1433;Initial Catalog=your_db_name;User ID=sa;Password=your_db_password;TrustServerCertificate=True;Connection Timeout=30;" \
  -e Jwt__Issuer="AuthService" \
  -e Jwt__Audience="AuthServiceUsers" \
  -e Jwt__SecretKey="secret-128-bit-key-here" \
  -e Jwt__ExpiryInMinutes=60 \
  -e RefreshToken__SecretKey="secret-refresh" \
  -e RefreshToken__ExpiryInDays=7 \
  -e FrontEndUrl="http://localhost:3000" \
  -e Email__Host="smtp.example.com" \
  -e Email__Port=587 \
  -e Email__Tls=true \
  -e Email__Auth=true \
  -e Email__From="no-reply@example.com" \
  -e Email__Username="username" \
  -e Email__Password="password" \
  authservice
```

**Linux** — `host.docker.internal` is not available by default, use `--network host` and `localhost` instead:

```bash
docker run --network host --name authservice -d \
  -e ConnectionStrings__DefaultConnection="Server=host.docker.internal, 1433;Initial Catalog=your_db_name;User ID=sa;Password=your_db_password;TrustServerCertificate=True;Connection Timeout=30;" \
  -e Jwt__Issuer="AuthService" \
  -e Jwt__Audience="AuthServiceUsers" \
  -e Jwt__SecretKey="secret-128-bit-key-here" \
  -e Jwt__ExpiryInMinutes=60 \
  -e RefreshToken__SecretKey="secret-refresh" \
  -e RefreshToken__ExpiryInDays=7 \
  -e FrontEndUrl="http://localhost:3000" \
  -e Email__Host="smtp.example.com" \
  -e Email__Port=587 \
  -e Email__Tls=true \
  -e Email__Auth=true \
  -e Email__From="no-reply@example.com" \
  -e Email__Username="username" \
  -e Email__Password="password" \
  authservice
```

**Or you can use the .env file to setup docker container with simplified command line.**

Copy the .env.example and fill in your values:

```bash
cp src/Api/.env.example src/Api/.env
```

Edit `src/Api/.env`:

```properties
Logging__LogLevel__Default=Information
Logging__LogLevel__MicrosoftAspNetCore=Warning
AllowedHosts=*
Environment=Development/Production

# DB Connection String
ConnectionStrings__DefaultConnection=Server=host.docker.internal, 1433;Initial Catalog=your_db_name;User ID=sa;Password=your_db_password;TrustServerCertificate=True;Connection Timeout=30;

# JWT Settings
Jwt__Issuer=AuthService
Jwt__Audience=AuthServiceUsers
Jwt__SecretKey=secret-128-bit-key-here
Jwt__ExpiryInMinutes=60

# Refresh Token Settings
RefreshToken__SecretKey=secret-refresh
RefreshToken__ExpiryInDays=7

# Frontend URL (for email links)
FrontEndUrl=http://localhost:3000

# SMTP Email Settings
Email__Host=smtp.example.com
Email__Port=587
Email__Tls=true
Email__Auth=true
Email__From=no-reply@example.com
Email__Username=username
Email__Password=password
```

Run command:
```bash
docker run -p 8080:8080 --name authservice -d --env-file src/Api/.env authservice
```

The API will be available at `http://localhost:8080`.

---

## Project Structure

```
.
├── src
│   └── Api
│       ├── Common          # Shared entities, responses, results, utilities
│       ├── Configurations  # App configuration bindings
│       ├── Extensions      # App service extensions
│       ├── Infrastructure  # Database, migrations, third-party services
│       ├── Modules
│       │   ├── Auth        # Auth controllers, services, DTOs, email templates
│       │   └── Users       # User DTOs and entities
│       ├── Properties      # Launch settings
│       └── Program.cs
├── Dockerfile
├── Makefile
├── LICENSE
└── AuthService.sln
```

---

## License

MIT