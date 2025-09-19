using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniPerformanceReview.Api.Configuration;
using MiniPerformanceReview.Api.Data;
using MiniPerformanceReview.Api.Domain.Entities;
using MiniPerformanceReview.Api.DTOs;

namespace MiniPerformanceReview.Api.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest req);
    Task<AuthResponse> LoginAsync(LoginRequest req);
}

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly JwtOptions _jwt;
    private readonly IEmailService _email;

    public AuthService(AppDbContext db, IEmailService email, Microsoft.Extensions.Options.IOptions<JwtOptions> jwt)
    {
        _db = db;
        _email = email;
        _jwt = jwt.Value;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest req)
    {
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleName == req.Role);
        if (role == null) throw new InvalidOperationException("Invalid role");

        if (await _db.Users.AnyAsync(u => u.Email == req.Email))
            throw new InvalidOperationException("Email already registered");

        var user = new User
        {
            FullName = req.FullName,
            Email = req.Email,
            RoleId = role.RoleId,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password)
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        await _email.SendAsync(user.Email, "Welcome to Mini PR Dashboard",
            $"Hello {user.FullName}, your account has been created with role {role.RoleName}.");

        return GenerateToken(user, role.RoleName);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest req)
    {
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == req.Email);
        if (user == null || !user.IsActive) throw new InvalidOperationException("Invalid credentials");

        if (!BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            throw new InvalidOperationException("Invalid credentials");

        return GenerateToken(user, user.Role.RoleName);
    }

    private AuthResponse GenerateToken(User user, string roleName)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddMinutes(_jwt.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, roleName)
        };

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: creds
        );

        var jwt = new JwtSecurityTokenHandler().WriteToken(token);
        return new AuthResponse(jwt, expires, user.UserId, user.FullName, user.Email, roleName);
    }
}
