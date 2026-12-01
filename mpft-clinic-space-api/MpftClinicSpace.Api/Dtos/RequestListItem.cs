using MpftClinicSpace.Api.Entities;
using MpftClinicSpace.Api.Services;

namespace MpftClinicSpace.Api.Dtos;

public class RequestListItem
{
    public int Id { get; set; }
    public string Reference => RequestService.Reference(Id);
    public string RequesterName { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Site { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public RequestStatus Status { get; set; }
    public DateTime CreatedUtc { get; set; }
}
