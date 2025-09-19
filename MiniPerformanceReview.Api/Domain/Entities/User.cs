namespace MiniPerformanceReview.Api.Domain.Entities;

public class User
{
    public int UserId { get; set; }
    public int RoleId { get; set; }
    public Role Role { get; set; } = default!;
    public string FullName { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string PasswordHash { get; set; } = default!;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<HrManagerAssignment> HrManagerAssignmentsAsHr { get; set; } = new List<HrManagerAssignment>();
    public ICollection<HrManagerAssignment> HrManagerAssignmentsAsManager { get; set; } = new List<HrManagerAssignment>();
    public ICollection<ManagerEmployeeAssignment> ManagerEmployeeAssignmentsAsManager { get; set; } = new List<ManagerEmployeeAssignment>();
    public ICollection<ManagerEmployeeAssignment> ManagerEmployeeAssignmentsAsEmployee { get; set; } = new List<ManagerEmployeeAssignment>();
}
