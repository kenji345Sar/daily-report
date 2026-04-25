namespace DailyReport.Domain.AnnualLeaveAggregate;

public interface IAnnualLeaveRepository
{
    Task<AnnualLeave?> GetByIdAsync(int id);
    Task<IReadOnlyList<AnnualLeave>> GetByEmployeeIdAsync(int employeeId);
    Task<IReadOnlyList<AnnualLeave>> GetAllAsync();
    Task<int> AddAsync(AnnualLeave leave);
    Task UpdateAsync(AnnualLeave leave);

    /// <summary>承認済み・申請中の取得済み日数を計算</summary>
    Task<decimal> GetUsedDaysAsync(int employeeId);
}
