namespace RentabilityScore.API.Models;

public class Request
{
    public int RequestId { get; set; }
    public int UserId { get; set; }
    public decimal DesiredRent { get; set; }
    public double TempScore { get; set; } // ציון ביניים
    public int FinalScore { get; set; } // ציון סופי 0-100
    public DateTime RequestDate { get; set; } = DateTime.UtcNow;

    // Payslip data extracted from OCR
    public decimal? NetSalary { get; set; }
    public string? FamilyStatus { get; set; }
    public int? Children { get; set; }
    public decimal? PensionGross { get; set; }
    public decimal? Seniority { get; set; }
    public string? IdNumber { get; set; }
    public string? Month { get; set; }

    // Navigation properties
    public User User { get; set; } = null!;
    public ICollection<RequestCity> RequestCities { get; set; } = new List<RequestCity>();
    public ICollection<SavedRequest> SavedByLandlords { get; set; } = new List<SavedRequest>();
}
