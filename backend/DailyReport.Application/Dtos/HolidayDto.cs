namespace DailyReport.Application.Dtos;

public record HolidayDto(int Id, DateTime Date, string Name);
public record CreateHolidayRequestDto(DateTime Date, string Name);
