using DailyReport.Application.Dtos;
using DailyReport.Domain.EmployeeAggregate;
using DailyReport.Domain.LeaveGrantAggregate;
using DailyReport.Domain.Shared.Services;

namespace DailyReport.Application.UseCases.LeaveGrants;

/// <summary>
/// 有給付与ユースケース。勤続年数に応じた法定日数を自動計算し、
/// 未付与分をまとめて付与する。
/// </summary>
public class GrantLeaveUseCase(
    IEmployeeRepository employeeRepository,
    ILeaveGrantRepository grantRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<IReadOnlyList<LeaveGrantDto>> ExecuteAsync(int employeeId, DateTime? asOfDate = null)
    {
        var asOf = asOfDate ?? DateTime.UtcNow;

        return await unitOfWork.ExecuteAsync(async () =>
        {
            var employee = await employeeRepository.GetByIdAsync(employeeId)
                ?? throw new KeyNotFoundException($"従業員ID {employeeId} が見つかりません。");

            var existingGrants = await grantRepository.GetByEmployeeIdAsync(employeeId);

            // 未付与分を抽出（ドメインポリシー）
            var pendingGrants = LeaveGrantPolicy.FindPendingGrants(
                employee.HireDate, employee.GrantBasis, asOf, existingGrants);

            var newGrants = new List<LeaveGrantDto>();
            foreach (var (grantDate, days, serviceMonths) in pendingGrants)
            {
                var grant = LeaveGrant.Create(employeeId, grantDate, days, serviceMonths, DateTime.UtcNow);
                var id = await grantRepository.AddAsync(grant);

                newGrants.Add(new LeaveGrantDto(
                    id, employeeId, grantDate, grant.ExpiryDate,
                    days, 0, days, serviceMonths, grant.IsActiveOn(asOf), false, grant.CreatedAt));
            }

            return newGrants;
        });
    }
}
