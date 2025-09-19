namespace MiniPerformanceReview.Api.Domain.Entities;

public class FormTemplate
{
    public int TemplateId { get; set; }
    public int HrId { get; set; }
    public User Hr { get; set; } = default!;
    public string TemplateName { get; set; } = default!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<FormQuestion> Questions { get; set; } = new List<FormQuestion>();
}
