using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniPerformanceReview.Api.Data;
using MiniPerformanceReview.Api.DTOs;
using MiniPerformanceReview.Api.Services;

namespace MiniPerformanceReview.Api.Controllers
{
    [ApiController]
    [Route("api/employee")]
    [Authorize(Roles = "Employee")]
    public class EmployeeController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IEvaluationService _evals;
        private readonly IDashboardService _dashboard;
        private readonly ICurrentUserAccessor _current;

        public EmployeeController(
            AppDbContext db,
            IEvaluationService evals,
            IDashboardService dashboard,
            ICurrentUserAccessor current)
        {
            _db = db;
            _evals = evals;
            _dashboard = dashboard;
            _current = current;
        }

        /// <summary>
        /// Get all performance forms assigned to the logged-in employee.
        /// </summary>
        [HttpGet("forms")]
        public async Task<ActionResult<ApiResponse<IEnumerable<object>>>> GetForms()
        {
            var uid = _current.UserId!.Value;

            var forms = await _db.PerformanceForms
                .Include(f => f.Template)
                .Include(f => f.Grade)
                .Include(f => f.SelfEvaluations)
                .Where(f => f.EmployeeId == uid)
                .OrderByDescending(f => f.AssignedAt)
                .Select(f => new
                {
                    f.FormId,
                    Template = f.Template.TemplateName,
                    f.AssignedAt,
                    Grade = f.Grade != null ? f.Grade.ConsolidatedGrade : (char?)null,
                    SelfSubmitted = f.SelfEvaluations.Any() // ✅ NEW: Has the employee already submitted?
                })
                .ToListAsync();

            return Ok(ApiResponse<IEnumerable<object>>.Ok(forms));
        }

        /// <summary>
        /// Get details of a specific form and its questions for the logged-in employee.
        /// </summary>
        [HttpGet("forms/{formId}")]
        public async Task<ActionResult<ApiResponse<object>>> GetForm([FromRoute] int formId)
        {
            var uid = _current.UserId!.Value;

            var form = await _db.PerformanceForms
                .Include(f => f.Template).ThenInclude(t => t.Questions)
                .Include(f => f.SelfEvaluations)
                .FirstOrDefaultAsync(f => f.FormId == formId && f.EmployeeId == uid);

            if (form == null)
                return NotFound(ApiResponse<object>.Fail("Form not found"));

            // ✅ Prevent re-opening if already submitted
            if (form.SelfEvaluations.Any())
                return BadRequest(ApiResponse<object>.Fail("You have already submitted this form."));

            var qs = form.Template.Questions.Select(q => new
            {
                q.QuestionId,
                q.QuestionText,
                q.QuestionType
            });

            return Ok(ApiResponse<object>.Ok(new
            {
                form.FormId,
                form.Template.TemplateName,
                form.AssignedAt,
                Questions = qs
            }));
        }

        /// <summary>
        /// Submit self-evaluation for a form.
        /// </summary>
        [HttpPost("forms/self-evaluate")]
        public async Task<ActionResult<ApiResponse<string>>> SubmitSelf([FromBody] SelfEvaluationRequest req)
        {
            var uid = _current.UserId!.Value;

            // ✅ Check if already submitted
            var alreadySubmitted = await _db.SelfEvaluations
                .AnyAsync(s => s.FormId == req.FormId && s.Form.EmployeeId == uid);

            if (alreadySubmitted)
                return BadRequest(ApiResponse<string>.Fail("Form already submitted."));

            await _evals.SubmitSelfAsync(
                uid,
                req.FormId,
                req.Answers.Select(a => (a.QuestionId, a.Response))
            );

            return Ok(ApiResponse<string>.Ok("Self evaluation submitted"));
        }

        /// <summary>
        /// Get the performance dashboard for the logged-in employee.
        /// </summary>
        [HttpGet("dashboard")]
        public async Task<ActionResult<ApiResponse<EmployeeDashboardDto>>> Dashboard()
        {
            var data = await _dashboard.GetEmployeeDashboardAsync(_current.UserId!.Value);
            return Ok(ApiResponse<EmployeeDashboardDto>.Ok(data));
        }
    }
}
