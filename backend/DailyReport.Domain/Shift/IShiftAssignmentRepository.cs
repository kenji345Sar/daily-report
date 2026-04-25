namespace DailyReport.Domain.ShiftAggregate;

public interface IShiftAssignmentRepository
{
    Task<ShiftAssignment?> GetByIdAsync(int id);
    Task<ShiftAssignment?> GetByEmployeeDateAsync(int employeeId, DateTime date);
    Task<IReadOnlyList<ShiftAssignment>> GetByStoreMonthAsync(int storeId, int year, int month);
    Task<IReadOnlyList<ShiftAssignment>> GetByEmployeeMonthAsync(int employeeId, int year, int month);
    Task<int> UpsertAsync(ShiftAssignment assignment);
    Task DeleteAsync(int id);
}
