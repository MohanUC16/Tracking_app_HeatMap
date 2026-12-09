using LocationHeatmap.Models;
using SQLite;

namespace LocationHeatmap.Services;

public sealed class LocationDatabase
{
    private readonly SQLiteAsyncConnection _connection;
    private readonly Lazy<Task> _initialization;

    public LocationDatabase(string databasePath)
    {
        _connection = new SQLiteAsyncConnection(databasePath);
        _initialization = new Lazy<Task>(
            () => _connection.CreateTableAsync<LocationSample>());
    }

    public async Task SaveAsync(LocationSample sample)
    {
        await _initialization.Value;
        await _connection.InsertAsync(sample);
    }

    public async Task<IReadOnlyList<LocationSample>> GetRecentAsync(int limit = 750)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        await _initialization.Value;

        var newestFirst = await _connection.QueryAsync<LocationSample>(
            "SELECT * FROM LocationSamples ORDER BY RecordedAtUnixMilliseconds DESC LIMIT ?",
            limit);

        newestFirst.Reverse();
        return newestFirst;
    }

    public async Task<int> GetCountAsync()
    {
        await _initialization.Value;
        return await _connection.Table<LocationSample>().CountAsync();
    }

    public async Task DeleteAllAsync()
    {
        await _initialization.Value;
        await _connection.DeleteAllAsync<LocationSample>();
    }
}
