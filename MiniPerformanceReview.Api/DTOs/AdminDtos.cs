namespace MiniPerformanceReview.Api.DTOs;

public record CreateUserRequest(string FullName, string Email, string Role);
public record AssignManagersToHrRequest(int HrId, List<int> ManagerIds);
public record AssignEmployeesToManagerRequest(int ManagerId, List<int> EmployeeIds);
public record UpdateUserStatusRequest(bool IsActive);
