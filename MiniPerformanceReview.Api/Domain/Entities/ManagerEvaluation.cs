namespace MiniPerformanceReview.Api.Domain.Entities;

public class ManagerEvaluation
{
    public int EvaluationId { get; set; }
    public int FormId { get; set; }
    public PerformanceForm Form { get; set; } = default!;
    public int QuestionId { get; set; }
    public FormQuestion Question { get; set; } = default!;
    public int ManagerId { get; set; }
    public User Manager { get; set; } = default!;
    public string? Response { get; set; }
    public string? Description { get; set; }  // ✅ New field
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
}
