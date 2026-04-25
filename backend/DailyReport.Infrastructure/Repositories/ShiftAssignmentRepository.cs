using Dapper;
using DailyReport.Domain.ShiftAggregate;
using DailyReport.Infrastructure.Data;

namespace DailyReport.Infrastructure.Repositories;

public class ShiftAssignmentRepository(DbConnectionFactory connectionFactory, DapperUnitOfWork unitOfWork) : IShiftAssignmentRepository
{
    private const string Cols =
        @"id, employee_id AS EmployeeId, date, shift_pattern_id AS ShiftPatternId,
          note, created_at AS CreatedAt, updated_at AS UpdatedAt";

    public async Task<ShiftAssignment?> GetByIdAsync(int id)
    {
        using var conn = connectionFactory.CreateConnection();
        var row = await conn.QuerySingleOrDefaultAsync<ShiftAssignmentRow>(
            $"SELECT {Cols} FROM shift_assignments WHERE id = @Id", new { Id = id });
        return row == null ? null : Map(row);
    }

    public async Task<ShiftAssignment?> GetByEmployeeDateAsync(int employeeId, DateTime date)
    {
        try
        {
            var row = await unitOfWork.Connection.QuerySingleOrDefaultAsync<ShiftAssignmentRow>(
                $"SELECT {Cols} FROM shift_assignments WHERE employee_id = @EmpId AND date = @Date",
                new { EmpId = employeeId, Date = date.Date }, unitOfWork.Transaction);
            return row == null ? null : Map(row);
        }
        catch (InvalidOperationException)
        {
            using var conn = connectionFactory.CreateConnection();
            var row = await conn.QuerySingleOrDefaultAsync<ShiftAssignmentRow>(
                $"SELECT {Cols} FROM shift_assignments WHERE employee_id = @EmpId AND date = @Date",
                new { EmpId = employeeId, Date = date.Date });
            return row == null ? null : Map(row);
        }
    }

    public async Task<IReadOnlyList<ShiftAssignment>> GetByStoreMonthAsync(int storeId, int year, int month)
    {
        var from = new DateTime(year, month, 1);
        var to = from.AddMonths(1).AddDays(-1);
        using var conn = connectionFactory.CreateConnection();
        var rows = await conn.QueryAsync<ShiftAssignmentRow>(
            $@"SELECT sa.id, sa.employee_id AS EmployeeId, sa.date, sa.shift_pattern_id AS ShiftPatternId,
                      sa.note, sa.created_at AS CreatedAt, sa.updated_at AS UpdatedAt
               FROM shift_assignments sa
               JOIN employees e ON e.id = sa.employee_id
               WHERE e.store_id = @StoreId AND sa.date BETWEEN @From AND @To
               ORDER BY sa.employee_id, sa.date",
            new { StoreId = storeId, From = from, To = to });
        return rows.Select(Map).ToList();
    }

    public async Task<IReadOnlyList<ShiftAssignment>> GetByEmployeeMonthAsync(int employeeId, int year, int month)
    {
        var from = new DateTime(year, month, 1);
        var to = from.AddMonths(1).AddDays(-1);
        using var conn = connectionFactory.CreateConnection();
        var rows = await conn.QueryAsync<ShiftAssignmentRow>(
            $"SELECT {Cols} FROM shift_assignments WHERE employee_id = @EmpId AND date BETWEEN @From AND @To ORDER BY date",
            new { EmpId = employeeId, From = from, To = to });
        return rows.Select(Map).ToList();
    }

    public async Task<int> UpsertAsync(ShiftAssignment assignment)
    {
        return await unitOfWork.Connection.ExecuteScalarAsync<int>(
            @"INSERT INTO shift_assignments (employee_id, date, shift_pattern_id, note, created_at, updated_at)
              VALUES (@EmployeeId, @Date, @ShiftPatternId, @Note, @CreatedAt, @UpdatedAt)
              ON CONFLICT (employee_id, date) DO UPDATE SET
                shift_pattern_id = EXCLUDED.shift_pattern_id,
                note = EXCLUDED.note,
                updated_at = EXCLUDED.updated_at
              RETURNING id",
            new
            {
                assignment.EmployeeId, assignment.Date, assignment.ShiftPatternId,
                assignment.Note, assignment.CreatedAt, assignment.UpdatedAt
            },
            unitOfWork.Transaction);
    }

    public async Task DeleteAsync(int id)
    {
        await unitOfWork.Connection.ExecuteAsync(
            "DELETE FROM shift_assignments WHERE id = @Id", new { Id = id }, unitOfWork.Transaction);
    }

    private static ShiftAssignment Map(ShiftAssignmentRow r)
    {
        var a = (ShiftAssignment)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ShiftAssignment));
        Set(a, nameof(ShiftAssignment.Id), r.Id);
        Set(a, nameof(ShiftAssignment.EmployeeId), r.EmployeeId);
        Set(a, nameof(ShiftAssignment.Date), r.Date);
        Set(a, nameof(ShiftAssignment.ShiftPatternId), r.ShiftPatternId);
        Set(a, nameof(ShiftAssignment.Note), r.Note ?? "");
        Set(a, nameof(ShiftAssignment.CreatedAt), r.CreatedAt);
        Set(a, nameof(ShiftAssignment.UpdatedAt), r.UpdatedAt);
        return a;
    }

    private static void Set<T>(ShiftAssignment a, string n, T v) => typeof(ShiftAssignment).GetProperty(n)!.SetValue(a, v);
}

internal class ShiftAssignmentRow
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public DateTime Date { get; set; }
    public int? ShiftPatternId { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
