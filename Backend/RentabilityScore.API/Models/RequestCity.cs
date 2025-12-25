namespace RentabilityScore.API.Models;

public class RequestCity
{
    public int RequestCityId { get; set; }
    public int RequestId { get; set; }
    public string CityName { get; set; } = string.Empty;

    // Navigation property
    public Request Request { get; set; } = null!;
}
