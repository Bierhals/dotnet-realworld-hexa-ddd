using System.Threading;
using System.Threading.Tasks;

namespace Conduit.Identity.Application.UnitTests.TestDoubles;

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
}
