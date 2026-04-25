using DailyReport.Application.Dtos;
using DailyReport.Domain.AnnualLeaveAggregate;
using DailyReport.Domain.EmployeeAggregate;
using DailyReport.Domain.LeaveGrantAggregate;
using DailyReport.Domain.Shared.Holiday;
using DailyReport.Domain.Shared.Services;

namespace DailyReport.Application.UseCases.AnnualLeaves;

public class CreateAnnualLeaveUseCase(
    IAnnualLeaveRepository leaveRepository,
    IEmployeeRepository employeeRepository,
    ILeaveGrantRepository grantRepository,
    IHolidayRepository holidayRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<int> ExecuteAsync(CreateAnnualLeaveRequestDto dto)
    {
        return await unitOfWork.ExecuteAsync(async () =>
        {
            var employee = await employeeRepository.GetByIdAsync(dto.EmployeeId)
                ?? throw new KeyNotFoundException($"従業員ID {dto.EmployeeId} が見つかりません。");

            var holidays = await holidayRepository.GetByRangeAsync(dto.StartDate, dto.EndDate);
            var holidaySet = holidays.Select(h => h.Date).ToHashSet() as IReadOnlySet<DateTime>;

            var leaveType = (LeaveType)dto.LeaveType;
            AnnualLeave leave;

            if (leaveType == LeaveType.Hourly)
            {
                if (!dto.Hours.HasValue)
                    throw new ArgumentException("時間休の場合、時間数の指定が必要です。");

                // 時間休上限チェック（ドメインサービス）
                var allLeaves = await leaveRepository.GetByEmployeeIdAsync(dto.EmployeeId);
                var allGrants = await grantRepository.GetByEmployeeIdAsync(dto.EmployeeId);
                var latestGrant = allGrants.OrderByDescending(g => g.GrantDate).FirstOrDefault()
                    ?? throw new InvalidOperationException("有給付与記録がありません。先に付与を実行してください。");

                var newHourlyDays = Math.Round(dto.Hours.Value / employee.HoursPerDay, 2);
                LeaveBalanceService.EnsureHourlyLeaveWithinLimit(allLeaves, latestGrant, newHourlyDays);

                leave = AnnualLeave.CreateHourly(
                    dto.EmployeeId, dto.StartDate, dto.Hours.Value,
                    employee.HoursPerDay, dto.Reason, DateTime.UtcNow, holidaySet);
            }
            else
            {
                leave = AnnualLeave.Create(
                    dto.EmployeeId, dto.StartDate, dto.EndDate,
                    leaveType, dto.Reason, DateTime.UtcNow, holidaySet);
            }

            // 残数チェック＋FIFO消化（ドメインサービス）
            var activeGrants = await grantRepository.GetActiveGrantsAsync(dto.EmployeeId, DateTime.UtcNow);
            var consumedGrants = LeaveBalanceService.ValidateAndConsume(activeGrants, leave.Days);
            foreach (var grant in consumedGrants)
                await grantRepository.UpdateAsync(grant);

            return await leaveRepository.AddAsync(leave);
        });
    }
}
