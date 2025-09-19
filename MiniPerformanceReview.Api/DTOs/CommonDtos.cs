namespace MiniPerformanceReview.Api.DTOs;

public record NotificationDto(int NotificationId, string Message, bool IsRead, DateTime CreatedAt);
public record DashboardItemDto(int FormId, string TemplateName, char? LatestGrade, DateTime AssignedAt,string? ManagerComment );// 👈 NEW: Add this field);
public record EmployeeDashboardDto(int UserId, string FullName, List<DashboardItemDto> History);
public record HierarchyNodeDto(int UserId, string Name, string Role, List<HierarchyNodeDto> Children);
