using DailyReport.Application.Dtos;
using DailyReport.Domain.Shared.Holiday;
using DailyReport.Domain.Shared.Services;

namespace DailyReport.Application.UseCases.Holidays;

public class GetHolidaysUseCase(IHolidayRepository repo)
{
    public async Task<IReadOnlyList<HolidayDto>> ExecuteAsync(int year)
    {
        var from = new DateTime(year, 1, 1);
        var to = new DateTime(year, 12, 31);
        var holidays = await repo.GetByRangeAsync(from, to);
        return holidays.Select(h => new HolidayDto(h.Id, h.Date, h.Name)).ToList();
    }
}

public class CreateHolidayUseCase(IHolidayRepository repo, IUnitOfWork unitOfWork)
{
    public async Task<HolidayDto> ExecuteAsync(CreateHolidayRequestDto dto)
    {
        var holiday = Holiday.Create(dto.Date, dto.Name);
        var id = await unitOfWork.ExecuteAsync(async () => await repo.AddAsync(holiday));
        return new HolidayDto(id, holiday.Date, holiday.Name);
    }
}

public class DeleteHolidayUseCase(IHolidayRepository repo, IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(int id)
    {
        await unitOfWork.ExecuteAsync(async () => await repo.DeleteAsync(id));
    }
}
