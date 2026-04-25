using System.Data;
using Npgsql;

namespace DailyReport.Infrastructure.Data;

/// <summary>
/// PostgreSQL接続ファクトリ。Dapperで使用するIDbConnectionを生成する。
/// </summary>
public class DbConnectionFactory(string connectionString)
{
    public IDbConnection CreateConnection()
    {
        return new NpgsqlConnection(connectionString);
    }
}
