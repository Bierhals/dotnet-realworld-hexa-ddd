using System.Threading;
using System.Threading.Tasks;

namespace Conduit.Identity.Application;

/// <summary>
/// Deliberately exposes saving only, without transaction control: the save hands the integration
/// events to the outbox and releases them for delivery as soon as it has committed. Inside an outer
/// transaction that could still roll back, a consumer might hear about a change that never happened.
/// </summary>
public interface IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct);
}
