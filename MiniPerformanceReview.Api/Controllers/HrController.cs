using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniPerformanceReview.Api.Data;
using MiniPerformanceReview.Api.DTOs;
using MiniPerformanceReview.Api.Services;


namespace MiniPerformanceReview.Api.Controllers
{
    [ApiController]
    [Route("api/hr")]
    [Authorize(Roles = "HR,Manager")]
    public class HrController : ControllerBase
    {
        private readonly ITemplateService _templates;
        private readonly IFormService _forms;
        private readonly IEvaluationService _evals;
        private readonly IGradeService _grades;
        private readonly INotificationService _notify;
        private readonly AppDbContext _db;
        private readonly ICurrentUserAccessor _current;

        public HrController(
            ITemplateService templates,
            IFormService forms,
            IEvaluationService evals,
            IGradeService grades,
            INotificationService notify,
            AppDbContext db,
            ICurrentUserAccessor current)
        {
            _templates = templates;
            _forms = forms;
            _evals = evals;
            _grades = grades;
            _notify = notify;
            _db = db;
            _current = current;
        }

        // -------------------- Templates --------------------

        [HttpPost("templates")]
        public async Task<ActionResult<ApiResponse<object>>> CreateTemplate([FromBody] CreateTemplateRequest req)
        {
            var t = await _templates.CreateTemplateAsync(_current.UserId!.Value, req);
            return Ok(ApiResponse<object>.Ok(
                new
                {
                    t.TemplateId,
                    t.TemplateName,
                    Questions = t.Questions.Select(q => new { q.QuestionId, q.QuestionText, q.QuestionType })
                },
                "Template created"));
        }

        [HttpPut("templates/{templateId}")]
        public async Task<ActionResult<ApiResponse<object>>> UpdateTemplate([FromRoute] int templateId, [FromBody] UpdateTemplateRequest req)
        {
            var t = await _templates.UpdateTemplateAsync(_current.UserId!.Value, templateId, req);
            return Ok(ApiResponse<object>.Ok(
                new
                {
                    t.TemplateId,
                    t.TemplateName,
                    Questions = t.Questions.Select(q => new { q.QuestionId, q.QuestionText, q.QuestionType })
                },
                "Template updated"));
        }

        [HttpGet("templates")]
        public async Task<ActionResult<ApiResponse<IEnumerable<object>>>> GetTemplates()
        {
            var templates = await _db.FormTemplates
                .Include(t => t.Questions)
                .Select(t => new
                {
                    t.TemplateId,
                    t.TemplateName,
                    Questions = t.Questions.Select(q => new
                    {
                        q.QuestionId,
                        q.QuestionText,
                        q.QuestionType
                    })
                })
                .ToListAsync();

            return Ok(ApiResponse<IEnumerable<object>>.Ok(templates));
        }

        [HttpDelete("templates/{templateId}")]
        public async Task<ActionResult<ApiResponse<string>>> DeleteTemplate([FromRoute] int templateId)
        {
            await _templates.DeleteTemplateAsync(_current.UserId!.Value, templateId);
            return Ok(ApiResponse<string>.Ok("Template deleted"));
        }

        // -------------------- Forms --------------------

        [HttpPost("forms/send")]
        public async Task<ActionResult<ApiResponse<object>>> SendForms([FromBody] SendFormRequest req)
        {
            var forms = await _forms.SendFormAsync(_current.UserId!.Value, req.TemplateId, req.EmployeeIds);
            return Ok(ApiResponse<object>.Ok(
                new { Count = forms.Count, FormIds = forms.Select(f => f.FormId) },
                "Forms assigned"));
        }

        [HttpGet("forms/submissions")]
        public async Task<ActionResult<ApiResponse<IEnumerable<object>>>> ViewSubmissions()
        {
            var list = await _db.PerformanceForms
                .Include(f => f.SelfEvaluations)
                .Include(f => f.Template)
                .Include(f => f.Employee)
                .Where(f => f.AssignedByHrId == _current.UserId!.Value)
                .OrderByDescending(f => f.AssignedAt)
                .Select(f => new
                {
                    f.FormId,
                    f.EmployeeId,
                    EmployeeName = f.Employee.FullName,
                    Template = f.Template.TemplateName,
                    SelfSubmitted = f.SelfEvaluations.Any()
                })
                .ToListAsync();

            return Ok(ApiResponse<IEnumerable<object>>.Ok(list));
        }

        [HttpGet("forms/{formId}/compare")]
        public async Task<ActionResult<ApiResponse<object>>> Compare([FromRoute] int formId)
        {
            var userId = _current.UserId!.Value;
            var role = _current.Role;

            IQueryable<Domain.Entities.PerformanceForm> query = _db.PerformanceForms
                .Include(f => f.Template).ThenInclude(t => t.Questions)
                .Include(f => f.SelfEvaluations)
                .Include(f => f.ManagerEvaluations)
                .Include(f => f.Employee)
                .Include(f => f.ManagerEvaluations).ThenInclude(me => me.Manager);

            if (role == "HR")
            {
                query = query.Where(f => f.AssignedByHrId == userId);
            }
            else if (role == "Manager")
            {
                var employeeIds = await _db.ManagerEmployeeAssignments
                    .Where(me => me.ManagerId == userId)
                    .Select(me => me.EmployeeId)
                    .ToListAsync();

                query = query.Where(f => employeeIds.Contains(f.EmployeeId));
            }

            var form = await query.FirstOrDefaultAsync(f => f.FormId == formId);

            if (form == null)
                return NotFound(ApiResponse<object>.Fail("Form not found"));

            var compare = form.Template.Questions.Select(q => new
            {
                q.QuestionId,
                q.QuestionText,
                Self = form.SelfEvaluations.FirstOrDefault(s => s.QuestionId == q.QuestionId)?.Response,
                Manager = form.ManagerEvaluations.FirstOrDefault(m => m.QuestionId == q.QuestionId)?.Response
            });

            var managerName = form.ManagerEvaluations.FirstOrDefault()?.Manager?.FullName;

            return Ok(ApiResponse<object>.Ok(new
            {
                form.FormId,
                form.EmployeeId,
                EmployeeName = form.Employee.FullName,
                ManagerName = managerName ?? "N/A",
                Questions = compare
            }));
        }

