using Dapper;
using DailyReport.Domain.Shared.Holiday;
using DailyReport.Infrastructure.Data;

namespace DailyReport.Infrastructure.Repositories;

public class HolidayRepository(DbConnectionFactory connectionFactory, DapperUnitOfWork unitOfWork) : IHolidayRepository
{
    public async Task<IReadOnlyList<Holiday>> GetByRangeAsync(DateTime from, DateTime to)
    {
        using var conn = connectionFactory.CreateConnection();
        var rows = await conn.QueryAsync<HolidayRow>(
            "SELECT id, date, name FROM holidays WHERE date >= @From AND date <= @To ORDER BY date",
            new { From = from.Date, To = to.Date });
        return rows.Select(Map).ToList();
    }

    public async Task<int> AddAsync(Holiday holiday)
    {
        return await unitOfWork.Connection.ExecuteScalarAsync<int>(
            "INSERT INTO holidays (date, name) VALUES (@Date, @Name) RETURNING id",
            new { holiday.Date, holiday.Name },
            unitOfWork.Transaction);
    }

    public async Task DeleteAsync(int id)
    {
        var result = await unitOfWork.Connection.ExecuteAsync(
            "DELETE FROM holidays WHERE id = @Id", new { Id = id }, unitOfWork.Transaction);
        if (result == 0)
            throw new KeyNotFoundException($"祝日ID {id} が見つかりません。");
    }

    private static Holiday Map(HolidayRow r)
    {
        var h = (Holiday)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Holiday));
        typeof(Holiday).GetProperty(nameof(Holiday.Id))!.SetValue(h, r.Id);
        typeof(Holiday).GetProperty(nameof(Holiday.Date))!.SetValue(h, r.Date);
        typeof(Holiday).GetProperty(nameof(Holiday.Name))!.SetValue(h, r.Name);
        return h;
    }
}

internal class HolidayRow
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string Name { get; set; } = string.Empty;
}
