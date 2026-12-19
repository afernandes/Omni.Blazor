using Microsoft.Data.Sqlite;
using Omni.Blazor.Models;

namespace Omni.Blazor.Interactions;

// A single synthetic record per trial. Each operation opens a fresh physical connection.
internal sealed class TrialDatabase : IDisposable
{
    private readonly string _path;
    private readonly bool _owned;
    private readonly Guid _user;

    internal TrialDatabase(Guid? databaseId = null, Guid user = default)
    {
        _user = user;
        _owned = databaseId is null;
        _path = databaseId is { } id ? Location(id) : Path.GetTempFileName();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS entry (id INTEGER PRIMARY KEY, name TEXT NOT NULL, version INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS receipt (
                owner TEXT NOT NULL, operation TEXT NOT NULL, name TEXT NOT NULL, version INTEGER NOT NULL,
                PRIMARY KEY (owner, operation));
            CREATE TABLE IF NOT EXISTS draft (owner TEXT PRIMARY KEY, payload TEXT NOT NULL);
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

    private RecoveryRow? Receipt(SqliteConnection connection, SqliteTransaction? transaction, Guid id)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT name, version FROM receipt WHERE owner = $owner AND operation = $id";
        command.Parameters.AddWithValue("$owner", _user.ToString("N"));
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

    internal (bool Applied, RecoveryRow? Existing) Save(
        SqliteConnection connection, DataGridFormMutation<RecoveryRow, int> mutation, Action? beforeCommit = null)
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

        command.CommandText = "INSERT INTO receipt SELECT $owner, $id, name, version FROM entry WHERE id = 1";
        command.Parameters.Clear();
        command.Parameters.AddWithValue("$owner", _user.ToString("N"));
        command.Parameters.AddWithValue("$id", mutation.Id.ToString("N"));
        command.ExecuteNonQuery();
        beforeCommit?.Invoke();
        transaction.Commit();
        return (true, null);
    }

    // One view and one source per synthetic tenant file. The host supplies the user.
    internal void Checkpoint(DataGridFormRecoveryEntry<RecoveryRow, int>? entry)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("$owner", _user.ToString("N"));
        command.CommandText = "DELETE FROM draft WHERE owner = $owner";
        if (entry is not null)
        {
            command.CommandText = "INSERT OR REPLACE INTO draft VALUES ($owner, $payload)";
            command.Parameters.AddWithValue("$payload", System.Text.Json.JsonSerializer.Serialize(entry));
        }
        command.ExecuteNonQuery();
    }

    internal bool Restore(DataGridFormRecovery<RecoveryRow, int>? slot)
    {
        if (slot is null) return false;
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT payload FROM draft WHERE owner = $owner";
        command.Parameters.AddWithValue("$owner", _user.ToString("N"));
        return command.ExecuteScalar() is string payload &&
            System.Text.Json.JsonSerializer.Deserialize<DataGridFormRecoveryEntry<RecoveryRow, int>>(payload)
                is { Key: 1, Item.Id: 1 } entry && slot.TryImport(entry);
    }

    internal static string Location(Guid id) => Path.Combine(Path.GetTempPath(), $"omni-{id:N}.db");

    public void Dispose()
    {
        if (_owned) File.Delete(_path);
    }
}
