namespace Conduit.Shared.Infrastructure.Persistence;

/// <summary>
/// The supported databases. Each module has one DbContext type per database.
/// </summary>
public enum DatabaseProvider
{
    Sqlite,
    Npgsql,
}
