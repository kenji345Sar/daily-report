using DailyReport.Application.Dtos;
using DailyReport.Domain.EmployeeAggregate;
using DailyReport.Domain.LeaveGrantAggregate;
using DailyReport.Domain.StoreAggregate;

namespace DailyReport.Application.UseCases.Employees;

public class GetEmployeesUseCase(IEmployeeRepository employeeRepository, IStoreRepository storeRepository)
{
    public async Task<IReadOnlyList<EmployeeDto>> ExecuteAsync(int? storeId = null)
    {
        var employees = storeId.HasValue
            ? await employeeRepository.GetByStoreIdAsync(storeId.Value)
            : await employeeRepository.GetAllAsync();

        var stores = await storeRepository.GetAllAsync();
        var storeMap = stores.ToDictionary(s => s.Id, s => s.Name);

        return employees.Select(e => ToDto(e, storeMap)).ToList();
    }

    internal static EmployeeDto ToDto(Employee e, Dictionary<int, string> storeMap) => new(
        e.Id, e.Name, e.EmployeeNumber,
        e.StoreId, storeMap.GetValueOrDefault(e.StoreId, "不明"),
        e.Position, (int)e.EmploymentType, GetEmploymentTypeName(e.EmploymentType),
        e.Email, e.HireDate, e.IsActive,
        (int)e.GrantBasis, e.GrantBasis == GrantBasis.EntryDate ? "入社日基準" : "一斉付与基準",
        e.HoursPerDay, e.CreatedAt
    );

    private static string GetEmploymentTypeName(EmploymentType t) => t switch
    {
        EmploymentType.FullTime => "正社員",
        EmploymentType.Contract => "契約社員",
        EmploymentType.PartTime => "パート・アルバイト",
        _ => "不明"
    };
}
