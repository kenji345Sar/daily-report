using DailyReport.Application.Dtos;
using DailyReport.Domain.Shared.Services;
using DailyReport.Domain.StoreAggregate;

namespace DailyReport.Application.UseCases.Stores;

public class GetStoresUseCase(IStoreRepository storeRepository)
{
    public async Task<IReadOnlyList<StoreDto>> ExecuteAsync()
    {
        var stores = await storeRepository.GetAllAsync();
        return stores.Select(s => new StoreDto(
            s.Id, s.Name, s.Code, s.Address, s.Phone, s.IsActive, s.CreatedAt
        )).ToList();
    }
}

public class CreateStoreUseCase(IStoreRepository storeRepository, IUnitOfWork unitOfWork)
{
    public async Task<StoreDto> ExecuteAsync(CreateStoreRequestDto dto)
    {
        var store = Store.Create(dto.Name, dto.Code, dto.Address, dto.Phone, DateTime.UtcNow);
        var id = await unitOfWork.ExecuteAsync(async () => await storeRepository.AddAsync(store));
        return new StoreDto(id, store.Name, store.Code, store.Address, store.Phone, store.IsActive, store.CreatedAt);
    }
}

public class UpdateStoreUseCase(IStoreRepository storeRepository, IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(int id, UpdateStoreRequestDto dto)
    {
        await unitOfWork.ExecuteAsync(async () =>
        {
            var store = await storeRepository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"店舗ID {id} が見つかりません。");
            store.Update(dto.Name, dto.Code, dto.Address, dto.Phone);
            await storeRepository.UpdateAsync(store);
        });
    }
}
