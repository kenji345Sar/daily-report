using DailyReport.Domain.EmployeeAggregate;
using DailyReport.Domain.Shared.Services;

namespace DailyReport.Application.UseCases.Employees;

public class UpdateEmployeeUseCase(IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(int id, Dtos.UpdateEmployeeRequestDto dto)
    {
        await unitOfWork.ExecuteAsync(async () =>
        {
            var employee = await employeeRepository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"従業員ID {id} が見つかりません。");

            employee.Update(dto.Name, dto.StoreId, dto.Position,
                (EmploymentType)dto.EmploymentType, dto.Email, dto.HoursPerDay);
            await employeeRepository.UpdateAsync(employee);
        });
    }
}
