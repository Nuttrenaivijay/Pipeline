namespace MiniPerformanceReview.Api.Domain.Entities;

public class PerformanceGrade
{
    public int GradeId { get; set; }
    public int FormId { get; set; }
    public PerformanceForm Form { get; set; } = default!;
    public int HrId { get; set; }
    public User Hr { get; set; } = default!;
    public char ConsolidatedGrade { get; set; } // A, B, C
    public DateTime GradedAt { get; set; } = DateTime.UtcNow;
}
