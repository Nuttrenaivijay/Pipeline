using Microsoft.EntityFrameworkCore;
using MiniPerformanceReview.Api.Domain.Entities;
using MiniPerformanceReview.Api.Domain.Enums;

namespace MiniPerformanceReview.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<HrManagerAssignment> HrManagerAssignments => Set<HrManagerAssignment>();
    public DbSet<ManagerEmployeeAssignment> ManagerEmployeeAssignments => Set<ManagerEmployeeAssignment>();
    public DbSet<FormTemplate> FormTemplates => Set<FormTemplate>();
    public DbSet<FormQuestion> FormQuestions => Set<FormQuestion>();
    public DbSet<PerformanceForm> PerformanceForms => Set<PerformanceForm>();
    public DbSet<SelfEvaluation> SelfEvaluations => Set<SelfEvaluation>();
    public DbSet<ManagerEvaluation> ManagerEvaluations => Set<ManagerEvaluation>();
    public DbSet<PerformanceGrade> PerformanceGrades => Set<PerformanceGrade>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<PasswordResetOtp> PasswordResetOtps => Set<PasswordResetOtp>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>(e =>
        {
            e.ToTable("roles");
            e.HasKey(x => x.RoleId);
            e.Property(x => x.RoleName).HasColumnName("role_name").IsRequired();
        });

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.UserId);
            e.Property(x => x.Email).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
            e.HasOne(x => x.Role).WithMany(r => r.Users).HasForeignKey(x => x.RoleId);
        });

        modelBuilder.Entity<HrManagerAssignment>(e =>
        {
            e.ToTable("hr_manager_assignments");
            e.HasKey(x => x.AssignmentId);
            e.HasIndex(x => new { x.HrId, x.ManagerId }).IsUnique();
            e.HasOne(x => x.Hr).WithMany(u => u.HrManagerAssignmentsAsHr).HasForeignKey(x => x.HrId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Manager).WithMany(u => u.HrManagerAssignmentsAsManager).HasForeignKey(x => x.ManagerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ManagerEmployeeAssignment>(e =>
        {
            e.ToTable("manager_employee_assignments");
            e.HasKey(x => x.AssignmentId);
            e.HasIndex(x => new { x.ManagerId, x.EmployeeId }).IsUnique();
            e.HasOne(x => x.Manager).WithMany(u => u.ManagerEmployeeAssignmentsAsManager).HasForeignKey(x => x.ManagerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Employee).WithMany(u => u.ManagerEmployeeAssignmentsAsEmployee).HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FormTemplate>(e =>
        {
            e.ToTable("form_templates");
            e.HasKey(x => x.TemplateId);
            e.HasOne(x => x.Hr).WithMany().HasForeignKey(x => x.HrId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FormQuestion>(e =>
        {
            e.ToTable("form_questions");
            e.HasKey(x => x.QuestionId);
            e.Property(x => x.QuestionType).HasConversion<string>();
            e.HasOne(x => x.Template).WithMany(t => t.Questions).HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PerformanceForm>(e =>
        {
            e.ToTable("performance_forms");
            e.HasKey(x => x.FormId);
            e.HasOne(x => x.Template).WithMany().HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AssignedByHr).WithMany().HasForeignKey(x => x.AssignedByHrId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SelfEvaluation>(e =>
        {
            e.ToTable("self_evaluations");
            e.HasKey(x => x.EvaluationId);
            e.HasOne(x => x.Form).WithMany(f => f.SelfEvaluations).HasForeignKey(x => x.FormId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ManagerEvaluation>(e =>
        {
            e.ToTable("manager_evaluations");
            e.HasKey(x => x.EvaluationId);
            e.HasOne(x => x.Form).WithMany(f => f.ManagerEvaluations).HasForeignKey(x => x.FormId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Manager).WithMany().HasForeignKey(x => x.ManagerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PerformanceGrade>(e =>
        {
            e.ToTable("performance_grades");
            e.HasKey(x => x.GradeId);
            e.Property(x => x.ConsolidatedGrade).HasMaxLength(1);
            e.HasOne(x => x.Form).WithOne(f => f.Grade).HasForeignKey<PerformanceGrade>(x => x.FormId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Hr).WithMany().HasForeignKey(x => x.HrId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(e =>
        {
            e.ToTable("notifications");
            e.HasKey(x => x.NotificationId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PasswordResetOtp>(e =>
        {
            e.ToTable("password_reset_otps");
            e.HasKey(x => x.PasswordResetOtpId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.UserId, x.Code, x.Used });
        });
    }
}
