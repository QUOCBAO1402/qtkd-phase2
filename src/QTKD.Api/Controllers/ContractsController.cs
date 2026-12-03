using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using QTKD.Api.DTOs;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/contracts")]
public class ContractsController : ControllerBase
{
    private readonly IContractService service;

    public ContractsController(IContractService service)
    {
        this.service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<ContractResponse>>> GetAll()
    {
        List<ContractResponse> contracts = await service.GetAllAsync();
        return Ok(contracts);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ContractResponse>> GetById(int id)
    {
        ContractResponse? contract = await service.GetByIdAsync(id);
        if (contract == null)
        {
            return NotFound(new
            {
                statusCode = 404,
                errorCode = "NOT_FOUND",
                message = $"Không tìm thấy hợp đồng có Id = {id}.",
                errors = Array.Empty<string>()
            });
        }

        return Ok(contract);
    }

    [HttpPost]
    public async Task<ActionResult<ContractResponse>> Create(CreateContractRequest input)
    {
        ContractResponse created = await service.CreateAsync(input);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ContractResponse>> Update(int id, UpdateContractRequest input)
    {
        ContractResponse updated = await service.UpdateAsync(id, input);
        return Ok(updated);
    }

    [HttpPost("{id:int}/submit")]
    public async Task<ActionResult<SubmitContractResponse>> Submit(
        int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] SubmitContractRequest? request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        [FromHeader(Name = "X-User-Role")] string? userRole)
    {
        SubmitContractResponse result = await service.SubmitAsync(id, request, idempotencyKey, userRole);
        return Ok(result);
    }

    [HttpGet("{id:int}/submissions")]
    public async Task<ActionResult<List<ContractSubmissionResponse>>> GetSubmissions(int id)
    {
        List<ContractSubmissionResponse> submissions = await service.GetSubmissionsAsync(id);
        return Ok(submissions);
    }
}
