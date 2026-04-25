namespace DailyReport.Application.Dtos;

public record StoreDto(
    int Id, string Name, string Code, string Address,
    string Phone, bool IsActive, DateTime CreatedAt
);

public record CreateStoreRequestDto(string Name, string Code, string Address, string Phone);
public record UpdateStoreRequestDto(string Name, string Code, string Address, string Phone);
