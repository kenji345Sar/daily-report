namespace DailyReport.Domain.ShiftPatternAggregate;

public interface IShiftPatternRepository
{
    Task<ShiftPattern?> GetByIdAsync(int id);
    Task<IReadOnlyList<ShiftPattern>> GetAllAsync();
    Task<int> AddAsync(ShiftPattern pattern);
    Task UpdateAsync(ShiftPattern pattern);
}
