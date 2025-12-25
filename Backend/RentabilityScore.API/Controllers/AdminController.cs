using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentabilityScore.API.Data;
using RentabilityScore.API.DTOs;

namespace RentabilityScore.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AdminController> _logger;

    public AdminController(ApplicationDbContext context, ILogger<AdminController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// קבלת כל המשתמשים
    /// </summary>
    [HttpGet("users")]
    public async Task<ActionResult> GetAllUsers([FromQuery] string? search = null)
    {
        try
        {
            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(u =>
                    u.FirstName.Contains(search) ||
                    u.LastName.Contains(search) ||
                    u.Email.Contains(search) ||
                    u.Phone.Contains(search));
            }

            var users = await query
                .Select(u => new
                {
                    u.UserId,
                    u.FirstName,
                    u.LastName,
                    u.Email,
                    u.Phone,
                    u.Role,
                    u.JoinDate
                })
                .OrderByDescending(u => u.JoinDate)
                .ToListAsync();

            return Ok(users);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה בשליפת משתמשים");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה בשליפת משתמשים", StatusCode = 500 });
        }
    }

    /// <summary>
    /// מחיקת משתמש
    /// </summary>
    [HttpDelete("users/{userId}")]
    public async Task<ActionResult> DeleteUser(int userId)
    {
        try
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return NotFound(new ErrorResponse { Message = "משתמש לא נמצא", StatusCode = 404 });

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"מנהל מחק משתמש {userId}");

            return Ok(new { Message = "המשתמש נמחק בהצלחה" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה במחיקת משתמש");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה במחיקת משתמש", StatusCode = 500 });
        }
    }

    /// <summary>
    /// שינוי הרשאות משתמש
    /// </summary>
    [HttpPut("users/{userId}/role")]
    public async Task<ActionResult> UpdateUserRole(int userId, [FromBody] string newRole)
    {
        try
        {
            if (!new[] { "Tenant", "Landlord", "Admin", "Both" }.Contains(newRole))
                return BadRequest(new ErrorResponse { Message = "תפקיד לא חוקי", StatusCode = 400 });

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return NotFound(new ErrorResponse { Message = "משתמש לא נמצא", StatusCode = 404 });

            user.Role = newRole;
            await _context.SaveChangesAsync();

            _logger.LogInformation($"תפקיד משתמש {userId} שונה ל-{newRole}");

            return Ok(new { Message = "התפקיד עודכן בהצלחה" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה בעדכון תפקיד");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה בעדכון תפקיד", StatusCode = 500 });
        }
    }

    /// <summary>
    /// קבלת כל הפניות
    /// </summary>
    [HttpGet("requests")]
    public async Task<ActionResult> GetAllRequests([FromQuery] string? search = null)
    {
        try
        {
            var query = _context.Requests
                .Include(r => r.User)
                .Include(r => r.RequestCities)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(r =>
                    r.User.Email.Contains(search) ||
                    r.IdNumber!.Contains(search) ||
                    r.RequestCities.Any(rc => rc.CityName.Contains(search)));
            }

            var requests = await query
                .Select(r => new
                {
                    r.RequestId,
                    r.RequestDate,
                    r.DesiredRent,
                    r.FinalScore,
                    r.TempScore,
                    Cities = r.RequestCities.Select(rc => rc.CityName).ToList(),
                    User = new
                    {
                        r.User.UserId,
                        r.User.FirstName,
                        r.User.LastName,
                        r.User.Email,
                        r.User.Phone
                    }
                })
                .OrderByDescending(r => r.RequestDate)
                .ToListAsync();

            return Ok(requests);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה בשליפת פניות");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה בשליפת פניות", StatusCode = 500 });
        }
    }

    /// <summary>
    /// מחיקת פניה
    /// </summary>
    [HttpDelete("requests/{requestId}")]
    public async Task<ActionResult> DeleteRequest(int requestId)
    {
        try
        {
            var request = await _context.Requests.FindAsync(requestId);
            if (request == null)
                return NotFound(new ErrorResponse { Message = "פניה לא נמצאה", StatusCode = 404 });

            _context.Requests.Remove(request);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"מנהל מחק פניה {requestId}");

            return Ok(new { Message = "הפניה נמחקה בהצלחה" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה במחיקת פניה");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה במחיקת פניה", StatusCode = 500 });
        }
    }

    /// <summary>
    /// סטטיסטיקות
    /// </summary>
    [HttpGet("statistics")]
    public async Task<ActionResult> GetStatistics()
    {
        try
        {
            var totalUsers = await _context.Users.CountAsync();
            var totalRequests = await _context.Requests.CountAsync();
            var totalTenants = await _context.Users.CountAsync(u => u.Role == "Tenant" || u.Role == "Both");
            var totalLandlords = await _context.Users.CountAsync(u => u.Role == "Landlord" || u.Role == "Both");

            var requestsByMonth = await _context.Requests
                .GroupBy(r => new { r.RequestDate.Year, r.RequestDate.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Count = g.Count()
                })
                .OrderBy(x => x.Year)
                .ThenBy(x => x.Month)
                .ToListAsync();

            var requestsByCity = await _context.RequestCities
                .GroupBy(rc => rc.CityName)
                .Select(g => new
                {
                    City = g.Key,
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Count)
                .Take(10)
                .ToListAsync();

            var averageScore = await _context.Requests.AverageAsync(r => (double?)r.FinalScore) ?? 0;

            return Ok(new
            {
                TotalUsers = totalUsers,
                TotalRequests = totalRequests,
                TotalTenants = totalTenants,
                TotalLandlords = totalLandlords,
                AverageScore = Math.Round(averageScore, 2),
                RequestsByMonth = requestsByMonth,
                RequestsByCity = requestsByCity
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה בשליפת סטטיסטיקות");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה בשליפת סטטיסטיקות", StatusCode = 500 });
        }
    }
}
