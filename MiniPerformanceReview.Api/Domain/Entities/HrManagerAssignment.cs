namespace MiniPerformanceReview.Api.Domain.Entities;

public class HrManagerAssignment
{
    public int AssignmentId { get; set; }
    public int HrId { get; set; }
    public User Hr { get; set; } = default!;
    public int ManagerId { get; set; }
    public User Manager { get; set; } = default!;
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
}
