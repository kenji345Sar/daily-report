namespace DailyReport.Domain.Shared.Holiday;

public interface IHolidayRepository
{
    Task<IReadOnlyList<Holiday>> GetByRangeAsync(DateTime from, DateTime to);
    Task<int> AddAsync(Holiday holiday);
    Task DeleteAsync(int id);
}
