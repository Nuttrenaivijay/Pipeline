using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniPerformanceReview.Api.Data;
using MiniPerformanceReview.Api.DTOs;
using MiniPerformanceReview.Api.Domain.Entities;
using MiniPerformanceReview.Api.Services;

namespace MiniPerformanceReview.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin,HR")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IHierarchyService _hierarchy;
    private readonly IEmailService _email;

    public AdminController(AppDbContext db, IHierarchyService hierarchy, IEmailService email)
    {
        _db = db;
        _hierarchy = hierarchy;
        _email = email;
    }

    // ================= User Management =================

    [HttpPost("create-user")]
    public async Task<ActionResult<ApiResponse<object>>> CreateUser([FromBody] CreateUserRequest req)
    {
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleName == req.Role);
        if (role == null) return BadRequest(ApiResponse<object>.Fail("Invalid role"));

        if (await _db.Users.AnyAsync(u => u.Email == req.Email))
            return BadRequest(ApiResponse<object>.Fail("Email already exists"));

        var tempPassword = Guid.NewGuid().ToString("N").Substring(0, 10) + "!";
        var user = new User
        {
            FullName = req.FullName,
            Email = req.Email,
            RoleId = role.RoleId,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(tempPassword),
            IsActive = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        await _email.SendAsync(user.Email, "Your account",
            $"Hello {user.FullName},<br/>Role: {role.RoleName}<br/>Temporary Password: <b>{tempPassword}</b>");

        return Ok(ApiResponse<object>.Ok(new { user.UserId, user.FullName, user.Email, Role = role.RoleName }, "User created"));
    }

    [HttpPatch("users/{userId}/status")]
    public async Task<ActionResult<ApiResponse<string>>> UpdateUserStatus([FromRoute] int userId, [FromBody] UpdateUserStatusRequest req)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user == null) return NotFound(ApiResponse<string>.Fail("User not found"));
        user.IsActive = req.IsActive;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<string>.Ok("Status updated"));
    }

    [HttpGet("users")]
    public async Task<ActionResult<ApiResponse<IEnumerable<object>>>> GetUsers()
    {
        var users = await _db.Users
            .Include(u => u.Role)
            .Select(u => new
            {
                u.UserId,
                u.FullName,
                u.Email,
                Role = u.Role.RoleName,
                u.IsActive,
                u.CreatedAt
            })
            .ToListAsync();

        return Ok(ApiResponse<IEnumerable<object>>.Ok(users));
    }

    // ================= Hierarchy =================

    [HttpPost("assign-managers-to-hr")]
    public async Task<ActionResult<ApiResponse<string>>> AssignManagersToHr([FromBody] AssignManagersToHrRequest req)
    {
        await _hierarchy.AssignManagersToHrAsync(req.HrId, req.ManagerIds);
        return Ok(ApiResponse<string>.Ok("Managers assigned to HR"));
    }

    [HttpPost("assign-employees-to-manager")]
    public async Task<ActionResult<ApiResponse<string>>> AssignEmployeesToManager([FromBody] AssignEmployeesToManagerRequest req)
    {
        await _hierarchy.AssignEmployeesToManagerAsync(req.ManagerId, req.EmployeeIds);
        return Ok(ApiResponse<string>.Ok("Employees assigned to Manager"));
    }

    [HttpGet("hierarchy")]
    public async Task<ActionResult<ApiResponse<HierarchyNodeDto>>> GetHierarchy()
    {
        var tree = await _hierarchy.GetHierarchyAsync();
        return Ok(ApiResponse<HierarchyNodeDto>.Ok(tree));
    }

    // ================= Dashboard =================
    // ✅ Only user counts (no forms, no grades)

    [HttpGet("dashboard")]
    public async Task<ActionResult<ApiResponse<object>>> GetDashboard()
    {
        var hrs = await _db.Users.Include(u => u.Role)
            .Where(u => u.Role.RoleName == "HR")
            .ToListAsync();

        var managers = await _db.Users.Include(u => u.Role)
            .Where(u => u.Role.RoleName == "Manager")
            .ToListAsync();

        var employees = await _db.Users.Include(u => u.Role)
            .Where(u => u.Role.RoleName == "Employee")
            .ToListAsync();

        var result = new
        {
            HRs = hrs.Select(u => new { u.UserId, u.FullName, u.Email }),
            Managers = managers.Select(u => new { u.UserId, u.FullName, u.Email }),
            Employees = employees.Select(u => new { u.UserId, u.FullName, u.Email })
        };

        return Ok(ApiResponse<object>.Ok(result, "Admin dashboard data fetched"));
    }
[HttpPatch("users/{userId}")]
public async Task<ActionResult<ApiResponse<object>>> UpdateUser([FromRoute] int userId, [FromBody] UpdateUserRequest req)
{
    var user = await _db.Users.FindAsync(userId);
    if (user == null) return NotFound(ApiResponse<object>.Fail("User not found"));

    if (!string.IsNullOrWhiteSpace(req.FullName))
        user.FullName = req.FullName;

    if (!string.IsNullOrWhiteSpace(req.Email))
    {
        var emailExists = await _db.Users.AnyAsync(u => u.Email == req.Email && u.UserId != userId);
        if (emailExists) return BadRequest(ApiResponse<object>.Fail("Email already in use"));
        user.Email = req.Email;
    }

    if (!string.IsNullOrWhiteSpace(req.Role))
    {
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleName == req.Role);
        if (role == null) return BadRequest(ApiResponse<object>.Fail("Invalid role"));
        user.RoleId = role.RoleId;
    }

    await _db.SaveChangesAsync();

    return Ok(ApiResponse<object>.Ok(new { user.UserId, user.FullName, user.Email }, "User updated"));
}
[HttpDelete("users/{userId}")]
public async Task<ActionResult<ApiResponse<string>>> DeleteUser([FromRoute] int userId)
{
    var user = await _db.Users.FindAsync(userId);
    if (user == null) return NotFound(ApiResponse<string>.Fail("User not found"));

    // Remove related manager-employee assignments
    var assignments = await _db.ManagerEmployeeAssignments
        .Where(a => a.EmployeeId == userId || a.ManagerId == userId)
        .ToListAsync();
    _db.ManagerEmployeeAssignments.RemoveRange(assignments);

    // Remove related performance forms
    var forms = await _db.PerformanceForms
        .Where(f => f.EmployeeId == userId)
        .ToListAsync();
    _db.PerformanceForms.RemoveRange(forms);

    _db.Users.Remove(user);
    await _db.SaveChangesAsync();

    return Ok(ApiResponse<string>.Ok("User deleted"));
}

}
