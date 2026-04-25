using DailyReport.Application.Dtos;
using DailyReport.Domain.EmployeeAggregate;
using DailyReport.Domain.Shared.Services;
using DailyReport.Domain.ShiftAggregate;
using DailyReport.Domain.ShiftPatternAggregate;
using DailyReport.Domain.StoreAggregate;

namespace DailyReport.Application.UseCases.Shifts;

public class UpsertShiftUseCase(
    IShiftAssignmentRepository shiftRepo,
    IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(UpsertShiftRequestDto dto)
    {
        await unitOfWork.ExecuteAsync(async () =>
        {
            var existing = await shiftRepo.GetByEmployeeDateAsync(dto.EmployeeId, dto.Date);
            if (existing != null)
            {
                existing.Update(dto.ShiftPatternId, dto.Note, DateTime.UtcNow);
                await shiftRepo.UpsertAsync(existing);
            }
            else
            {
                var assignment = ShiftAssignment.Create(
                    dto.EmployeeId, dto.Date, dto.ShiftPatternId, dto.Note, DateTime.UtcNow);
                await shiftRepo.UpsertAsync(assignment);
            }
        });
    }
}

public class BulkUpsertShiftUseCase(
    IShiftAssignmentRepository shiftRepo,
    IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(BulkUpsertShiftRequestDto dto)
    {
        await unitOfWork.ExecuteAsync(async () =>
        {
            foreach (var s in dto.Shifts)
            {
                var assignment = ShiftAssignment.Create(
                    s.EmployeeId, s.Date, s.ShiftPatternId, s.Note, DateTime.UtcNow);
                await shiftRepo.UpsertAsync(assignment);
            }
        });
    }
}

public class GetMonthlyShiftTableUseCase(
    IShiftAssignmentRepository shiftRepo,
    IEmployeeRepository employeeRepo,
    IShiftPatternRepository patternRepo,
    IStoreRepository storeRepo)
{
    public async Task<MonthlyShiftTableDto> ExecuteAsync(int storeId, int year, int month)
    {
        var store = await storeRepo.GetByIdAsync(storeId)
            ?? throw new KeyNotFoundException($"店舗ID {storeId} が見つかりません。");

        var employees = await employeeRepo.GetByStoreIdAsync(storeId);
        var patterns = await patternRepo.GetAllAsync();
        var patternMap = patterns.ToDictionary(p => p.Id);

        var assignments = await shiftRepo.GetByStoreMonthAsync(storeId, year, month);
        var assignmentMap = assignments
            .GroupBy(a => a.EmployeeId)
            .ToDictionary(g => g.Key, g => g.ToDictionary(a => a.Date.Date));

        var daysInMonth = DateTime.DaysInMonth(year, month);

        var rows = employees.Where(e => e.IsActive).Select(emp =>
        {
            var empAssignments = assignmentMap.GetValueOrDefault(emp.Id) ?? new Dictionary<DateTime, ShiftAssignment>();
            var days = Enumerable.Range(1, daysInMonth).Select(d =>
            {
                var date = new DateTime(year, month, d);
                empAssignments.TryGetValue(date, out var a);
                var pattern = a?.ShiftPatternId != null && patternMap.TryGetValue(a.ShiftPatternId.Value, out var p) ? p : null;

                return new ShiftDayCellDto(
                    date, a?.ShiftPatternId, pattern?.Code ?? (a != null ? "休" : ""),
                    pattern?.StartTime.ToString("HH:mm"), pattern?.EndTime.ToString("HH:mm"),
                    a?.Note ?? ""
                );
            }).ToList();

            return new ShiftEmployeeRowDto(emp.Id, emp.Name, days);
        }).ToList();

        return new MonthlyShiftTableDto(storeId, store.Name, year, month, rows);
    }
}
