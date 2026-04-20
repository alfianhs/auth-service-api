namespace AuthService.Api.Common.Responses;

public class ApiResponse<T>
{
    public int Status { get; set; }
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]> Validation { get; set; } = new Dictionary<string, string[]>();
    public T? Data { get; set; }

    public static ApiResponse<T> Success(T data, string message = "success", int status = 200)
    {
        return new ApiResponse<T>
        {
            Status = status,
            Message = message,
            Validation = new Dictionary<string, string[]>(),
            Data = data
        };
    }

    public static ApiResponse<T> Fail(string message, Dictionary<string, string[]>? validation, int status = 400)
    {
        return new ApiResponse<T>
        {
            Status = status,
            Message = message,
            Validation = validation ?? new Dictionary<string, string[]>(),
            Data = default
        };
    }

    public static ApiResponse<T> Error(string message = "something went wrong", int status = 500)
    {
        return new ApiResponse<T>
        {
            Status = status,
            Message = message,
            Validation = new Dictionary<string, string[]>(),
            Data = default
        };
    }
}