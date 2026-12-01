namespace MpftClinicSpace.Api.Entities;

public class Region
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public List<Site> Sites { get; set; } = [];
}
