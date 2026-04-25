using DailyReport.Application.UseCases.AnnualLeaves;
using DailyReport.Application.UseCases.Attendances;
using DailyReport.Application.UseCases.Employees;
using DailyReport.Application.UseCases.Holidays;
using DailyReport.Application.UseCases.LeaveBalance;
using DailyReport.Application.UseCases.LeaveGrants;
using DailyReport.Application.UseCases.ShiftPatterns;
using DailyReport.Application.UseCases.Shifts;
using DailyReport.Application.UseCases.Stores;
using DailyReport.Domain.AnnualLeaveAggregate;
using DailyReport.Domain.AttendanceAggregate;
using DailyReport.Domain.EmployeeAggregate;
using DailyReport.Domain.LeaveGrantAggregate;
using DailyReport.Domain.Shared.Holiday;
using DailyReport.Domain.Shared.Services;
using DailyReport.Domain.ShiftAggregate;
using DailyReport.Domain.ShiftPatternAggregate;
using DailyReport.Domain.StoreAggregate;
using DailyReport.Infrastructure.Data;
using DailyReport.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Dapper
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("接続文字列 'DefaultConnection' が設定されていません。");
builder.Services.AddSingleton(new DbConnectionFactory(connectionString));
builder.Services.AddScoped<DapperUnitOfWork>();
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<DapperUnitOfWork>());

// Repositories
builder.Services.AddScoped<IStoreRepository, StoreRepository>();
builder.Services.AddScoped<IShiftPatternRepository, ShiftPatternRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IAnnualLeaveRepository, AnnualLeaveRepository>();
builder.Services.AddScoped<ILeaveGrantRepository, LeaveGrantRepository>();
builder.Services.AddScoped<IHolidayRepository, HolidayRepository>();
builder.Services.AddScoped<IShiftAssignmentRepository, ShiftAssignmentRepository>();
builder.Services.AddScoped<IAttendanceRecordRepository, AttendanceRecordRepository>();

// Use Cases - Stores
builder.Services.AddScoped<GetStoresUseCase>();
builder.Services.AddScoped<CreateStoreUseCase>();
builder.Services.AddScoped<UpdateStoreUseCase>();

// Use Cases - ShiftPatterns
builder.Services.AddScoped<GetShiftPatternsUseCase>();
builder.Services.AddScoped<CreateShiftPatternUseCase>();
builder.Services.AddScoped<UpdateShiftPatternUseCase>();

// Use Cases - Employees
builder.Services.AddScoped<GetEmployeesUseCase>();
builder.Services.AddScoped<CreateEmployeeUseCase>();
builder.Services.AddScoped<UpdateEmployeeUseCase>();

// Use Cases - Annual Leaves
builder.Services.AddScoped<GetAnnualLeavesUseCase>();
builder.Services.AddScoped<CreateAnnualLeaveUseCase>();
builder.Services.AddScoped<ApproveAnnualLeaveUseCase>();
builder.Services.AddScoped<RejectAnnualLeaveUseCase>();
builder.Services.AddScoped<CancelAnnualLeaveUseCase>();
builder.Services.AddScoped<GetMonthlyLeaveDaysUseCase>();
builder.Services.AddScoped<GetEmployeeLeaveOverviewUseCase>();

// Use Cases - Leave Grants
builder.Services.AddScoped<GrantLeaveUseCase>();
builder.Services.AddScoped<GetLeaveGrantsUseCase>();

// Use Cases - Leave Balance
builder.Services.AddScoped<GetLeaveBalanceUseCase>();

// Use Cases - Holidays
builder.Services.AddScoped<GetHolidaysUseCase>();
builder.Services.AddScoped<CreateHolidayUseCase>();
builder.Services.AddScoped<DeleteHolidayUseCase>();

// Use Cases - Shifts
builder.Services.AddScoped<UpsertShiftUseCase>();
builder.Services.AddScoped<BulkUpsertShiftUseCase>();
builder.Services.AddScoped<GetMonthlyShiftTableUseCase>();

// Use Cases - Attendances
builder.Services.AddScoped<CreateAttendanceUseCase>();
builder.Services.AddScoped<UpdateAttendanceUseCase>();
builder.Services.AddScoped<GetAttendancesUseCase>();
builder.Services.AddScoped<GetMonthlyAttendanceSummaryUseCase>();

// CORS
var corsOrigins = builder.Configuration.GetSection("CorsOrigins").Get<string[]>()
    ?? new[] { "http://localhost:5173" };
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(corsOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<DailyReport.Api.Middleware.ExceptionHandlingMiddleware>();
app.UseCors();
app.UseAuthorization();
app.MapControllers();

// DB初期化
var dbFactory = app.Services.GetRequiredService<DbConnectionFactory>();
new DatabaseInitializer(dbFactory).Initialize();

app.Run();
