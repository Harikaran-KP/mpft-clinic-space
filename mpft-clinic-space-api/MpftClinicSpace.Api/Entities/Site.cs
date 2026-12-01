namespace MpftClinicSpace.Api.Entities;

public class Site
{
    public int Id { get; set; }
    public int RegionId { get; set; }
    public string Name { get; set; } = string.Empty;

    public Region Region { get; set; } = null!;
    public List<Building> Buildings { get; set; } = [];
}
