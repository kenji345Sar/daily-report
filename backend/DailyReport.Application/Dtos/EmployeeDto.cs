namespace DailyReport.Application.Dtos;

public record EmployeeDto(
    int Id, string Name, string EmployeeNumber,
    int StoreId, string StoreName,
    string Position, int EmploymentType, string EmploymentTypeName,
    string Email, DateTime HireDate, bool IsActive,
    int GrantBasis, string GrantBasisName,
    decimal HoursPerDay, DateTime CreatedAt
);

public record CreateEmployeeRequestDto(
    string Name, string EmployeeNumber, int StoreId,
    string Position, int EmploymentType, string Email,
    DateTime HireDate, int GrantBasis, decimal HoursPerDay
);

public record UpdateEmployeeRequestDto(
    string Name, int StoreId, string Position,
    int EmploymentType, string Email, decimal HoursPerDay
);
