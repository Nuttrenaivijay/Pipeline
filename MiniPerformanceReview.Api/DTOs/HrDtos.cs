using MiniPerformanceReview.Api.Domain.Enums;

namespace MiniPerformanceReview.Api.DTOs;

public record CreateTemplateRequest(string TemplateName, List<CreateQuestionDto> Questions);
public record CreateQuestionDto(string QuestionText, QuestionType QuestionType);
public record UpdateTemplateRequest(string TemplateName, List<UpdateQuestionDto> Questions);
public record UpdateQuestionDto(int? QuestionId, string QuestionText, QuestionType QuestionType, bool Remove);

public record SendFormRequest(int TemplateId, List<int> EmployeeIds);

public record GradeRequest(int FormId, char Grade); // A/B/C
