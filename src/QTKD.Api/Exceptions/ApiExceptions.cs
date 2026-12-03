namespace QTKD.Api.Exceptions;

public class ValidationException : Exception
{
    public string ErrorCode { get; }
    public IReadOnlyList<string> Errors { get; }

    public ValidationException(string errorCode, string message, IEnumerable<string>? errors = null)
        : base(message)
    {
        ErrorCode = errorCode;
        Errors = errors?.ToList() ?? new List<string>();
    }
}

public class ForbiddenException : Exception
{
    public string ErrorCode { get; }

    public ForbiddenException(string errorCode, string message) : base(message)
    {
        ErrorCode = errorCode;
    }
}

public class NotFoundException : Exception
{
    public string ErrorCode { get; }

    public NotFoundException(string message, string errorCode = "NOT_FOUND") : base(message)
    {
        ErrorCode = errorCode;
    }
}

public class ConflictException : Exception
{
    public string ErrorCode { get; }

    public ConflictException(string errorCode, string message) : base(message)
    {
        ErrorCode = errorCode;
    }
}