        [HttpPost("forms/grade")]
        public async Task<ActionResult<ApiResponse<object>>> Grade([FromBody] GradeRequest req)
        {
            var g = await _grades.GradeAsync(_current.UserId!.Value, req.FormId, req.Grade);
            return Ok(ApiResponse<object>.Ok(
                new { g.GradeId, g.FormId, g.ConsolidatedGrade, g.GradedAt },
                "Graded"));
        }

        // -------------------- Reports --------------------

[HttpGet("forms/summary")]
public async Task<ActionResult<ApiResponse<IEnumerable<object>>>> GetSummary()
{
    var userId = _current.UserId!.Value;

    var forms = await _db.PerformanceForms
        .Include(f => f.Template)
        .Include(f => f.Employee)
        .Include(f => f.Grade)
        .Include(f => f.SelfEvaluations)
        .Include(f => f.ManagerEvaluations).ThenInclude(me => me.Manager)
        .Where(f => f.AssignedByHrId == userId)
        .OrderByDescending(f => f.AssignedAt)
        .ToListAsync();

    var result = forms.Select(f =>
    {
        // ✅ Calculate averages
        double? selfAvg = f.SelfEvaluations.Any()
            ? f.SelfEvaluations
                .Select(s => double.TryParse(s.Response, out var v) ? v : (double?)null)
                .Where(v => v.HasValue)
                .DefaultIfEmpty()
                .Average(v => v ?? 0)
            : (double?)null;

        double? managerAvg = f.ManagerEvaluations.Any()
            ? f.ManagerEvaluations
                .Select(m => double.TryParse(m.Response, out var v) ? v : (double?)null)
                .Where(v => v.HasValue)
                .DefaultIfEmpty()
                .Average(v => v ?? 0)
            : (double?)null;

        return new
        {
            f.FormId,
            FormName = f.Template?.TemplateName ?? "N/A",
            f.EmployeeId,
            EmployeeName = f.Employee?.FullName ?? "N/A",
            ManagerName = f.ManagerEvaluations.FirstOrDefault()?.Manager?.FullName ?? "N/A",
            SelfScore = selfAvg.HasValue ? selfAvg.Value.ToString("0.0") : "N/A",
            ManagerScore = managerAvg.HasValue ? managerAvg.Value.ToString("0.0") : "N/A",
            ConsolidatedGrade = f.Grade != null 
    ? string.IsNullOrEmpty(f.Grade.ConsolidatedGrade.ToString()) 
        ? "Pending" 
        : f.Grade.ConsolidatedGrade.ToString() 
    : "Pending"

        };
    });

    return Ok(ApiResponse<IEnumerable<object>>.Ok(result));
}

[HttpGet("forms/export")]
public async Task<IActionResult> ExportSummary()
{
    var userId = _current.UserId!.Value;

    var forms = await _db.PerformanceForms
        .Include(f => f.Template)
        .Include(f => f.Employee)
        .Include(f => f.Grade)
        .Include(f => f.SelfEvaluations)
        .Include(f => f.ManagerEvaluations).ThenInclude(me => me.Manager)
        .Where(f => f.AssignedByHrId == userId)
        .ToListAsync();

    var lines = new List<string>();
    // ✅ CSV Header
    lines.Add("FormId,FormName,Employee,Manager,SelfScore,ManagerScore,ConsolidatedGrade");

    foreach (var f in forms)
    {
        double? selfAvg = f.SelfEvaluations.Any()
            ? f.SelfEvaluations
                .Select(s => double.TryParse(s.Response, out var v) ? v : (double?)null)
                .Where(v => v.HasValue)
                .DefaultIfEmpty()
                .Average(v => v ?? 0)
            : (double?)null;

        double? managerAvg = f.ManagerEvaluations.Any()
            ? f.ManagerEvaluations
                .Select(m => double.TryParse(m.Response, out var v) ? v : (double?)null)
                .Where(v => v.HasValue)
                .DefaultIfEmpty()
                .Average(v => v ?? 0)
            : (double?)null;

        string line = string.Join(",", new[]
{
    f.FormId.ToString(),
    f.Template?.TemplateName ?? "N/A",
    f.Employee?.FullName ?? "N/A",
    f.ManagerEvaluations.FirstOrDefault()?.Manager?.FullName ?? "N/A",
    selfAvg.HasValue ? selfAvg.Value.ToString("0.0") : "N/A",
    managerAvg.HasValue ? managerAvg.Value.ToString("0.0") : "N/A",
    f.Grade?.ConsolidatedGrade != null ? f.Grade.ConsolidatedGrade.ToString() : "Pending"
});

        lines.Add(line);
    }

    var csv = string.Join(Environment.NewLine, lines);
    var bytes = System.Text.Encoding.UTF8.GetBytes(csv);

    return File(bytes, "text/csv", "PerformanceReports.csv");
}


    }
}
