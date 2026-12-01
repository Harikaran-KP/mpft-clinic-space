using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MpftClinicSpace.Api.Dtos;
using MpftClinicSpace.Api.Entities;
using MpftClinicSpace.Api.Services;

namespace MpftClinicSpace.Api.Controllers;

[ApiController]
[Route("api/requests")]
[Authorize]
public class RequestsController(RequestService requests) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string UserEmail => User.FindFirstValue(ClaimTypes.Email)!;
    private bool IsAdmin => User.IsInRole("Admin");

    [HttpGet]
    public async Task<List<RequestListItem>> List()
    {
        return await requests.ListAsync(UserId, IsAdmin);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RequestDetails>> Get(int id)
    {
        var (details, forbidden) = await requests.GetAsync(id, UserId, UserEmail, IsAdmin);

        // Not Forbid(): the service has already audited this denial, with the request number,
        // and Forbid() would audit it a second time.
        if (forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (details is null) return NotFound();
        return details;
    }

    [HttpPost("{id:int}/decision")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Decide(int id, DecideRequest dto)
    {
        if (dto.Decision is not (RequestStatus.Accepted or RequestStatus.Rejected))
        {
            ModelState.AddModelError(nameof(dto.Decision), "Choose Accepted or Rejected.");
            return ValidationProblem(ModelState);
        }

        var result = await requests.DecideAsync(id, UserId, UserEmail, dto.Decision!.Value, dto.Reason);

        return result switch
        {
            DecisionResult.Done => NoContent(),
            DecisionResult.NotFound => NotFound(),
            _ => Conflict(new { message = "This request has already been decided." })
        };
    }

    [HttpPost]
    [Authorize(Roles = "Requester")]
    public async Task<ActionResult<RequestCreatedResponse>> Create(CreateSpaceRequest dto)
    {
        var (id, errors) = await requests.CreateAsync(UserId, UserEmail, dto);

        if (id is null)
        {
            foreach (var error in errors)
                ModelState.AddModelError(error.Key, error.Value);
            return ValidationProblem(ModelState);
        }

        return Created($"/api/requests/{id}", new RequestCreatedResponse
        {
            Id = id.Value,
            Reference = RequestService.Reference(id.Value)
        });
    }
}
