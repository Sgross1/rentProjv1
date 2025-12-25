using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentabilityScore.API.Data;
using RentabilityScore.API.DTOs;
using RentabilityScore.API.Models;
using RentabilityScore.API.Services;

namespace RentabilityScore.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly AuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(ApplicationDbContext context, AuthService authService, ILogger<AuthController> logger)
    {
        _context = context;
        _authService = authService;
        _logger = logger;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
    {
        try
        {
            // Validation
            if (dto.Password != dto.ConfirmPassword)
                return BadRequest(new ErrorResponse { Message = "הסיסמאות אינן תואמות", StatusCode = 400 });

            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest(new ErrorResponse { Message = "המייל כבר קיים במערכת", StatusCode = 400 });

            // Create password hash
            _authService.CreatePasswordHash(dto.Password, out byte[] passwordHash, out byte[] passwordSalt);

            // Create user
            var user = new User
            {
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                Email = dto.Email,
                Phone = dto.Phone,
                Role = dto.Role,
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                JoinDate = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"משתמש חדש נרשם: {user.Email}");

            // Generate token
            var token = _authService.CreateToken(user);

            return Ok(new AuthResponseDto
            {
                UserId = user.UserId,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Role = user.Role,
                Token = token
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה ברישום משתמש");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה ברישום", StatusCode = 500, Details = ex.Message });
        }
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
    {
        try
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            
            if (user == null)
                return Unauthorized(new ErrorResponse { Message = "מייל או סיסמה שגויים", StatusCode = 401 });

            if (!_authService.VerifyPasswordHash(dto.Password, user.PasswordHash, user.PasswordSalt))
                return Unauthorized(new ErrorResponse { Message = "מייל או סיסמה שגויים", StatusCode = 401 });

            _logger.LogInformation($"משתמש התחבר: {user.Email}");

            var token = _authService.CreateToken(user);

            return Ok(new AuthResponseDto
            {
                UserId = user.UserId,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Role = user.Role,
                Token = token
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "שגיאה בהתחברות");
            return StatusCode(500, new ErrorResponse { Message = "שגיאה בהתחברות", StatusCode = 500, Details = ex.Message });
        }
    }
}
