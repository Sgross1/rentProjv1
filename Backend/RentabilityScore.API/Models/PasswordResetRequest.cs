namespace RentabilityScore.API.Models;

public class PasswordResetRequest
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string ResetToken { get; set; } = string.Empty;
    public DateTime ExpirationDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsUsed { get; set; } = false;

    // Navigation property
    public User User { get; set; } = null!;
}
