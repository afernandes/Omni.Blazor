using Microsoft.Data.Sqlite;
using Omni.Blazor.Models;

namespace Omni.Blazor.Interactions;

// A single synthetic record per trial. Each operation opens a fresh physical connection.
internal sealed class TrialDatabase : IDisposable
{
    private readonly string _path;
    private readonly bool _owned;

    internal TrialDatabase(Guid? databaseId = null)
    {
        _owned = databaseId is null;
        _path = databaseId is { } id ? Location(id) : Path.GetTempFileName();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS entry (id INTEGER PRIMARY KEY, name TEXT NOT NULL, version INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS receipt (operation TEXT PRIMARY KEY, name TEXT NOT NULL, version INTEGER NOT NULL);
            INSERT OR IGNORE INTO entry VALUES (1, 'Ana', 1);
            """;
        command.ExecuteNonQuery();
    }

    internal SqliteConnection Open()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = _path,
            Pooling = false
        }.ToString());
        connection.Open();
        return connection;
    }

    internal RecoveryRow Current()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT name, version FROM entry WHERE id = 1";
        return Read(command) ?? throw new InvalidDataException("Missing row.");
    }

    internal RecoveryRow? Receipt(Guid id)
    {
        using var connection = Open();
        return Receipt(connection, null, id);
    }

    private static RecoveryRow? Receipt(SqliteConnection connection, SqliteTransaction? transaction, Guid id)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT name, version FROM receipt WHERE operation = $id";
        command.Parameters.AddWithValue("$id", id.ToString("N"));
        return Read(command);
    }

    private static RecoveryRow? Read(SqliteCommand command)
    {
        using var reader = command.ExecuteReader();
        return reader.Read()
            ? new RecoveryRow { Id = 1, Name = reader.GetString(0), Version = reader.GetInt32(1) }
            : null;
    }

    internal (bool Applied, RecoveryRow? Existing) Save(DataGridFormMutation<RecoveryRow, int> mutation)
    {
        using var connection = Open();
        return Save(connection, mutation);
    }

    internal static (bool Applied, RecoveryRow? Existing) Save(
        SqliteConnection connection, DataGridFormMutation<RecoveryRow, int> mutation)
    {
        using var transaction = connection.BeginTransaction(deferred: false);
        if (Receipt(connection, transaction, mutation.Id) is { } prior)
            return (false, prior);

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "UPDATE entry SET name = $name, version = version + 1 WHERE id = 1 AND version = $version";
        command.Parameters.AddWithValue("$name", mutation.Item.Name);
        command.Parameters.AddWithValue("$version", mutation.Item.Version);
        if (command.ExecuteNonQuery() != 1)
            return (false, null);

        command.CommandText = "INSERT INTO receipt SELECT $id, name, version FROM entry WHERE id = 1";
        command.Parameters.Clear();
        command.Parameters.AddWithValue("$id", mutation.Id.ToString("N"));
        command.ExecuteNonQuery();
        transaction.Commit();
        return (true, null);
    }

    internal static string Location(Guid id) => Path.Combine(Path.GetTempPath(), $"omni-{id:N}.db");

    public void Dispose()
    {
        if (_owned) File.Delete(_path);
    }
}
