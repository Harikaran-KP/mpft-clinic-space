using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MpftClinicSpace.Api.Dtos;
using MpftClinicSpace.Api.Services;

namespace MpftClinicSpace.Api.Controllers;

[ApiController]
[Route("api/audit")]
[Authorize(Roles = "Admin")]
public class AuditController(AuditService audit) : ControllerBase
{
    [HttpGet]
    public async Task<AuditLogPage> List([FromQuery] AuditFilter filter)
    {
        return await audit.SearchAsync(filter);
    }
}
