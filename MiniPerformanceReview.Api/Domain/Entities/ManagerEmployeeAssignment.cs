namespace MiniPerformanceReview.Api.Domain.Entities;

public class ManagerEmployeeAssignment
{
    public int AssignmentId { get; set; }
    public int ManagerId { get; set; }
    public User Manager { get; set; } = default!;
    public int EmployeeId { get; set; }
    public User Employee { get; set; } = default!;
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
}
