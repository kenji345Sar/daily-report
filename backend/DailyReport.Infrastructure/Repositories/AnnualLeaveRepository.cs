using Dapper;
using DailyReport.Domain.AnnualLeaveAggregate;
using DailyReport.Infrastructure.Data;

namespace DailyReport.Infrastructure.Repositories;

public class AnnualLeaveRepository(DbConnectionFactory connectionFactory, DapperUnitOfWork unitOfWork) : IAnnualLeaveRepository
{
    private const string SelectColumns =
        @"id, employee_id AS EmployeeId, start_date AS StartDate, end_date AS EndDate,
          leave_type AS LeaveType, status, reason, days, hours,
          created_at AS CreatedAt, approved_at AS ApprovedAt";

    public async Task<AnnualLeave?> GetByIdAsync(int id)
    {
        try
        {
            var row = await unitOfWork.Connection.QuerySingleOrDefaultAsync<AnnualLeaveRow>(
                $"SELECT {SelectColumns} FROM annual_leaves WHERE id = @Id",
                new { Id = id },
                unitOfWork.Transaction);
            return row == null ? null : MapToEntity(row);
        }
        catch (InvalidOperationException)
        {
            using var connection = connectionFactory.CreateConnection();
            var row = await connection.QuerySingleOrDefaultAsync<AnnualLeaveRow>(
                $"SELECT {SelectColumns} FROM annual_leaves WHERE id = @Id",
                new { Id = id });
            return row == null ? null : MapToEntity(row);
        }
    }

    public async Task<IReadOnlyList<AnnualLeave>> GetByEmployeeIdAsync(int employeeId)
    {
        using var connection = connectionFactory.CreateConnection();
        var rows = await connection.QueryAsync<AnnualLeaveRow>(
            $"SELECT {SelectColumns} FROM annual_leaves WHERE employee_id = @EmployeeId ORDER BY start_date DESC",
            new { EmployeeId = employeeId });
        return rows.Select(MapToEntity).ToList();
    }

    public async Task<IReadOnlyList<AnnualLeave>> GetAllAsync()
    {
        using var connection = connectionFactory.CreateConnection();
        var rows = await connection.QueryAsync<AnnualLeaveRow>(
            $"SELECT {SelectColumns} FROM annual_leaves ORDER BY created_at DESC");
        return rows.Select(MapToEntity).ToList();
    }

    public async Task<int> AddAsync(AnnualLeave leave)
    {
        return await unitOfWork.Connection.ExecuteScalarAsync<int>(
            @"INSERT INTO annual_leaves (employee_id, start_date, end_date, leave_type, status, reason, days, hours, created_at, approved_at)
              VALUES (@EmployeeId, @StartDate, @EndDate, @LeaveType, @Status, @Reason, @Days, @Hours, @CreatedAt, @ApprovedAt)
              RETURNING id",
            new
            {
                leave.EmployeeId,
                leave.StartDate,
                leave.EndDate,
                LeaveType = (int)leave.LeaveType,
                Status = (int)leave.Status,
                leave.Reason,
                leave.Days,
                leave.Hours,
                leave.CreatedAt,
                leave.ApprovedAt
            },
            unitOfWork.Transaction);
    }

    public async Task UpdateAsync(AnnualLeave leave)
    {
        await unitOfWork.Connection.ExecuteAsync(
            @"UPDATE annual_leaves SET status = @Status, approved_at = @ApprovedAt WHERE id = @Id",
            new
            {
                leave.Id,
                Status = (int)leave.Status,
                leave.ApprovedAt
            },
            unitOfWork.Transaction);
    }

    public async Task<decimal> GetUsedDaysAsync(int employeeId)
    {
        using var connection = connectionFactory.CreateConnection();
        return await connection.ExecuteScalarAsync<decimal>(
            @"SELECT COALESCE(SUM(days), 0) FROM annual_leaves
              WHERE employee_id = @EmployeeId AND status IN (@Pending, @Approved)",
            new
            {
                EmployeeId = employeeId,
                Pending = (int)LeaveStatus.Pending,
                Approved = (int)LeaveStatus.Approved
            });
    }

    private static AnnualLeave MapToEntity(AnnualLeaveRow row)
    {
        var leave = (AnnualLeave)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AnnualLeave));
        SetProp(leave, nameof(AnnualLeave.Id), row.Id);
        SetProp(leave, nameof(AnnualLeave.EmployeeId), row.EmployeeId);
        SetProp(leave, nameof(AnnualLeave.StartDate), row.StartDate);
        SetProp(leave, nameof(AnnualLeave.EndDate), row.EndDate);
        SetProp(leave, nameof(AnnualLeave.LeaveType), (LeaveType)row.LeaveType);
        SetProp(leave, nameof(AnnualLeave.Status), (LeaveStatus)row.Status);
        SetProp(leave, nameof(AnnualLeave.Reason), row.Reason);
        SetProp(leave, nameof(AnnualLeave.Days), row.Days);
        SetProp(leave, nameof(AnnualLeave.Hours), row.Hours);
        SetProp(leave, nameof(AnnualLeave.CreatedAt), row.CreatedAt);
        SetProp(leave, nameof(AnnualLeave.ApprovedAt), row.ApprovedAt);
        return leave;
    }

    private static void SetProp<T>(AnnualLeave leave, string name, T value)
    {
        typeof(AnnualLeave).GetProperty(name)!.SetValue(leave, value);
    }
}

internal class AnnualLeaveRow
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int LeaveType { get; set; }
    public int Status { get; set; }
    public string Reason { get; set; } = string.Empty;
    public decimal Days { get; set; }
    public decimal? Hours { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
}
