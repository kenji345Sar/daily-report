using DailyReport.Application.Dtos;
using DailyReport.Domain.EmployeeAggregate;
using DailyReport.Domain.LeaveGrantAggregate;

namespace DailyReport.Application.UseCases.LeaveGrants;

public class GetLeaveGrantsUseCase(
    ILeaveGrantRepository grantRepository,
    IEmployeeRepository employeeRepository)
{
    public async Task<IReadOnlyList<LeaveGrantDto>> ExecuteAsync(int employeeId, DateTime? asOfDate = null)
    {
        var asOf = asOfDate ?? DateTime.UtcNow;

        var employee = await employeeRepository.GetByIdAsync(employeeId)
            ?? throw new KeyNotFoundException($"従業員ID {employeeId} が見つかりません。");

        var existingGrants = await grantRepository.GetByEmployeeIdAsync(employeeId);

        var result = new List<LeaveGrantDto>();

        // 既存付与
        foreach (var g in existingGrants)
        {
            result.Add(new LeaveGrantDto(
                g.Id, g.EmployeeId, g.GrantDate, g.ExpiryDate,
                g.GrantedDays, g.UsedDays, g.RemainingDays,
                g.ServiceMonths, g.IsActiveOn(asOf), false, g.CreatedAt));
        }

        // 未付与の将来予定（ドメインポリシー）
        var pendingGrants = LeaveGrantPolicy.FindPendingGrants(
            employee.HireDate, employee.GrantBasis, asOf, existingGrants);

        foreach (var (grantDate, days, serviceMonths) in pendingGrants)
        {
            result.Add(new LeaveGrantDto(
                0, employeeId, grantDate, grantDate.AddYears(2),
                days, 0, days, serviceMonths,
                asOf.Date < grantDate.AddYears(2).Date, true, default));
        }

        return result.OrderBy(g => g.GrantDate).ToList();
    }
}
