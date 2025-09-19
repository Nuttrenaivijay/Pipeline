using Microsoft.EntityFrameworkCore;
using MiniPerformanceReview.Api.Data;
using MiniPerformanceReview.Api.Domain.Entities;

namespace MiniPerformanceReview.Api.Services;

public interface IGradeService
{
    Task<PerformanceGrade> GradeAsync(int hrId, int formId, char grade);
}

public class GradeService : IGradeService
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notify;
    public GradeService(AppDbContext db, INotificationService notify) { _db = db; _notify = notify; }

    public async Task<PerformanceGrade> GradeAsync(int hrId, int formId, char grade)
    {
        if (!"ABC".Contains(grade)) throw new InvalidOperationException("Invalid grade");
        var form = await _db.PerformanceForms.FirstOrDefaultAsync(f => f.FormId == formId);
        if (form == null) throw new InvalidOperationException("Form not found");

        var existing = await _db.PerformanceGrades.FirstOrDefaultAsync(g => g.FormId == formId);
        if (existing == null)
        {
            existing = new PerformanceGrade { FormId = formId, HrId = hrId, ConsolidatedGrade = grade, GradedAt = DateTime.UtcNow };
            _db.PerformanceGrades.Add(existing);
        }
        else
        {
            existing.HrId = hrId;
            existing.ConsolidatedGrade = grade;
            existing.GradedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();

        await _notify.ToUser(form.EmployeeId, $"Your performance form #{formId} has been graded: {grade}");
        return existing;
    }
}
