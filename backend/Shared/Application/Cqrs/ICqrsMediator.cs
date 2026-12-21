using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Domain;

namespace Conduit.Shared.Application.Cqrs;

public interface ICqrsMediator
{
    public Task<Result<Success>> Send(ICommand command, CancellationToken ct);
    public Task<Result<TResponse>> Send<TResponse>(ICommand<TResponse> command, CancellationToken ct);
    public Task<Result<TResponse>> Send<TResponse>(IQuery<TResponse> query, CancellationToken ct);
}
