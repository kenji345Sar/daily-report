using DailyReport.Domain.AnnualLeaveAggregate;
using DailyReport.Domain.Shared.Services;

namespace DailyReport.Application.UseCases.AnnualLeaves;

public class ApproveAnnualLeaveUseCase(IAnnualLeaveRepository leaveRepository, IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(int id)
    {
        await unitOfWork.ExecuteAsync(async () =>
        {
            var leave = await leaveRepository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"休暇申請ID {id} が見つかりません。");

            leave.Approve(DateTime.UtcNow);
            await leaveRepository.UpdateAsync(leave);
        });
    }
}
