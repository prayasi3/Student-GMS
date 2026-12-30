using Milestone1.Models;
using SQLite;

namespace Milestone1.Data;

/// <summary>Owns the single SQLite connection and creates the tables once.</summary>
public sealed class AppDatabase
{
    private readonly SQLiteAsyncConnection _connection;
    private readonly SemaphoreSlim _initialiseLock = new(1, 1);
    private bool _isInitialised;

    public AppDatabase(AppPaths paths)
    {
        _connection = new SQLiteAsyncConnection(paths.DatabaseFile);
    }

    public async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        if (_isInitialised)
        {
            return _connection;
        }

        await _initialiseLock.WaitAsync();
        try
        {
            if (!_isInitialised)
            {
                await _connection.CreateTableAsync<AppUser>();
                await _connection.CreateTableAsync<Student>();
                await _connection.CreateTableAsync<Subject>();
                await _connection.CreateTableAsync<AssessmentComponent>();
                _isInitialised = true;
            }
        }
        finally
        {
            _initialiseLock.Release();
        }

        return _connection;
    }
}