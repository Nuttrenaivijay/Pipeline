using Microsoft.EntityFrameworkCore;
using MiniPerformanceReview.Api.Data;
using MiniPerformanceReview.Api.Domain.Entities;

namespace MiniPerformanceReview.Api.Services;

public interface IFormService
{
    Task<List<PerformanceForm>> SendFormAsync(int hrId, int templateId, IEnumerable<int> employeeIds);
    Task<PerformanceForm?> GetFormAsync(int formId);
}

public class FormService : IFormService
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notify;

    public FormService(AppDbContext db, INotificationService notify)
    {
        _db = db; _notify = notify;
    }

    public async Task<List<PerformanceForm>> SendFormAsync(int hrId, int templateId, IEnumerable<int> employeeIds)
    {
        var template = await _db.FormTemplates.Include(t => t.Hr).FirstOrDefaultAsync(t => t.TemplateId == templateId && t.HrId == hrId);
        if (template == null) throw new InvalidOperationException("Template not found");

        var forms = new List<PerformanceForm>();
        foreach (var empId in employeeIds.Distinct())
        {
            var emp = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == empId);
            if (emp == null || emp.Role.RoleName != "Employee") continue;

            var form = new PerformanceForm { TemplateId = templateId, EmployeeId = empId, AssignedByHrId = hrId };
            _db.PerformanceForms.Add(form);
            forms.Add(form);
            await _notify.ToUser(empId, $"New performance form assigned: {template.TemplateName}");
        }
        await _db.SaveChangesAsync();
        return forms;
    }

    public Task<PerformanceForm?> GetFormAsync(int formId) =>
        _db.PerformanceForms
           .Include(f => f.Template).ThenInclude(t => t.Questions)
           .Include(f => f.SelfEvaluations)
           .Include(f => f.ManagerEvaluations)
           .Include(f => f.Grade)
           .FirstOrDefaultAsync(f => f.FormId == formId);
}
