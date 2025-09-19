using MiniPerformanceReview.Api.Domain.Enums;

namespace MiniPerformanceReview.Api.Domain.Entities;

public class FormQuestion
{
    public int QuestionId { get; set; }
    public int TemplateId { get; set; }
    public FormTemplate Template { get; set; } = default!;
    public string QuestionText { get; set; } = default!;
    public QuestionType QuestionType { get; set; } = QuestionType.Text;
}
