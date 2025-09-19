namespace MiniPerformanceReview.Api.DTOs;

public record SelfEvaluationRequest(int FormId, List<AnswerDto> Answers);
