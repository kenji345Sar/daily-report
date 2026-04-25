namespace DailyReport.Domain.Shared.Services;

public interface IUnitOfWork : IDisposable
{
    Task<T> ExecuteAsync<T>(Func<Task<T>> action);
    Task ExecuteAsync(Func<Task> action);
}
