namespace DailyReport.Domain.EmployeeAggregate;

public interface IEmployeeRepository
{
    Task<Employee?> GetByIdAsync(int id);
    Task<IReadOnlyList<Employee>> GetAllAsync();
    Task<IReadOnlyList<Employee>> GetByStoreIdAsync(int storeId);
    Task<int> AddAsync(Employee employee);
    Task UpdateAsync(Employee employee);
}
