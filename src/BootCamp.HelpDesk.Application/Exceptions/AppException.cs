namespace BootCamp.HelpDesk.Application.Exceptions;

public enum ErrorKind { Invalid, Unauthorized, Forbidden, NotFound, Conflict }

public sealed class AppException(ErrorKind kind, string message) : Exception(message)
{
    public ErrorKind Kind { get; } = kind;
}
