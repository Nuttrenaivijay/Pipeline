using Microsoft.EntityFrameworkCore;
using MiniPerformanceReview.Api.Data;
using MiniPerformanceReview.Api.Domain.Entities;

namespace MiniPerformanceReview.Api.Services;

public interface IEvaluationService
{
    Task SubmitSelfAsync(
        int employeeId,
        int formId,
        IEnumerable<(int QuestionId, string Response)> answers
    );

    Task SubmitManagerAsync(
        int managerId,
        int formId,
        IEnumerable<(int QuestionId, string Response, string? Description)> answers
    );
}

public class EvaluationService : IEvaluationService
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notify;

    public EvaluationService(AppDbContext db, INotificationService notify)
    {
        _db = db;
        _notify = notify;
    }

    public async Task SubmitSelfAsync(
        int employeeId,
        int formId,
        IEnumerable<(int QuestionId, string Response)> answers
    )
    {
        var form = await _db.PerformanceForms
            .Include(f => f.Template)
            .FirstOrDefaultAsync(f => f.FormId == formId);

        if (form == null || form.EmployeeId != employeeId)
            throw new InvalidOperationException("Form not found or not assigned to this employee");

        foreach (var a in answers)
        {
            _db.SelfEvaluations.Add(new SelfEvaluation
            {
                FormId = formId,
                QuestionId = a.QuestionId,
                Response = a.Response,
                SubmittedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();

        var managerIds = await _db.ManagerEmployeeAssignments
            .Where(m => m.EmployeeId == employeeId)
            .Select(m => m.ManagerId)
            .ToListAsync();

        foreach (var mid in managerIds)
            await _notify.ToUser(mid, $"✅ Self-evaluation submitted by Employee #{employeeId} for Form #{formId}");
    }

    public async Task SubmitManagerAsync(
        int managerId,
        int formId,
        IEnumerable<(int QuestionId, string Response, string? Description)> answers
    )
    {
        var form = await _db.PerformanceForms
            .FirstOrDefaultAsync(f => f.FormId == formId);

        if (form == null)
            throw new InvalidOperationException("Form not found");

        var isAssignedManager = await _db.ManagerEmployeeAssignments
            .AnyAsync(x => x.ManagerId == managerId && x.EmployeeId == form.EmployeeId);

        if (!isAssignedManager)
            throw new InvalidOperationException("Not authorized for this employee");

        foreach (var a in answers)
        {
            _db.ManagerEvaluations.Add(new ManagerEvaluation
            {
                FormId = formId,
                QuestionId = a.QuestionId,
                ManagerId = managerId,
                Response = a.Response,
                Description = a.Description,
                SubmittedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();

        // ✅ FIXED: Proper null-safe check for AssignedByHrId
        if (form.AssignedByHrId.HasValue)
        {
            await _notify.ToUser(
                form.AssignedByHrId.Value,
                $"📊 Manager #{managerId} submitted evaluation for Employee #{form.EmployeeId} (Form #{formId})"
            );
        }
    }
}
