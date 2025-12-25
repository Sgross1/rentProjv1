namespace RentabilityScore.API.Models;

public class User
{
    public int UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Role { get; set; } = "Tenant"; // Tenant, Landlord, Admin, Both
    public byte[] PasswordHash { get; set; } = Array.Empty<byte>();
    public byte[] PasswordSalt { get; set; } = Array.Empty<byte>();
    public DateTime JoinDate { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<Request> Requests { get; set; } = new List<Request>();
    public ICollection<SavedRequest> SavedRequests { get; set; } = new List<SavedRequest>();
    public ICollection<PasswordResetRequest> PasswordResetRequests { get; set; } = new List<PasswordResetRequest>();
}
