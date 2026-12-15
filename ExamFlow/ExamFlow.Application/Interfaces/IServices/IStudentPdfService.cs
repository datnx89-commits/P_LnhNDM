using ExamFlow.Application.DTOs.Student;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IStudentPdfService
{
    byte[] Generate(string title, string paperSize, IReadOnlyList<StudentQuestionDto> questions);
    byte[] GenerateResult(StudentAttemptDetailDto attempt, IReadOnlyList<StudentQuestionDto> questions,
        StudentAnswerKeyDto? answerKey);
}
