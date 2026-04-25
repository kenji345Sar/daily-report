using Dapper;
using DailyReport.Domain.LeaveGrantAggregate;
using DailyReport.Infrastructure.Data;

namespace DailyReport.Infrastructure.Repositories;

public class LeaveGrantRepository(DbConnectionFactory connectionFactory, DapperUnitOfWork unitOfWork) : ILeaveGrantRepository
{
    private const string SelectColumns =
        @"id, employee_id AS EmployeeId, grant_date AS GrantDate, expiry_date AS ExpiryDate,
          granted_days AS GrantedDays, used_days AS UsedDays, service_months AS ServiceMonths,
          created_at AS CreatedAt";

    public async Task<LeaveGrant?> GetByIdAsync(int id)
    {
        using var connection = connectionFactory.CreateConnection();
        var row = await connection.QuerySingleOrDefaultAsync<LeaveGrantRow>(
            $"SELECT {SelectColumns} FROM leave_grants WHERE id = @Id", new { Id = id });
        return row == null ? null : MapToEntity(row);
    }

    public async Task<IReadOnlyList<LeaveGrant>> GetByEmployeeIdAsync(int employeeId)
    {
        using var connection = connectionFactory.CreateConnection();
        var rows = await connection.QueryAsync<LeaveGrantRow>(
            $"SELECT {SelectColumns} FROM leave_grants WHERE employee_id = @EmployeeId ORDER BY grant_date",
            new { EmployeeId = employeeId });
        return rows.Select(MapToEntity).ToList();
    }

    public async Task<IReadOnlyList<LeaveGrant>> GetActiveGrantsAsync(int employeeId, DateTime asOf)
    {
        using var connection = connectionFactory.CreateConnection();
        var rows = await connection.QueryAsync<LeaveGrantRow>(
            $@"SELECT {SelectColumns} FROM leave_grants
               WHERE employee_id = @EmployeeId AND expiry_date > @AsOf
               ORDER BY grant_date",
            new { EmployeeId = employeeId, AsOf = asOf.Date });
        return rows.Select(MapToEntity).ToList();
    }

    public async Task<int> AddAsync(LeaveGrant grant)
    {
        return await unitOfWork.Connection.ExecuteScalarAsync<int>(
            @"INSERT INTO leave_grants (employee_id, grant_date, expiry_date, granted_days, used_days, service_months, created_at)
              VALUES (@EmployeeId, @GrantDate, @ExpiryDate, @GrantedDays, @UsedDays, @ServiceMonths, @CreatedAt)
              RETURNING id",
            new
            {
                grant.EmployeeId,
                grant.GrantDate,
                grant.ExpiryDate,
                grant.GrantedDays,
                grant.UsedDays,
                grant.ServiceMonths,
                grant.CreatedAt
            },
            unitOfWork.Transaction);
    }

    public async Task UpdateAsync(LeaveGrant grant)
    {
        await unitOfWork.Connection.ExecuteAsync(
            @"UPDATE leave_grants SET used_days = @UsedDays WHERE id = @Id",
            new { grant.Id, grant.UsedDays },
            unitOfWork.Transaction);
    }

    private static LeaveGrant MapToEntity(LeaveGrantRow row)
    {
        var grant = (LeaveGrant)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(LeaveGrant));
        SetProp(grant, nameof(LeaveGrant.Id), row.Id);
        SetProp(grant, nameof(LeaveGrant.EmployeeId), row.EmployeeId);
        SetProp(grant, nameof(LeaveGrant.GrantDate), row.GrantDate);
        SetProp(grant, nameof(LeaveGrant.ExpiryDate), row.ExpiryDate);
        SetProp(grant, nameof(LeaveGrant.GrantedDays), row.GrantedDays);
        SetProp(grant, nameof(LeaveGrant.UsedDays), row.UsedDays);
        SetProp(grant, nameof(LeaveGrant.ServiceMonths), row.ServiceMonths);
        SetProp(grant, nameof(LeaveGrant.CreatedAt), row.CreatedAt);
        return grant;
    }

    private static void SetProp<T>(LeaveGrant grant, string name, T value)
    {
        typeof(LeaveGrant).GetProperty(name)!.SetValue(grant, value);
    }
}

internal class LeaveGrantRow
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public DateTime GrantDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    public decimal GrantedDays { get; set; }
    public decimal UsedDays { get; set; }
    public int ServiceMonths { get; set; }
    public DateTime CreatedAt { get; set; }
}
