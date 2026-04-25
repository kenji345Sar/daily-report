using Dapper;
using DailyReport.Domain.StoreAggregate;
using DailyReport.Infrastructure.Data;

namespace DailyReport.Infrastructure.Repositories;

public class StoreRepository(DbConnectionFactory connectionFactory, DapperUnitOfWork unitOfWork) : IStoreRepository
{
    private const string Cols =
        "id, name, code, address, phone, is_active AS IsActive, created_at AS CreatedAt";

    public async Task<Store?> GetByIdAsync(int id)
    {
        using var conn = connectionFactory.CreateConnection();
        var row = await conn.QuerySingleOrDefaultAsync<StoreRow>(
            $"SELECT {Cols} FROM stores WHERE id = @Id", new { Id = id });
        return row == null ? null : Map(row);
    }

    public async Task<IReadOnlyList<Store>> GetAllAsync()
    {
        using var conn = connectionFactory.CreateConnection();
        var rows = await conn.QueryAsync<StoreRow>($"SELECT {Cols} FROM stores ORDER BY code");
        return rows.Select(Map).ToList();
    }

    public async Task<int> AddAsync(Store store)
    {
        return await unitOfWork.Connection.ExecuteScalarAsync<int>(
            @"INSERT INTO stores (name, code, address, phone, is_active, created_at)
              VALUES (@Name, @Code, @Address, @Phone, @IsActive, @CreatedAt) RETURNING id",
            new { store.Name, store.Code, store.Address, store.Phone, store.IsActive, store.CreatedAt },
            unitOfWork.Transaction);
    }

    public async Task UpdateAsync(Store store)
    {
        await unitOfWork.Connection.ExecuteAsync(
            @"UPDATE stores SET name=@Name, code=@Code, address=@Address,
              phone=@Phone, is_active=@IsActive WHERE id=@Id",
            new { store.Id, store.Name, store.Code, store.Address, store.Phone, store.IsActive },
            unitOfWork.Transaction);
    }

    private static Store Map(StoreRow r)
    {
        var s = (Store)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Store));
        Set(s, nameof(Store.Id), r.Id); Set(s, nameof(Store.Name), r.Name);
        Set(s, nameof(Store.Code), r.Code); Set(s, nameof(Store.Address), r.Address);
        Set(s, nameof(Store.Phone), r.Phone); Set(s, nameof(Store.IsActive), r.IsActive);
        Set(s, nameof(Store.CreatedAt), r.CreatedAt);
        return s;
    }

    private static void Set<T>(Store s, string n, T v) => typeof(Store).GetProperty(n)!.SetValue(s, v);
}

internal class StoreRow
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
