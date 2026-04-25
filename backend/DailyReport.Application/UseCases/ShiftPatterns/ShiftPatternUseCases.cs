using DailyReport.Application.Dtos;
using DailyReport.Domain.Shared.Services;
using DailyReport.Domain.ShiftPatternAggregate;

namespace DailyReport.Application.UseCases.ShiftPatterns;

public class GetShiftPatternsUseCase(IShiftPatternRepository repo)
{
    public async Task<IReadOnlyList<ShiftPatternDto>> ExecuteAsync()
    {
        var patterns = await repo.GetAllAsync();
        return patterns.Select(p => new ShiftPatternDto(
            p.Id, p.Name, p.Code,
            p.StartTime.ToString("HH:mm"), p.EndTime.ToString("HH:mm"),
            p.BreakMinutes, p.WorkingHours, p.Color, p.IsActive, p.CreatedAt
        )).ToList();
    }
}

public class CreateShiftPatternUseCase(IShiftPatternRepository repo, IUnitOfWork unitOfWork)
{
    public async Task<ShiftPatternDto> ExecuteAsync(CreateShiftPatternRequestDto dto)
    {
        var start = TimeOnly.Parse(dto.StartTime);
        var end = TimeOnly.Parse(dto.EndTime);
        var pattern = ShiftPattern.Create(dto.Name, dto.Code, start, end, dto.BreakMinutes, dto.Color, DateTime.UtcNow);

        var id = await unitOfWork.ExecuteAsync(async () => await repo.AddAsync(pattern));

        return new ShiftPatternDto(
            id, pattern.Name, pattern.Code,
            pattern.StartTime.ToString("HH:mm"), pattern.EndTime.ToString("HH:mm"),
            pattern.BreakMinutes, pattern.WorkingHours, pattern.Color, pattern.IsActive, pattern.CreatedAt
        );
    }
}

public class UpdateShiftPatternUseCase(IShiftPatternRepository repo, IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(int id, UpdateShiftPatternRequestDto dto)
    {
        await unitOfWork.ExecuteAsync(async () =>
        {
            var pattern = await repo.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"シフトパターンID {id} が見つかりません。");

            var start = TimeOnly.Parse(dto.StartTime);
            var end = TimeOnly.Parse(dto.EndTime);
            pattern.Update(dto.Name, dto.Code, start, end, dto.BreakMinutes, dto.Color);
            await repo.UpdateAsync(pattern);
        });
    }
}
