namespace ChangeTrace.Api.Domain.Exceptions;

/// <summary>
/// O pedido conflita com o que ja existe, como cadastrar duas vezes o mesmo repositorio.
/// O AppExceptionHandler converte em 409.
/// </summary>
public class ConflictException(string message) : Exception(message);
