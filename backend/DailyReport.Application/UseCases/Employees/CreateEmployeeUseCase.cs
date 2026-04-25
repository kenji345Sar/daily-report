using DailyReport.Application.Dtos;
using DailyReport.Domain.EmployeeAggregate;
using DailyReport.Domain.LeaveGrantAggregate;
using DailyReport.Domain.Shared.Services;
using DailyReport.Domain.StoreAggregate;

namespace DailyReport.Application.UseCases.Employees;

public class CreateEmployeeUseCase(
    IEmployeeRepository employeeRepository,
    IStoreRepository storeRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<EmployeeDto> ExecuteAsync(CreateEmployeeRequestDto dto)
    {
        return await unitOfWork.ExecuteAsync(async () =>
        {
            var store = await storeRepository.GetByIdAsync(dto.StoreId)
                ?? throw new KeyNotFoundException($"店舗ID {dto.StoreId} が見つかりません。");

            var employee = Employee.Create(
                dto.Name, dto.EmployeeNumber, dto.StoreId,
                dto.Position, (EmploymentType)dto.EmploymentType, dto.Email,
                dto.HireDate, (GrantBasis)dto.GrantBasis, dto.HoursPerDay,
                DateTime.UtcNow
            );

            var id = await employeeRepository.AddAsync(employee);
            var storeMap = new Dictionary<int, string> { { store.Id, store.Name } };
            return GetEmployeesUseCase.ToDto(employee, storeMap) with { Id = id };
        });
    }
}
