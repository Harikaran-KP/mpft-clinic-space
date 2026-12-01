namespace MpftClinicSpace.Api.Dtos;

public class RegionResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<SiteResponse> Sites { get; set; } = [];
}

public class SiteResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<BuildingResponse> Buildings { get; set; } = [];
}

public class BuildingResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
