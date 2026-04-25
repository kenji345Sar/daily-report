using Dapper;
using DailyReport.Domain.AttendanceAggregate;
using DailyReport.Infrastructure.Data;

namespace DailyReport.Infrastructure.Repositories;

public class AttendanceRecordRepository(DbConnectionFactory connectionFactory, DapperUnitOfWork unitOfWork) : IAttendanceRecordRepository
{
    private const string Cols =
        @"id, employee_id AS EmployeeId, date, status,
          clock_in AS ClockIn, clock_out AS ClockOut, is_overnight AS IsOvernight,
          break_minutes AS BreakMinutes, actual_working_hours AS ActualWorkingHours,
          late_minutes AS LateMinutes, early_leave_minutes AS EarlyLeaveMinutes,
          overtime_minutes AS OvertimeMinutes,
          work_description AS WorkDescription, note,
          created_at AS CreatedAt, updated_at AS UpdatedAt";

    public async Task<AttendanceRecord?> GetByIdAsync(int id)
    {
        try
        {
            var row = await unitOfWork.Connection.QuerySingleOrDefaultAsync<AttendanceRow>(
                $"SELECT {Cols} FROM attendance_records WHERE id = @Id",
                new { Id = id }, unitOfWork.Transaction);
            return row == null ? null : Map(row);
        }
        catch (InvalidOperationException)
        {
            using var conn = connectionFactory.CreateConnection();
            var row = await conn.QuerySingleOrDefaultAsync<AttendanceRow>(
                $"SELECT {Cols} FROM attendance_records WHERE id = @Id", new { Id = id });
            return row == null ? null : Map(row);
        }
    }

    public async Task<AttendanceRecord?> GetByEmployeeDateAsync(int employeeId, DateTime date)
    {
        try
        {
            var row = await unitOfWork.Connection.QuerySingleOrDefaultAsync<AttendanceRow>(
                $"SELECT {Cols} FROM attendance_records WHERE employee_id = @EmpId AND date = @Date",
                new { EmpId = employeeId, Date = date.Date }, unitOfWork.Transaction);
            return row == null ? null : Map(row);
        }
        catch (InvalidOperationException)
        {
            using var conn = connectionFactory.CreateConnection();
            var row = await conn.QuerySingleOrDefaultAsync<AttendanceRow>(
                $"SELECT {Cols} FROM attendance_records WHERE employee_id = @EmpId AND date = @Date",
                new { EmpId = employeeId, Date = date.Date });
            return row == null ? null : Map(row);
        }
    }

    public async Task<IReadOnlyList<AttendanceRecord>> GetByEmployeeMonthAsync(int employeeId, int year, int month)
    {
        var from = new DateTime(year, month, 1);
        var to = from.AddMonths(1).AddDays(-1);
        using var conn = connectionFactory.CreateConnection();
        var rows = await conn.QueryAsync<AttendanceRow>(
            $"SELECT {Cols} FROM attendance_records WHERE employee_id = @EmpId AND date BETWEEN @From AND @To ORDER BY date",
            new { EmpId = employeeId, From = from, To = to });
        return rows.Select(Map).ToList();
    }

    public async Task<IReadOnlyList<AttendanceRecord>> GetByStoreMonthAsync(int storeId, int year, int month)
    {
        var from = new DateTime(year, month, 1);
        var to = from.AddMonths(1).AddDays(-1);
        using var conn = connectionFactory.CreateConnection();
        var rows = await conn.QueryAsync<AttendanceRow>(
            $@"SELECT ar.id, ar.employee_id AS EmployeeId, ar.date, ar.status,
                      ar.clock_in AS ClockIn, ar.clock_out AS ClockOut, ar.is_overnight AS IsOvernight,
                      ar.break_minutes AS BreakMinutes, ar.actual_working_hours AS ActualWorkingHours,
                      ar.late_minutes AS LateMinutes, ar.early_leave_minutes AS EarlyLeaveMinutes,
                      ar.overtime_minutes AS OvertimeMinutes,
                      ar.work_description AS WorkDescription, ar.note,
                      ar.created_at AS CreatedAt, ar.updated_at AS UpdatedAt
               FROM attendance_records ar
               JOIN employees e ON e.id = ar.employee_id
               WHERE e.store_id = @StoreId AND ar.date BETWEEN @From AND @To
               ORDER BY ar.employee_id, ar.date",
            new { StoreId = storeId, From = from, To = to });
        return rows.Select(Map).ToList();
    }

