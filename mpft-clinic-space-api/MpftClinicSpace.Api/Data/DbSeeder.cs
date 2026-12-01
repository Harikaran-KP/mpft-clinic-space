using MpftClinicSpace.Api.Entities;

namespace MpftClinicSpace.Api.Data;

// Loads the starting data from the exercise spreadsheet. Safe to run on every start:
// each part is only added if its table is empty.
public static class DbSeeder
{
    // Sample passwords supplied with the exercise. Only BCrypt hashes are stored.
    private const string AdminPassword = "AdminPass!23";
    private const string RequesterPassword = "Password123!";

    private static readonly (string Region, string Site, string[] Buildings)[] Locations =
    [
        ("Staffordshire", "Stafford Community Health Hub", ["Alder House", "Birch House"]),
        ("Staffordshire", "Cannock Wellbeing Campus", ["Cedar House", "Hawthorn House"]),
        ("Shropshire", "Shrewsbury Integrated Care Centre", ["Rowan House", "Willow House"]),
        ("Shropshire", "Oswestry Community Clinic", ["Sycamore House", "Beech House"]),
        ("West Midlands", "Birmingham South Health Centre", ["Chestnut House", "Linden House"]),
        ("West Midlands", "Dudley Community Hospital Site", ["Maple House", "Oak House"]),
        ("Worcestershire", "Worcester Riverside Clinic", ["Ash House", "Elm House"]),
        ("Worcestershire", "Redditch Health & Wellbeing Centre", ["Juniper House", "Yew House"]),
        ("Warwickshire", "Nuneaton Wellbeing Hub", ["Hazel House", "Ivy House"]),
        ("Warwickshire", "Leamington Spa Community Clinic", ["Heather House", "Bracken House"]),
        ("Derbyshire", "Derby City Health Hub", ["Fern House", "Meadow House"]),
        ("Derbyshire", "Chesterfield Community Clinic", ["Brook House", "Riverside House"]),
        ("Nottinghamshire", "Nottingham North Community Centre", ["Hilltop House", "Parkview House"]),
        ("Nottinghamshire", "Mansfield Health Hub", ["Orchard House", "Rosewood House"]),
        ("Leicestershire", "Leicester Central Clinic", ["Stonebridge House", "Kingsgate House"]),
        ("Leicestershire", "Loughborough Health Campus", ["Queensgate House", "Regent House"]),
        ("Northamptonshire", "Northampton East Clinic", ["Victoria House", "Churchill House"]),
        ("Northamptonshire", "Kettering Community Health Hub", ["Cavendish House", "Lichfield House"]),
        ("Lincolnshire", "Lincoln City Clinic", ["Tamworth House", "Trent House"]),
        ("Lincolnshire", "Boston Community Health Centre", ["Severn House", "Avon House"]),
        ("Herefordshire", "Hereford Community Clinic", ["Meridian House", "Northgate House"]),
        ("Herefordshire", "Ross-on-Wye Health Hub", ["Southgate House", "Westfield House"]),
    ];

    private static readonly (string FullName, Role Role)[] Users =
    [
        ("Pat Jones", Role.Admin),
        ("Aman Singh", Role.Admin),
        ("Sam Taylor", Role.Admin),
        ("Jordan Brown", Role.Admin),
        ("Riley Green", Role.Requester),
        ("Alex Evans", Role.Requester),
        ("Morgan Wood", Role.Requester),
        ("Sara Khan", Role.Requester),
        ("Jamie Clarke", Role.Requester),
        ("Lee Wilson", Role.Requester),
        ("Casey Hughes", Role.Requester),
        ("Taylor Patel", Role.Requester),
        ("Drew Cooper", Role.Requester),
        ("Kai Morris", Role.Requester),
    ];

    public static async Task SeedAsync(AppDbContext db)
    {
        if (!db.Regions.Any())
        {
            var regions = new Dictionary<string, Region>();

            foreach (var (regionName, siteName, buildings) in Locations)
            {
                if (!regions.TryGetValue(regionName, out var region))
                {
                    region = new Region { Name = regionName };
                    regions[regionName] = region;
                }

                region.Sites.Add(new Site
                {
                    Name = siteName,
                    Buildings = buildings.Select(b => new Building { Name = b }).ToList()
                });
            }

            db.Regions.AddRange(regions.Values);
        }

        if (!db.Users.Any())
        {
            db.Users.AddRange(Users.Select(u => new User
            {
                FullName = u.FullName,
                // "Pat Jones" becomes "pat.jones@example.nhs.uk", as in the spreadsheet.
                Email = u.FullName.ToLowerInvariant().Replace(' ', '.') + "@example.nhs.uk",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(
                    u.Role == Role.Admin ? AdminPassword : RequesterPassword, workFactor: 12),
                Role = u.Role
            }));
        }

        await db.SaveChangesAsync();
    }
}
