namespace RentabilityScore.API.DTOs;

// Auth DTOs
public class RegisterDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
    public string Role { get; set; } = "Tenant"; // Tenant, Landlord, Both
}

public class LoginDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public int UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
}

// Payslip Data DTO
public class PayslipData
{
    public decimal? NetSalary { get; set; }
    public string? FamilyStatus { get; set; }
    public int? Children { get; set; }
    public decimal? PensionGross { get; set; }
    public decimal? Seniority { get; set; }
    public string? IdNumber { get; set; }
    public string? Month { get; set; }
    public double Confidence { get; set; }
    public Dictionary<string, string> AdditionalFields { get; set; } = new();
}

// Request DTOs
public class CreateRequestDto
{
    public decimal DesiredRent { get; set; }
    public List<string> Cities { get; set; } = new();
    public List<IFormFile> PayslipFiles { get; set; } = new(); // 3 או 6 תלושים
}

public class UpdateRequestDto
{
    public int RequestId { get; set; }
    public decimal? DesiredRent { get; set; }
    public List<string>? Cities { get; set; }
}

public class UpdatePayslipsDto
{
    public int RequestId { get; set; }
    public List<IFormFile> PayslipFiles { get; set; } = new();
}

public class RequestResponseDto
{
    public int RequestId { get; set; }
    public decimal DesiredRent { get; set; }
    public double TempScore { get; set; }
    public int FinalScore { get; set; }
    public DateTime RequestDate { get; set; }
    public List<string> Cities { get; set; } = new();
    public PayslipData? PayslipData { get; set; }
}

// Search DTOs
public class SearchRequestsDto
{
    public decimal? DesiredRent { get; set; }
    public List<string> Cities { get; set; } = new();
}

public class RequestListItemDto
{
    public int RequestId { get; set; }
    public DateTime RequestDate { get; set; }
    public decimal DesiredRent { get; set; }
    public List<string> Cities { get; set; } = new();
    public int FinalScore { get; set; }
    public string? TenantPhone { get; set; } // רק למשכירים
}

// Error Response
public class ErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public string? Details { get; set; }
}
