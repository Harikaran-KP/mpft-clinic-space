using System.ComponentModel.DataAnnotations;
using MpftClinicSpace.Api.Entities;

namespace MpftClinicSpace.Api.Dtos;

public class DecideRequest
{
    // "Accepted" or "Rejected".
    [Required]
    public RequestStatus? Decision { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
}
