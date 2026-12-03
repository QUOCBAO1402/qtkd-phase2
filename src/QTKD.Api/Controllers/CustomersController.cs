using Microsoft.AspNetCore.Mvc;
using QTKD.Api.DTOs;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomersController : ControllerBase
{
    private readonly ICustomerService service;

    public CustomersController(ICustomerService service)
    {
        this.service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<CustomerResponse>>> GetAll()
    {
        List<CustomerResponse> customers = await service.GetAllAsync();
        return Ok(customers);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CustomerResponse>> GetById(int id)
    {
        CustomerResponse? customer = await service.GetByIdAsync(id);
        if (customer == null)
        {
            return NotFound(new
            {
                statusCode = 404,
                errorCode = "NOT_FOUND",
                message = $"Không tìm thấy khách hàng có Id = {id}.",
                errors = Array.Empty<string>()
            });
        }

        return Ok(customer);
    }

    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> Create(CustomerRequest input)
    {
        CustomerResponse created = await service.CreateAsync(input);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CustomerResponse>> Update(int id, CustomerRequest input)
    {
        CustomerResponse updated = await service.UpdateAsync(id, input);
        return Ok(updated);
    }
}
