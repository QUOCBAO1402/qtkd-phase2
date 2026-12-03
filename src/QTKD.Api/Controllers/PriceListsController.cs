using Microsoft.AspNetCore.Mvc;
using QTKD.Api.DTOs;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/pricelists")]
public class PriceListsController : ControllerBase
{
    private readonly IPriceListService service;

    public PriceListsController(IPriceListService service)
    {
        this.service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<PriceListResponse>>> GetAll()
    {
        List<PriceListResponse> priceLists = await service.GetAllAsync();
        return Ok(priceLists);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PriceListResponse>> GetById(int id)
    {
        PriceListResponse? priceList = await service.GetByIdAsync(id);
        if (priceList == null)
        {
            return NotFound(new
            {
                statusCode = 404,
                errorCode = "NOT_FOUND",
                message = $"Không tìm thấy bảng giá có Id = {id}.",
                errors = Array.Empty<string>()
            });
        }

        return Ok(priceList);
    }

    [HttpPost]
    public async Task<ActionResult<PriceListResponse>> Create(CreatePriceListRequest input)
    {
        PriceListResponse created = await service.CreatePriceListAsync(input);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet("{id:int}/items")]
    public async Task<ActionResult<List<PriceItemResponse>>> GetItems(int id)
    {
        List<PriceItemResponse> items = await service.GetItemsAsync(id);
        return Ok(items);
    }

    [HttpPost("{id:int}/items")]
    public async Task<ActionResult<PriceItemResponse>> AddItem(int id, CreatePriceItemRequest input)
    {
        PriceItemResponse created = await service.AddItemAsync(id, input);
        return CreatedAtAction(nameof(GetItems), new { id }, created);
    }
}
