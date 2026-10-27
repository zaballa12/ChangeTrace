using System.Threading.Channels;

namespace AgenteDocumentacao.Services;

/// <summary>
/// Fila em memoria de repositorios a mapear. O cadastro e o botao "Mapear" da tela
/// colocam o id aqui; o RepositoryMappingWorker consome.
/// Reiniciar o backend perde a fila: o contexto fica vazio e a tela oferece mapear de novo.
/// </summary>
public sealed class RepositoryMappingQueue
{
    private readonly Channel<int> _channel = Channel.CreateUnbounded<int>();

    public void Enqueue(int repositoryId) => _channel.Writer.TryWrite(repositoryId);

    public IAsyncEnumerable<int> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
