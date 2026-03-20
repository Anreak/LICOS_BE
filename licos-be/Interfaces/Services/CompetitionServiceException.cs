namespace licos_be.Interfaces.Services;

public sealed class CompetitionServiceException : Exception
{
    public CompetitionServiceException(int statusCode, string? message = null) : base(message)
    {
        StatusCode = statusCode;
    }

    public int StatusCode { get; }
}
