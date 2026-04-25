using System.Data;
using DailyReport.Domain.Shared.Services;

namespace DailyReport.Infrastructure.Data;

/// <summary>
/// Dapper用UnitOfWork。トランザクション管理を担う。
/// </summary>
public class DapperUnitOfWork(DbConnectionFactory connectionFactory) : IUnitOfWork
{
    private IDbConnection? _connection;
    private IDbTransaction? _transaction;

    public IDbConnection Connection => _connection
        ?? throw new InvalidOperationException("トランザクションが開始されていません。");

    public IDbTransaction Transaction => _transaction
        ?? throw new InvalidOperationException("トランザクションが開始されていません。");

    public async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        _connection = connectionFactory.CreateConnection();
        _connection.Open();
        _transaction = _connection.BeginTransaction();
        try
        {
            var result = await action();
            _transaction.Commit();
            return result;
        }
        catch
        {
            _transaction.Rollback();
            throw;
        }
        finally
        {
            _transaction.Dispose();
            _connection.Dispose();
            _transaction = null;
            _connection = null;
        }
    }

    public async Task ExecuteAsync(Func<Task> action)
    {
        _connection = connectionFactory.CreateConnection();
        _connection.Open();
        _transaction = _connection.BeginTransaction();
        try
        {
            await action();
            _transaction.Commit();
        }
        catch
        {
            _transaction.Rollback();
            throw;
        }
        finally
        {
            _transaction.Dispose();
            _connection.Dispose();
            _transaction = null;
            _connection = null;
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _connection?.Dispose();
    }
}
