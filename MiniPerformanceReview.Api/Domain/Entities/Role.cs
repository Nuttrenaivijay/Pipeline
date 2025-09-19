namespace MiniPerformanceReview.Api.Domain.Entities;

public class Role
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = default!; // Admin, HR, Manager, Employee
    public ICollection<User> Users { get; set; } = new List<User>();
}
