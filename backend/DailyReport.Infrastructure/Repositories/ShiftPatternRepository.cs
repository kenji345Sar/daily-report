using Dapper;
using DailyReport.Domain.ShiftPatternAggregate;
using DailyReport.Infrastructure.Data;

namespace DailyReport.Infrastructure.Repositories;

public class ShiftPatternRepository(DbConnectionFactory connectionFactory, DapperUnitOfWork unitOfWork) : IShiftPatternRepository
{
    private const string Cols =
        @"id, name, code, start_time AS StartTime, end_time AS EndTime,
          break_minutes AS BreakMinutes, working_hours AS WorkingHours,
          color, is_active AS IsActive, created_at AS CreatedAt";

    public async Task<ShiftPattern?> GetByIdAsync(int id)
    {
        using var conn = connectionFactory.CreateConnection();
        var row = await conn.QuerySingleOrDefaultAsync<ShiftPatternRow>(
            $"SELECT {Cols} FROM shift_patterns WHERE id = @Id", new { Id = id });
        return row == null ? null : Map(row);
    }

    public async Task<IReadOnlyList<ShiftPattern>> GetAllAsync()
    {
        using var conn = connectionFactory.CreateConnection();
        var rows = await conn.QueryAsync<ShiftPatternRow>($"SELECT {Cols} FROM shift_patterns ORDER BY code");
        return rows.Select(Map).ToList();
    }

    public async Task<int> AddAsync(ShiftPattern pattern)
    {
        return await unitOfWork.Connection.ExecuteScalarAsync<int>(
            @"INSERT INTO shift_patterns (name, code, start_time, end_time, break_minutes, working_hours, color, is_active, created_at)
              VALUES (@Name, @Code, @StartTime, @EndTime, @BreakMinutes, @WorkingHours, @Color, @IsActive, @CreatedAt) RETURNING id",
            new
            {
                pattern.Name, pattern.Code,
                StartTime = pattern.StartTime.ToTimeSpan(),
                EndTime = pattern.EndTime.ToTimeSpan(),
                pattern.BreakMinutes, pattern.WorkingHours, pattern.Color,
                pattern.IsActive, pattern.CreatedAt
            },
            unitOfWork.Transaction);
    }

    public async Task UpdateAsync(ShiftPattern pattern)
    {
        await unitOfWork.Connection.ExecuteAsync(
            @"UPDATE shift_patterns SET name=@Name, code=@Code, start_time=@StartTime, end_time=@EndTime,
              break_minutes=@BreakMinutes, working_hours=@WorkingHours, color=@Color, is_active=@IsActive WHERE id=@Id",
            new
            {
                pattern.Id, pattern.Name, pattern.Code,
                StartTime = pattern.StartTime.ToTimeSpan(),
                EndTime = pattern.EndTime.ToTimeSpan(),
                pattern.BreakMinutes, pattern.WorkingHours, pattern.Color, pattern.IsActive
            },
            unitOfWork.Transaction);
    }

    private static ShiftPattern Map(ShiftPatternRow r)
    {
        var p = (ShiftPattern)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ShiftPattern));
        Set(p, nameof(ShiftPattern.Id), r.Id); Set(p, nameof(ShiftPattern.Name), r.Name);
        Set(p, nameof(ShiftPattern.Code), r.Code);
        Set(p, nameof(ShiftPattern.StartTime), TimeOnly.FromTimeSpan(r.StartTime));
        Set(p, nameof(ShiftPattern.EndTime), TimeOnly.FromTimeSpan(r.EndTime));
        Set(p, nameof(ShiftPattern.BreakMinutes), r.BreakMinutes);
        Set(p, nameof(ShiftPattern.WorkingHours), r.WorkingHours);
        Set(p, nameof(ShiftPattern.Color), r.Color);
        Set(p, nameof(ShiftPattern.IsActive), r.IsActive);
        Set(p, nameof(ShiftPattern.CreatedAt), r.CreatedAt);
        return p;
    }

    private static void Set<T>(ShiftPattern p, string n, T v) => typeof(ShiftPattern).GetProperty(n)!.SetValue(p, v);
}

internal class ShiftPatternRow
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int BreakMinutes { get; set; }
    public decimal WorkingHours { get; set; }
    public string Color { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
