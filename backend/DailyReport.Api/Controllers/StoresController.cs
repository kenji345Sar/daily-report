using Microsoft.AspNetCore.Mvc;
using DailyReport.Application.Dtos;
using DailyReport.Application.UseCases.Stores;

namespace DailyReport.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StoresController(
    GetStoresUseCase getStoresUseCase,
    CreateStoreUseCase createStoreUseCase,
    UpdateStoreUseCase updateStoreUseCase) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StoreDto>>> GetAll()
    {
        return Ok(await getStoresUseCase.ExecuteAsync());
    }

    [HttpPost]
    public async Task<ActionResult<StoreDto>> Create(CreateStoreRequestDto dto)
    {
        var store = await createStoreUseCase.ExecuteAsync(dto);
        return CreatedAtAction(nameof(GetAll), new { id = store.Id }, store);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> Update(int id, UpdateStoreRequestDto dto)
    {
        await updateStoreUseCase.ExecuteAsync(id, dto);
        return NoContent();
    }
}
