namespace DailyReport.Domain.StoreAggregate;

public interface IStoreRepository
{
    Task<Store?> GetByIdAsync(int id);
    Task<IReadOnlyList<Store>> GetAllAsync();
    Task<int> AddAsync(Store store);
    Task UpdateAsync(Store store);
}