    public async Task<int> AddAsync(AttendanceRecord record)
    {
        return await unitOfWork.Connection.ExecuteScalarAsync<int>(
            @"INSERT INTO attendance_records
              (employee_id, date, status, clock_in, clock_out, is_overnight, break_minutes,
               actual_working_hours, late_minutes, early_leave_minutes, overtime_minutes,
               work_description, note, created_at, updated_at)
              VALUES (@EmployeeId, @Date, @Status, @ClockIn, @ClockOut, @IsOvernight, @BreakMinutes,
               @ActualWorkingHours, @LateMinutes, @EarlyLeaveMinutes, @OvertimeMinutes,
               @WorkDescription, @Note, @CreatedAt, @UpdatedAt)
              RETURNING id",
            new
            {
                record.EmployeeId, record.Date, Status = (int)record.Status,
                ClockIn = record.ClockIn?.ToTimeSpan(), ClockOut = record.ClockOut?.ToTimeSpan(),
                record.IsOvernight, record.BreakMinutes, record.ActualWorkingHours,
                record.LateMinutes, record.EarlyLeaveMinutes, record.OvertimeMinutes,
                record.WorkDescription, record.Note, record.CreatedAt, record.UpdatedAt
            },
            unitOfWork.Transaction);
    }

    public async Task UpdateAsync(AttendanceRecord record)
    {
        await unitOfWork.Connection.ExecuteAsync(
            @"UPDATE attendance_records SET
              status=@Status, clock_in=@ClockIn, clock_out=@ClockOut, is_overnight=@IsOvernight,
              break_minutes=@BreakMinutes, actual_working_hours=@ActualWorkingHours,
              late_minutes=@LateMinutes, early_leave_minutes=@EarlyLeaveMinutes,
              overtime_minutes=@OvertimeMinutes, work_description=@WorkDescription,
              note=@Note, updated_at=@UpdatedAt
              WHERE id=@Id",
            new
            {
                record.Id, Status = (int)record.Status,
                ClockIn = record.ClockIn?.ToTimeSpan(), ClockOut = record.ClockOut?.ToTimeSpan(),
                record.IsOvernight, record.BreakMinutes, record.ActualWorkingHours,
                record.LateMinutes, record.EarlyLeaveMinutes, record.OvertimeMinutes,
                record.WorkDescription, record.Note, record.UpdatedAt
            },
            unitOfWork.Transaction);
    }

    private static AttendanceRecord Map(AttendanceRow r)
    {
        var a = (AttendanceRecord)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AttendanceRecord));
        Set(a, nameof(AttendanceRecord.Id), r.Id);
        Set(a, nameof(AttendanceRecord.EmployeeId), r.EmployeeId);
        Set(a, nameof(AttendanceRecord.Date), r.Date);
        Set(a, nameof(AttendanceRecord.Status), (AttendanceStatus)r.Status);
        Set<TimeOnly?>(a, nameof(AttendanceRecord.ClockIn), r.ClockIn.HasValue ? TimeOnly.FromTimeSpan(r.ClockIn.Value) : null);
        Set<TimeOnly?>(a, nameof(AttendanceRecord.ClockOut), r.ClockOut.HasValue ? TimeOnly.FromTimeSpan(r.ClockOut.Value) : null);
        Set(a, nameof(AttendanceRecord.IsOvernight), r.IsOvernight);
        Set(a, nameof(AttendanceRecord.BreakMinutes), r.BreakMinutes);
        Set(a, nameof(AttendanceRecord.ActualWorkingHours), r.ActualWorkingHours);
        Set(a, nameof(AttendanceRecord.LateMinutes), r.LateMinutes);
        Set(a, nameof(AttendanceRecord.EarlyLeaveMinutes), r.EarlyLeaveMinutes);
        Set(a, nameof(AttendanceRecord.OvertimeMinutes), r.OvertimeMinutes);
        Set(a, nameof(AttendanceRecord.WorkDescription), r.WorkDescription ?? "");
        Set(a, nameof(AttendanceRecord.Note), r.Note ?? "");
        Set(a, nameof(AttendanceRecord.CreatedAt), r.CreatedAt);
        Set(a, nameof(AttendanceRecord.UpdatedAt), r.UpdatedAt);
        return a;
    }

    private static void Set<T>(AttendanceRecord a, string n, T? v) => typeof(AttendanceRecord).GetProperty(n)!.SetValue(a, v);
}

internal class AttendanceRow
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public DateTime Date { get; set; }
    public int Status { get; set; }
    public bool IsOvernight { get; set; }
    public TimeSpan? ClockIn { get; set; }
    public TimeSpan? ClockOut { get; set; }
    public int BreakMinutes { get; set; }
    public decimal ActualWorkingHours { get; set; }
    public int LateMinutes { get; set; }
    public int EarlyLeaveMinutes { get; set; }
    public int OvertimeMinutes { get; set; }
    public string? WorkDescription { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
