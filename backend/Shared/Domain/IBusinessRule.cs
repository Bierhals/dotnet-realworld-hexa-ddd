using Conduit.Shared.Domain;

namespace Conduit.Shared.Domain;

public interface IBusinessRule
{
    public Result<Success> Check();
}
