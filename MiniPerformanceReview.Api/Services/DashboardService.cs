using Microsoft.EntityFrameworkCore;
using MiniPerformanceReview.Api.Data;
using MiniPerformanceReview.Api.DTOs;

namespace MiniPerformanceReview.Api.Services;

public interface IDashboardService
{
    Task<EmployeeDashboardDto> GetEmployeeDashboardAsync(int employeeId);
}

public class DashboardService : IDashboardService
{
    private readonly AppDbContext _db;
    public DashboardService(AppDbContext db) { _db = db; }

    public async Task<EmployeeDashboardDto> GetEmployeeDashboardAsync(int employeeId)
    {
        var emp = await _db.Users.FirstOrDefaultAsync(u => u.UserId == employeeId);
        if (emp == null) throw new InvalidOperationException("Employee not found");

        var forms = await _db.PerformanceForms
            .Where(f => f.EmployeeId == employeeId)
            .Include(f => f.Template)
            .Include(f => f.Grade)
            .Include(f => f.ManagerEvaluations) // ✅ Include manager evaluations
            .OrderByDescending(f => f.AssignedAt)
            .ToListAsync();

        var history = forms.Select(f => new DashboardItemDto(
            f.FormId,
            f.Template.TemplateName,
            f.Grade?.ConsolidatedGrade,
            f.AssignedAt,
            f.ManagerEvaluations.FirstOrDefault()?.Description // ✅ Extract manager comment
        )).ToList();

        return new EmployeeDashboardDto(emp.UserId, emp.FullName, history);
    }
}
