using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Api.Data;
using MpftClinicSpace.Api.Dtos;

namespace MpftClinicSpace.Api.Controllers;

[ApiController]
[Route("api/locations")]
[Authorize]
public class LocationsController(AppDbContext db) : ControllerBase
{
    // All regions with their sites and buildings, for the Region > Site > Building dropdowns.
    [HttpGet]
    public async Task<List<RegionResponse>> Get()
    {
        return await db.Regions
            .OrderBy(r => r.Name)
            .Select(r => new RegionResponse
            {
                Id = r.Id,
                Name = r.Name,
                Sites = r.Sites.OrderBy(s => s.Name).Select(s => new SiteResponse
                {
                    Id = s.Id,
                    Name = s.Name,
                    Buildings = s.Buildings.OrderBy(b => b.Name).Select(b => new BuildingResponse
                    {
                        Id = b.Id,
                        Name = b.Name
                    }).ToList()
                }).ToList()
            })
            .ToListAsync();
    }
}
