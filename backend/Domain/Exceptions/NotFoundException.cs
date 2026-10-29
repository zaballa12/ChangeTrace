namespace ChangeTrace.Api.Domain.Exceptions;

/// <summary>O registro pedido nao existe. O AppExceptionHandler converte em 404.</summary>
public class NotFoundException(string message) : Exception(message);
