namespace Conduit.Shared.Infrastructure.Persistence;

/// <summary>
/// The databases every module supports. Each one has a DbContext type of its own per module.
/// </summary>
public enum DatabaseProvider
{
    Sqlite,
    Npgsql,
}
