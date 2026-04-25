namespace DailyReport.Application.Dtos;

public record ShiftPatternDto(
    int Id, string Name, string Code,
    string StartTime, string EndTime,
    int BreakMinutes, decimal WorkingHours,
    string Color, bool IsActive, DateTime CreatedAt
);

public record CreateShiftPatternRequestDto(
    string Name, string Code,
    string StartTime, string EndTime,
    int BreakMinutes, string Color
);

public record UpdateShiftPatternRequestDto(
    string Name, string Code,
    string StartTime, string EndTime,
    int BreakMinutes, string Color
);
