using Microsoft.EntityFrameworkCore;
using MiniPerformanceReview.Api.Data;
using MiniPerformanceReview.Api.Domain.Entities;
using MiniPerformanceReview.Api.DTOs;

namespace MiniPerformanceReview.Api.Services;

public interface IHierarchyService
{
    Task AssignManagersToHrAsync(int hrId, IEnumerable<int> managerIds);
    Task AssignEmployeesToManagerAsync(int managerId, IEnumerable<int> employeeIds);
    Task<HierarchyNodeDto> GetHierarchyAsync();
}

public class HierarchyService : IHierarchyService
{
    private readonly AppDbContext _db;
    public HierarchyService(AppDbContext db) { _db = db; }

    public async Task AssignManagersToHrAsync(int hrId, IEnumerable<int> managerIds)
    {
        var hr = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == hrId);
        if (hr == null || hr.Role.RoleName != "HR") throw new InvalidOperationException("Invalid HR");

        foreach (var managerId in managerIds.Distinct())
        {
            var manager = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == managerId);
            if (manager == null || manager.Role.RoleName != "Manager") continue;

            var exists = await _db.HrManagerAssignments.AnyAsync(a => a.HrId == hrId && a.ManagerId == managerId);
            if (!exists)
                _db.HrManagerAssignments.Add(new HrManagerAssignment { HrId = hrId, ManagerId = managerId });
        }
        await _db.SaveChangesAsync();
    }

    public async Task AssignEmployeesToManagerAsync(int managerId, IEnumerable<int> employeeIds)
    {
        var manager = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == managerId);
        if (manager == null || manager.Role.RoleName != "Manager") throw new InvalidOperationException("Invalid Manager");

        foreach (var employeeId in employeeIds.Distinct())
        {
            var emp = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == employeeId);
            if (emp == null || emp.Role.RoleName != "Employee") continue;

            var exists = await _db.ManagerEmployeeAssignments.AnyAsync(a => a.ManagerId == managerId && a.EmployeeId == employeeId);
            if (!exists)
                _db.ManagerEmployeeAssignments.Add(new ManagerEmployeeAssignment { ManagerId = managerId, EmployeeId = employeeId });
        }
        await _db.SaveChangesAsync();
    }

    // Simple tree showing HR -> Managers -> Employees
    public async Task<HierarchyNodeDto> GetHierarchyAsync()
    {
        var roles = await _db.Roles.ToDictionaryAsync(r => r.RoleId, r => r.RoleName);
        var users = await _db.Users.ToListAsync();
        var hrManagers = await _db.HrManagerAssignments.ToListAsync();
        var mgrEmps = await _db.ManagerEmployeeAssignments.ToListAsync();

        var root = new HierarchyNodeDto(0, "Organization", "Root", new List<HierarchyNodeDto>());

        var hrs = users.Where(u => roles[u.RoleId] == "HR").ToList();
        foreach (var hr in hrs)
        {
            var hrNode = new HierarchyNodeDto(hr.UserId, hr.FullName, "HR", new List<HierarchyNodeDto>());
            var mIds = hrManagers.Where(hm => hm.HrId == hr.UserId).Select(hm => hm.ManagerId).ToHashSet();
            var managers = users.Where(u => mIds.Contains(u.UserId)).ToList();

            foreach (var m in managers)
            {
                var mNode = new HierarchyNodeDto(m.UserId, m.FullName, "Manager", new List<HierarchyNodeDto>());
                var eIds = mgrEmps.Where(me => me.ManagerId == m.UserId).Select(me => me.EmployeeId).ToHashSet();
                var emps = users.Where(u => eIds.Contains(u.UserId)).ToList();
                foreach (var e in emps)
                {
                    mNode.Children.Add(new HierarchyNodeDto(e.UserId, e.FullName, "Employee", new List<HierarchyNodeDto>()));
                }
                hrNode.Children.Add(mNode);
            }
            root.Children.Add(hrNode);
        }

        return root;
    }
}
