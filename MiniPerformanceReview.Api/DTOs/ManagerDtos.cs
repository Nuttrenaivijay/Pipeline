namespace MiniPerformanceReview.Api.DTOs;

public record ManagerEvaluationRequest(
    int FormId,
    List<AnswerDto> Answers,
    string? ManagerComment // ✅ New field
);

public record AnswerDto(
    int QuestionId,
    string Response
);
