namespace SmartUniversity.Mobile.Core.Networking;

public sealed class ApiException : Exception
{
    public int? StatusCode { get; }
    public string? ProblemDetail { get; }

    public ApiException(string message, int? statusCode = null, string? problemDetail = null, Exception? inner = null)
        : base(message, inner)
    {
        StatusCode = statusCode;
        ProblemDetail = problemDetail;
    }
}
