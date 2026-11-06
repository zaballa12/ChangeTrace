namespace ChangeTrace.Api.Domain.Exceptions;

public class ConflictException(string message) : Exception(message);
