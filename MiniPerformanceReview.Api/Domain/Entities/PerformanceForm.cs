namespace MiniPerformanceReview.Api.Domain.Entities;

public class PerformanceForm
{
    public int FormId { get; set; }
    public int EmployeeId { get; set; }
    public User Employee { get; set; } = default!;
    public int? AssignedByHrId { get; set; }
    public User AssignedByHr { get; set; } = default!;
    public int TemplateId { get; set; }
    public FormTemplate Template { get; set; } = default!;
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    // ✅ New field for single manager comment
    public string? ManagerComment { get; set; }

    public ICollection<SelfEvaluation> SelfEvaluations { get; set; } = new List<SelfEvaluation>();
    public ICollection<ManagerEvaluation> ManagerEvaluations { get; set; } = new List<ManagerEvaluation>();
}
