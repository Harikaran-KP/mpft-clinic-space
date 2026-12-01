namespace MpftClinicSpace.Api.Entities;

public class Building
{
    public int Id { get; set; }
    public int SiteId { get; set; }
    public string Name { get; set; } = string.Empty;

    public Site Site { get; set; } = null!;
}
