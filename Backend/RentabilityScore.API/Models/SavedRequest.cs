namespace RentabilityScore.API.Models;

public class SavedRequest
{
    public int SavedRequestId { get; set; } // PK
    public int RequestId { get; set; }
    public int UserId { get; set; } // המשכיר ששמר
    public DateTime SavedDate { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Request Request { get; set; } = null!;
    public User User { get; set; } = null!;
}
