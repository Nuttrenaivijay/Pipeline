namespace MiniPerformanceReview.Api.Domain.Entities;

public class SelfEvaluation
{
    public int EvaluationId { get; set; }
    public int FormId { get; set; }
    public PerformanceForm Form { get; set; } = default!;
    public int QuestionId { get; set; }
    public FormQuestion Question { get; set; } = default!;
    public string? Response { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
}
