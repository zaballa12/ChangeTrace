namespace ChangeTrace.Api.Domain.Exceptions;

/// <summary>
/// Regra de negocio violada. A mensagem vai pro usuario como esta, entao escreva pra ele.
/// O AppExceptionHandler converte em 400.
/// </summary>
public class BusinessException(string message) : Exception(message);
