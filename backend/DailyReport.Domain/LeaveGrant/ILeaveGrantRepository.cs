namespace DailyReport.Domain.LeaveGrantAggregate;

public interface ILeaveGrantRepository
{
    Task<LeaveGrant?> GetByIdAsync(int id);
    Task<IReadOnlyList<LeaveGrant>> GetByEmployeeIdAsync(int employeeId);

    /// <summary>指定日時点で有効（未失効）な付与を古い順に返す</summary>
    Task<IReadOnlyList<LeaveGrant>> GetActiveGrantsAsync(int employeeId, DateTime asOf);

    Task<int> AddAsync(LeaveGrant grant);
    Task UpdateAsync(LeaveGrant grant);
}
