using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniPerformanceReview.Api.Data;
using MiniPerformanceReview.Api.DTOs;
using MiniPerformanceReview.Api.Services;

namespace MiniPerformanceReview.Api.Controllers;

[ApiController]
[Route("api/manager")]
[Authorize(Roles = "Manager")]
public class ManagerController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IEvaluationService _evals;
    private readonly ICurrentUserAccessor _current;

    public ManagerController(AppDbContext db, IEvaluationService evals, ICurrentUserAccessor current)
    {
        _db = db; _evals = evals; _current = current;
    }

    [HttpGet("forms/assigned")]
public async Task<ActionResult<ApiResponse<IEnumerable<object>>>> GetAssignedForms()
{
    var managerId = _current.UserId!.Value;

    var employees = await _db.ManagerEmployeeAssignments
        .Where(m => m.ManagerId == managerId)
        .Select(m => m.EmployeeId)
        .ToListAsync();

    var forms = await _db.PerformanceForms
        .Include(f => f.Template)
        .Include(f => f.Employee) // ✅ Get employee name
        .Include(f => f.ManagerEvaluations) // ✅ Check if evaluated
        .Where(f => employees.Contains(f.EmployeeId))
        .OrderByDescending(f => f.AssignedAt)
        .Select(f => new
        {
            f.FormId,
            f.EmployeeId,
            EmployeeName = f.Employee.FullName,
            Template = f.Template.TemplateName,
            HasSelf = f.SelfEvaluations.Any(),
            IsEvaluated = f.ManagerEvaluations.Any(me => me.ManagerId == managerId) // ✅ Only disable if THIS manager evaluated
        })
        .ToListAsync();

    return Ok(ApiResponse<IEnumerable<object>>.Ok(forms));
}

[HttpGet("forms/{formId}")]
public async Task<ActionResult<ApiResponse<object>>> GetFormDetails(int formId)
{
    var form = await _db.PerformanceForms
        .Include(f => f.Template).ThenInclude(t => t.Questions)
        .Include(f => f.Employee)
        .Include(f => f.SelfEvaluations)
        .FirstOrDefaultAsync(f => f.FormId == formId);

    if (form == null)
        return NotFound(ApiResponse<object>.Fail("Form not found"));

    var questions = form.Template.Questions.Select(q => new
    {
        q.QuestionId,
        q.QuestionText,
        // ✅ Employee’s self score for each question
        SelfResponse = form.SelfEvaluations
            .FirstOrDefault(s => s.QuestionId == q.QuestionId)?.Response
    });

    return Ok(ApiResponse<object>.Ok(new
    {
        form.FormId,
        Employee = new { form.Employee.UserId, form.Employee.FullName },
        Questions = questions
    }));
}


    [HttpPost("forms/evaluate")]
public async Task<ActionResult<ApiResponse<string>>> SubmitManagerEvaluation([FromBody] ManagerEvaluationRequest req)
{
    var managerId = _current.UserId!.Value;

    // ✅ Include Description in tuple
    await _evals.SubmitManagerAsync(managerId, req.FormId, 
        req.Answers.Select(a => (a.QuestionId, a.Response, a.Description)));

    return Ok(ApiResponse<string>.Ok("Manager evaluation submitted"));
}

}
