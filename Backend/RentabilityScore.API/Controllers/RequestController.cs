using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentabilityScore.API.Data;
using RentabilityScore.API.DTOs;
using RentabilityScore.API.Models;
using RentabilityScore.API.Services;
using System.Security.Claims;

namespace RentabilityScore.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RequestController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly DocumentService _documentService;
    private readonly ILogger<RequestController> _logger;

    public RequestController(ApplicationDbContext context, DocumentService documentService, ILogger<RequestController> logger)
    {
        _context = context;
        _documentService = documentService;
        _logger = logger;
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>
    /// יצירת פניה חדשה עם העלאת תלושים
    /// </summary>
    [HttpPost("create")]
    public async Task<ActionResult<RequestResponseDto>> CreateRequest([FromForm] CreateRequestDto dto)
    {
        try
        {
            var userId = GetUserId();

            if (dto.PayslipFiles.Count != 3 && dto.PayslipFiles.Count != 6)
                return BadRequest(new ErrorResponse { Message = "יש להעלות 3 או 6 תלושים", StatusCode = 400 });

            _logger.LogInformation($"משתמש {userId} מעלה {dto.PayslipFiles.Count} תלושים");

            // ניתוח תלושים
            var streams = dto.PayslipFiles.Select(f => f.OpenReadStream()).ToList();
            var payslipData = await _documentService.AnalyzeMultiplePayslipsAsync(streams);

            // חישוב ציון ביניים
            bool isMarried = payslipData.FamilyStatus?.Contains("נשוא") ?? false;
            double pensionPercentage = payslipData.PensionGross.HasValue && payslipData.NetSalary.HasValue && payslipData.NetSalary > 0
                ? (double)(payslipData.PensionGross.Value / payslipData.NetSalary.Value) * 100
                : 0;

            double tempScore = RentabilityScoreCalculator.CalculateTempScore(
                (double)(payslipData.NetSalary ?? 0),
                payslipData.Children ?? 0,
                isMarried,
                (double)(payslipData.Seniority ?? 0),
                pensionPercentage
            );

            // חישוב ציון סופי
            int finalScore = RentabilityScoreCalculator.CalculateFinalScore(tempScore, (double)dto.DesiredRent);

            // שמירה בDB
            var request = new Request
            {
                UserId = userId,
                DesiredRent = dto.DesiredRent,
                TempScore = tempScore,
                FinalScore = finalScore,
                NetSalary = payslipData.NetSalary,
                FamilyStatus = payslipData.FamilyStatus,
                Children = payslipData.Children,
                PensionGross = payslipData.PensionGross,
                Seniority = payslipData.Seniority,
                IdNumber = payslipData.IdNumber,
                Month = payslipData.Month,
                RequestDate = DateTime.UtcNow
            };

            _context.Requests.Add(request);
            await _context.SaveChangesAsync();

            // הוספת ערים
            foreach (var city in dto.Cities)
            {
                _context.RequestCities.Add(new RequestCity
                {
                    RequestId = request.RequestId,
                    CityName = city
                });
            }
            await _context.SaveChangesAsync();

            _logger.LogInformation($"פניה {request.RequestId} נוצרה בהצלחה. ציון: {finalScore}");

            return Ok(new RequestResponseDto
            {
                RequestId = request.RequestId,
                DesiredRent = request.DesiredRent,
                TempScore = request.TempScore,
                FinalScore = request.FinalScore,
                RequestDate = request.RequestDate,
                Cities = dto.Cities,
                PayslipData = payslipData
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה ביצירת פניה");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה ביצירת פניה", StatusCode = 500, Details = ex.Message });
        }
    }

    /// <summary>
    /// עדכון תלושים קיימים
    /// </summary>
    [HttpPut("update-payslips")]
    public async Task<ActionResult<RequestResponseDto>> UpdatePayslips([FromForm] UpdatePayslipsDto dto)
    {
        try
        {
            var userId = GetUserId();
            var request = await _context.Requests.FirstOrDefaultAsync(r => r.RequestId == dto.RequestId && r.UserId == userId);

            if (request == null)
                return NotFound(new ErrorResponse { Message = "פניה לא נמצאה", StatusCode = 404 });

            if (dto.PayslipFiles.Count != 3 && dto.PayslipFiles.Count != 6)
                return BadRequest(new ErrorResponse { Message = "יש להעלות 3 או 6 תלושים", StatusCode = 400 });

            // ניתוח תלושים חדשים
            var streams = dto.PayslipFiles.Select(f => f.OpenReadStream()).ToList();
            var payslipData = await _documentService.AnalyzeMultiplePayslipsAsync(streams);

            // עדכון נתונים
            request.NetSalary = payslipData.NetSalary;
            request.FamilyStatus = payslipData.FamilyStatus;
            request.Children = payslipData.Children;
            request.PensionGross = payslipData.PensionGross;
            request.Seniority = payslipData.Seniority;
            request.IdNumber = payslipData.IdNumber;
            request.Month = payslipData.Month;

            // חישוב מחדש
            bool isMarried = payslipData.FamilyStatus?.Contains("נשוא") ?? false;
            double pensionPercentage = payslipData.PensionGross.HasValue && payslipData.NetSalary.HasValue && payslipData.NetSalary > 0
                ? (double)(payslipData.PensionGross.Value / payslipData.NetSalary.Value) * 100
                : 0;

            request.TempScore = RentabilityScoreCalculator.CalculateTempScore(
                (double)(payslipData.NetSalary ?? 0),
                payslipData.Children ?? 0,
                isMarried,
                (double)(payslipData.Seniority ?? 0),
                pensionPercentage
            );

            request.FinalScore = RentabilityScoreCalculator.CalculateFinalScore(request.TempScore, (double)request.DesiredRent);

            await _context.SaveChangesAsync();

            _logger.LogInformation($"תלושים עודכנו לפניה {request.RequestId}");

            var cities = await _context.RequestCities
                .Where(rc => rc.RequestId == request.RequestId)
                .Select(rc => rc.CityName)
                .ToListAsync();

            return Ok(new RequestResponseDto
            {
                RequestId = request.RequestId,
                DesiredRent = request.DesiredRent,
                TempScore = request.TempScore,
                FinalScore = request.FinalScore,
                RequestDate = request.RequestDate,
                Cities = cities,
                PayslipData = payslipData
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה בעדכון תלושים");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה בעדכון תלושים", StatusCode = 500, Details = ex.Message });
        }
    }

    /// <summary>
    /// קבלת כל הפניות של המשתמש המחובר
    /// </summary>
    [HttpGet("my-requests")]
    public async Task<ActionResult<List<RequestResponseDto>>> GetMyRequests()
    {
        try
        {
            var userId = GetUserId();
            var requests = await _context.Requests
                .Where(r => r.UserId == userId)
                .Include(r => r.RequestCities)
                .OrderByDescending(r => r.RequestDate)
                .ToListAsync();

            var result = requests.Select(r => new RequestResponseDto
            {
                RequestId = r.RequestId,
                DesiredRent = r.DesiredRent,
                TempScore = r.TempScore,
                FinalScore = r.FinalScore,
                RequestDate = r.RequestDate,
                Cities = r.RequestCities.Select(rc => rc.CityName).ToList(),
                PayslipData = new PayslipData
                {
                    NetSalary = r.NetSalary,
                    FamilyStatus = r.FamilyStatus,
                    Children = r.Children,
                    PensionGross = r.PensionGross,
                    Seniority = r.Seniority,
                    IdNumber = r.IdNumber,
                    Month = r.Month
                }
            }).ToList();

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה בשליפת פניות");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה בשליפת פניות", StatusCode = 500, Details = ex.Message });
        }
    }

    /// <summary>
    /// מחיקת פניה
    /// </summary>
    [HttpDelete("{requestId}")]
    public async Task<ActionResult> DeleteRequest(int requestId)
    {
        try
        {
            var userId = GetUserId();
            var request = await _context.Requests.FirstOrDefaultAsync(r => r.RequestId == requestId && r.UserId == userId);

            if (request == null)
                return NotFound(new ErrorResponse { Message = "פניה לא נמצאה", StatusCode = 404 });

            _context.Requests.Remove(request);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"פניה {requestId} נמחקה");

            return Ok(new { Message = "הפניה נמחקה בהצלחה" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה במחיקת פניה");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה במחיקת פניה", StatusCode = 500, Details = ex.Message });
        }
    }

    /// <summary>
    /// עדכון שכ"ד או יישובים
    /// </summary>
    [HttpPut("update")]
    public async Task<ActionResult<RequestResponseDto>> UpdateRequest(UpdateRequestDto dto)
    {
        try
        {
            var userId = GetUserId();
            var request = await _context.Requests
                .Include(r => r.RequestCities)
                .FirstOrDefaultAsync(r => r.RequestId == dto.RequestId && r.UserId == userId);

            if (request == null)
                return NotFound(new ErrorResponse { Message = "פניה לא נמצאה", StatusCode = 404 });

            // עדכון שכ"ד
            if (dto.DesiredRent.HasValue)
            {
                request.DesiredRent = dto.DesiredRent.Value;
                request.FinalScore = RentabilityScoreCalculator.CalculateFinalScore(request.TempScore, (double)dto.DesiredRent.Value);
            }

            // עדכון יישובים
            if (dto.Cities != null && dto.Cities.Any())
            {
                _context.RequestCities.RemoveRange(request.RequestCities);
                foreach (var city in dto.Cities)
                {
                    _context.RequestCities.Add(new RequestCity
                    {
                        RequestId = request.RequestId,
                        CityName = city
                    });
                }
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation($"פניה {request.RequestId} עודכנה");

            var cities = await _context.RequestCities
                .Where(rc => rc.RequestId == request.RequestId)
                .Select(rc => rc.CityName)
                .ToListAsync();

            return Ok(new RequestResponseDto
            {
                RequestId = request.RequestId,
                DesiredRent = request.DesiredRent,
                TempScore = request.TempScore,
                FinalScore = request.FinalScore,
                RequestDate = request.RequestDate,
                Cities = cities
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה בעדכון פניה");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה בעדכון פניה", StatusCode = 500, Details = ex.Message });
        }
    }

    /// <summary>
    /// חיפוש פניות (למשכירים)
    /// </summary>
    [HttpPost("search")]
    public async Task<ActionResult<List<RequestListItemDto>>> SearchRequests(SearchRequestsDto dto)
    {
        try
        {
            var query = _context.Requests
                .Include(r => r.RequestCities)
                .Include(r => r.User)
                .AsQueryable();

            // סינון לפי שכ"ד
            if (dto.DesiredRent.HasValue)
            {
                query = query.Where(r => Math.Abs(r.DesiredRent - dto.DesiredRent.Value) <= 500);
            }

            // סינון לפי יישובים
            if (dto.Cities != null && dto.Cities.Any())
            {
                query = query.Where(r => r.RequestCities.Any(rc => dto.Cities.Contains(rc.CityName)));
            }

            var requests = await query
                .OrderByDescending(r => r.FinalScore)
                .ToListAsync();

            var result = requests.Select(r => new RequestListItemDto
            {
                RequestId = r.RequestId,
                RequestDate = r.RequestDate,
                DesiredRent = r.DesiredRent,
                Cities = r.RequestCities.Select(rc => rc.CityName).ToList(),
                FinalScore = r.FinalScore,
                TenantPhone = r.User.Phone
            }).ToList();

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה בחיפוש פניות");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה בחיפוש", StatusCode = 500, Details = ex.Message });
        }
    }

    /// <summary>
    /// שמירת פניה (למשכירים)
    /// </summary>
    [HttpPost("save/{requestId}")]
    public async Task<ActionResult> SaveRequest(int requestId)
    {
        try
        {
            var userId = GetUserId();

            var request = await _context.Requests.FirstOrDefaultAsync(r => r.RequestId == requestId);
            if (request == null)
                return NotFound(new ErrorResponse { Message = "פניה לא נמצאה", StatusCode = 404 });

            // בדיקה אם כבר שמור
            var existing = await _context.SavedRequests
                .FirstOrDefaultAsync(sr => sr.RequestId == requestId && sr.UserId == userId);

            if (existing != null)
                return BadRequest(new ErrorResponse { Message = "הפניה כבר שמורה", StatusCode = 400 });

            _context.SavedRequests.Add(new SavedRequest
            {
                RequestId = requestId,
                UserId = userId,
                SavedDate = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            _logger.LogInformation($"משתמש {userId} שמר פניה {requestId}");

            return Ok(new { Message = "הפניה נשמרה בהצלחה" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה בשמירת פניה");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה בשמירת פניה", StatusCode = 500, Details = ex.Message });
        }
    }

    /// <summary>
    /// קבלת פניות שמורות (למשכירים)
    /// </summary>
    [HttpGet("saved")]
    public async Task<ActionResult<List<RequestListItemDto>>> GetSavedRequests()
    {
        try
        {
            var userId = GetUserId();

            var savedRequests = await _context.SavedRequests
                .Where(sr => sr.UserId == userId)
                .Include(sr => sr.Request)
                    .ThenInclude(r => r.RequestCities)
                .Include(sr => sr.Request)
                    .ThenInclude(r => r.User)
                .OrderByDescending(sr => sr.SavedDate)
                .ToListAsync();

            var result = savedRequests.Select(sr => new RequestListItemDto
            {
                RequestId = sr.Request.RequestId,
                RequestDate = sr.Request.RequestDate,
                DesiredRent = sr.Request.DesiredRent,
                Cities = sr.Request.RequestCities.Select(rc => rc.CityName).ToList(),
                FinalScore = sr.Request.FinalScore,
                TenantPhone = sr.Request.User.Phone
            }).ToList();

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה בשליפת פניות שמורות");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה בשליפת פניות שמורות", StatusCode = 500, Details = ex.Message });
        }
    }
}
