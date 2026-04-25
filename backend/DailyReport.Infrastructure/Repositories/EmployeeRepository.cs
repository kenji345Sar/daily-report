using Dapper;
using DailyReport.Domain.EmployeeAggregate;
using DailyReport.Domain.LeaveGrantAggregate;
using DailyReport.Infrastructure.Data;

namespace DailyReport.Infrastructure.Repositories;

public class EmployeeRepository(DbConnectionFactory connectionFactory, DapperUnitOfWork unitOfWork) : IEmployeeRepository
{
    private const string Cols =
        @"id, name, employee_number AS EmployeeNumber, store_id AS StoreId,
          position, employment_type AS EmploymentType, email,
          hire_date AS HireDate, is_active AS IsActive,
          grant_basis AS GrantBasis, hours_per_day AS HoursPerDay,
          created_at AS CreatedAt";

    public async Task<Employee?> GetByIdAsync(int id)
    {
        using var conn = connectionFactory.CreateConnection();
        var row = await conn.QuerySingleOrDefaultAsync<EmployeeRow>(
            $"SELECT {Cols} FROM employees WHERE id = @Id", new { Id = id });
        return row == null ? null : Map(row);
    }

    public async Task<IReadOnlyList<Employee>> GetAllAsync()
    {
        using var conn = connectionFactory.CreateConnection();
        var rows = await conn.QueryAsync<EmployeeRow>(
            $"SELECT {Cols} FROM employees ORDER BY employee_number");
        return rows.Select(Map).ToList();
    }

    public async Task<IReadOnlyList<Employee>> GetByStoreIdAsync(int storeId)
    {
        using var conn = connectionFactory.CreateConnection();
        var rows = await conn.QueryAsync<EmployeeRow>(
            $"SELECT {Cols} FROM employees WHERE store_id = @StoreId ORDER BY employee_number",
            new { StoreId = storeId });
        return rows.Select(Map).ToList();
    }

    public async Task<int> AddAsync(Employee employee)
    {
        return await unitOfWork.Connection.ExecuteScalarAsync<int>(
            @"INSERT INTO employees (name, employee_number, store_id, position, employment_type, email,
              hire_date, is_active, grant_basis, hours_per_day, created_at)
              VALUES (@Name, @EmployeeNumber, @StoreId, @Position, @EmploymentType, @Email,
              @HireDate, @IsActive, @GrantBasis, @HoursPerDay, @CreatedAt) RETURNING id",
            new
            {
                employee.Name, employee.EmployeeNumber, employee.StoreId,
                employee.Position, EmploymentType = (int)employee.EmploymentType, employee.Email,
                employee.HireDate, employee.IsActive,
                GrantBasis = (int)employee.GrantBasis, employee.HoursPerDay, employee.CreatedAt
            },
            unitOfWork.Transaction);
    }

    public async Task UpdateAsync(Employee employee)
    {
        await unitOfWork.Connection.ExecuteAsync(
            @"UPDATE employees SET name=@Name, store_id=@StoreId, position=@Position,
              employment_type=@EmploymentType, email=@Email, is_active=@IsActive,
              hours_per_day=@HoursPerDay WHERE id=@Id",
            new
            {
                employee.Id, employee.Name, employee.StoreId, employee.Position,
                EmploymentType = (int)employee.EmploymentType, employee.Email,
                employee.IsActive, employee.HoursPerDay
            },
            unitOfWork.Transaction);
    }

    private static Employee Map(EmployeeRow r)
    {
        var e = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(e, nameof(Employee.Id), r.Id); Set(e, nameof(Employee.Name), r.Name);
        Set(e, nameof(Employee.EmployeeNumber), r.EmployeeNumber);
        Set(e, nameof(Employee.StoreId), r.StoreId);
        Set(e, nameof(Employee.Position), r.Position);
        Set(e, nameof(Employee.EmploymentType), (EmploymentType)r.EmploymentType);
        Set(e, nameof(Employee.Email), r.Email);
        Set(e, nameof(Employee.HireDate), r.HireDate);
        Set(e, nameof(Employee.IsActive), r.IsActive);
        Set(e, nameof(Employee.GrantBasis), (GrantBasis)r.GrantBasis);
        Set(e, nameof(Employee.HoursPerDay), r.HoursPerDay);
        Set(e, nameof(Employee.CreatedAt), r.CreatedAt);
        return e;
    }

    private static void Set<T>(Employee e, string n, T v) => typeof(Employee).GetProperty(n)!.SetValue(e, v);
}

internal class EmployeeRow
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string EmployeeNumber { get; set; } = string.Empty;
    public int StoreId { get; set; }
    public string Position { get; set; } = string.Empty;
    public int EmploymentType { get; set; }
    public string Email { get; set; } = string.Empty;
    public DateTime HireDate { get; set; }
    public bool IsActive { get; set; }
    public int GrantBasis { get; set; }
    public decimal HoursPerDay { get; set; }
    public DateTime CreatedAt { get; set; }
}
