using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public sealed class StudentExamActionService(
    IStudentExamActionRepository repository,
    IStudentPdfService pdf) : IStudentExamActionService
{
    public async Task<StudentAttemptStartedDto> StartAsync(
        long studentId, StartStudentAttemptDto request, CancellationToken cancellationToken)
    {
        await RequirePublicExamAsync(request.ExamId, cancellationToken);
        var questions = await repository.GetExamQuestionsWithOptionsReadOnlyAsync(request.ExamId, cancellationToken);
        if (questions.Count == 0)
            throw new AppException(422, "Đề chưa có câu hỏi để làm.");

        var ordered = request.ShuffleQuestions
            ? questions.OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue)).ToList()
            : questions;
        var snapshot = new AttemptSnapshot(
            ordered.Select(q => q.Id).ToArray(),
            ordered.ToDictionary(q => q.Id, Fingerprint),
            null,
            null);

        var attempt = new ExamAttempt
        {
            StudentId = studentId,
            ExamId = request.ExamId,
            AttemptMode = "ONLINE",
            Status = "IN_PROGRESS",
            IsShuffled = request.ShuffleQuestions,
            QuestionOrderSnapshot = JsonSerializer.Serialize(snapshot),
            TotalQuestions = questions.Count,
            StartedAt = DateTime.UtcNow
        };
        await repository.AddAttemptAsync(attempt, cancellationToken);

        return new StudentAttemptStartedDto(
            attempt.Id,
            attempt.ExamId,
            attempt.StartedAt,
            ordered.Select((q, index) => SafeQuestion(q, index + 1)).ToList());
    }

    public async Task<StudentAttemptDraftDto> GetDraftAsync(
        long studentId, long attemptId, CancellationToken cancellationToken)
    {
        var attempt = await RequireDraftAsync(studentId, attemptId, cancellationToken);
        var snapshot = ParseSnapshot(attempt.QuestionOrderSnapshot);
        var questions = await repository.GetExamQuestionsWithOptionsReadOnlyAsync(
            attempt.ExamId, cancellationToken);
        ValidateVersion(snapshot, questions);
        var byId = questions.ToDictionary(q => q.Id);
        var saved = await repository.GetAttemptAnswersWithOptionsReadOnlyAsync(
            attemptId, cancellationToken);
        return new StudentAttemptDraftDto(
            attempt.Id, attempt.ExamId, attempt.StartedAt,
            snapshot.Order.Select((id, index) => SafeQuestion(byId[id], index + 1)).ToList(),
            saved.Select(a => new StudentAnswerInputDto
            {
                QuestionId = a.QuestionId,
                SelectedOptionIds = a.AttemptAnswerOptions.Select(o => o.SelectedOptionId).ToList()
            }).ToList());
    }

    public Task SaveDraftAsync(
        long studentId, long attemptId, SubmitStudentAttemptDto request,
        CancellationToken cancellationToken) =>
        repository.ExecuteInTransactionAsync(IsolationLevel.Serializable, async ct =>
        {
            var attempt = await RequireDraftAsync(studentId, attemptId, ct);
            var snapshot = ParseSnapshot(attempt.QuestionOrderSnapshot);
            var questions = await repository.GetExamQuestionsWithOptionsReadOnlyAsync(attempt.ExamId, ct);
            ValidateVersion(snapshot, questions);
            var answers = ValidateAnswers(snapshot.Order, questions, request.Answers);
            await repository.ReplaceAttemptAnswersAsync(attemptId,
                BuildAttemptAnswers(attemptId, questions, answers, false), ct);
            return true;
        }, cancellationToken);

    public Task<StudentSubmissionDto> SubmitAsync(
        long studentId, long attemptId, string idempotencyKey,
        SubmitStudentAttemptDto request, CancellationToken cancellationToken)
    {
        ValidateKey(idempotencyKey);
        var keyHash = Hash(idempotencyKey);
        var payloadHash = PayloadHash(request);

        return repository.ExecuteInTransactionAsync(IsolationLevel.Unspecified, async ct =>
        {
            var attempt = await repository.GetAttemptReadOnlyAsync(attemptId, ct)
                ?? throw new AppException(404, "Lượt làm không tồn tại.");
            if (attempt.StudentId != studentId)
                throw new AppException(403, "Bạn không sở hữu lượt làm này.");
            if (attempt.AttemptMode != "ONLINE")
                throw new AppException(409, "Chỉ lượt ONLINE mới được nộp tại đây.");

            var snapshot = ParseSnapshot(attempt.QuestionOrderSnapshot);
            if (attempt.Status == "SUBMITTED")
                return await ReplayOrThrowAsync(attempt, snapshot, keyHash, payloadHash,
                    "Lượt làm đã được nộp với yêu cầu khác.", ct);
            if (attempt.Status != "IN_PROGRESS")
                throw new AppException(409, "Lượt làm không còn ở trạng thái làm bài.");

            var exam = await RequirePublicExamAsync(attempt.ExamId, ct);
            var questions = await repository.GetExamQuestionsWithOptionsReadOnlyAsync(attempt.ExamId, ct);
            ValidateVersion(snapshot, questions);
            var answers = ValidateAnswers(snapshot.Order, questions, request.Answers);
            var grade = exam.AnswerVisibility == "WITH_ANSWERS" && exam.HasAnswerKey;
            var now = DateTime.UtcNow;
            var snapshotJson = JsonSerializer.Serialize(snapshot with { KeyHash = keyHash, PayloadHash = payloadHash });
            var correctCount = grade ? Score(questions, answers) : (int?)null;
            var scorePercentage = correctCount is int count ? Percentage(count, questions.Count) : (decimal?)null;

            if (!await repository.TryMarkAttemptSubmittedAsync(
                attemptId, studentId, now, correctCount, scorePercentage, snapshotJson, ct))
            {
                var current = await repository.GetAttemptReadOnlyAsync(attemptId, ct)
                    ?? throw new AppException(404, "Lượt làm không tồn tại.");
                return await ReplayOrThrowAsync(current, ParseSnapshot(current.QuestionOrderSnapshot),
                    keyHash, payloadHash, "Lượt làm vừa được nộp bởi yêu cầu khác.", ct);
            }

            await repository.ReplaceAttemptAnswersAsync(attemptId,
                BuildAttemptAnswers(attemptId, questions, answers, grade), ct);
            await repository.IncrementOnlineAttemptCountAsync(attempt.ExamId, ct);
            return BuildResult(attemptId, attempt.ExamId, "ONLINE", now, snapshot.Order, questions, answers, grade);
        }, cancellationToken);
    }

    public async Task<StudentAnswerKeyDto> GetAnswerKeyAsync(
        long examId, CancellationToken cancellationToken)
    {
        var exam = await RequirePublicExamAsync(examId, cancellationToken);
        RequireAnswersVisible(exam);
        var questions = await repository.GetExamQuestionsWithOptionsReadOnlyAsync(examId, cancellationToken);
        return new StudentAnswerKeyDto(
            examId,
            questions.Select(q => new StudentAnswerKeyItemDto(
                q.Id,
                q.QuestionOptions.Where(o => o.IsCorrect).Select(o => o.Id).ToList(),
                q.Explanation)).ToList());
    }

    public Task<StudentSubmissionDto> CheckOfflineAsync(
        long studentId, long examId, string idempotencyKey,
        SubmitStudentAttemptDto request, CancellationToken cancellationToken)
    {
        ValidateKey(idempotencyKey);
        var keyHash = Hash(idempotencyKey);
        var payloadHash = PayloadHash(request);

        return repository.ExecuteInTransactionAsync(IsolationLevel.Serializable, async ct =>
        {
            await repository.AcquireOfflineLockAsync(studentId, examId, keyHash, ct);

            var existing = await repository.FindOfflineAttemptByKeyAsync(studentId, examId, keyHash, ct);
            if (existing is not null)
                return await ReplayOrThrowAsync(existing, ParseSnapshot(existing.QuestionOrderSnapshot),
                    keyHash, payloadHash, "Idempotency-Key đã được dùng với nội dung khác.", ct);

            var exam = await RequirePublicExamAsync(examId, ct);
            RequireAnswersVisible(exam);
            var questions = await repository.GetExamQuestionsWithOptionsReadOnlyAsync(examId, ct);
            if (questions.Count == 0)
                throw new AppException(422, "Đề chưa có câu hỏi để chấm.");

            var order = questions.Select(q => q.Id).ToArray();
            var answers = ValidateAnswers(order, questions, request.Answers);
            var now = DateTime.UtcNow;
            var attempt = CreateOfflineAttempt(studentId, examId, order, questions, answers, keyHash, payloadHash, now);

            await repository.AddAttemptAsync(attempt, ct);
            return BuildResult(attempt.Id, examId, "OFFLINE_CHECK", now, order, questions, answers, true);
        }, cancellationToken);
    }

    public async Task<byte[]> ExportPdfAsync(
        long studentId, long examId, ExportStudentExamPdfDto request, CancellationToken cancellationToken)
    {
        if (request.PaperSize is not ("A4" or "A5" or "B5"))
            throw new AppException(400, "Khổ giấy chỉ hỗ trợ A4, A5 hoặc B5.");

        var exam = await RequirePublicExamAsync(examId, cancellationToken);
        var questions = await repository.GetExamQuestionsWithOptionsReadOnlyAsync(examId, cancellationToken);
        if (questions.Count == 0)
            throw new AppException(422, "Đề chưa có câu hỏi để xuất PDF.");

        var ordered = request.ShuffleQuestions
            ? questions.OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue)).ToList()
            : questions;

        var bytes = pdf.Generate(
            exam.Title,
            request.PaperSize,
            ordered.Select((q, index) => SafeQuestion(q, index + 1)).ToList());

        await repository.IncrementPdfDownloadCountAsync(examId, cancellationToken);
        return bytes;
    }

    private async Task<StudentSubmissionDto> ReplayOrThrowAsync(
        ExamAttempt attempt, AttemptSnapshot snapshot, string keyHash, string payloadHash,
        string conflictMessage, CancellationToken ct)
    {
        if (attempt.Status != "SUBMITTED" || snapshot.KeyHash != keyHash || snapshot.PayloadHash != payloadHash)
            throw new AppException(409, conflictMessage);
        return await BuildResultAsync(attempt, ct);
    }

    private static IEnumerable<AttemptAnswer> BuildAttemptAnswers(
        long attemptId, IReadOnlyList<ExamQuestion> questions,
        IReadOnlyDictionary<long, List<long>> answers, bool grade) =>
        questions.Select(question =>
        {
            var selected = answers[question.Id];
            return new AttemptAnswer
            {
                AttemptId = attemptId,
                QuestionId = question.Id,
                IsCorrect = grade ? IsCorrect(question, selected) : null,
                AttemptAnswerOptions = selected.Select(id => new AttemptAnswerOption { SelectedOptionId = id }).ToList()
            };
        });

    private static ExamAttempt CreateOfflineAttempt(
        long studentId, long examId, long[] order, IReadOnlyList<ExamQuestion> questions,
        IReadOnlyDictionary<long, List<long>> answers, string keyHash, string payloadHash, DateTime now)
    {
        var correct = Score(questions, answers);
        var snapshot = new AttemptSnapshot(order, questions.ToDictionary(q => q.Id, Fingerprint), keyHash, payloadHash);
        return new ExamAttempt
        {
            StudentId = studentId,
            ExamId = examId,
            AttemptMode = "OFFLINE_CHECK",
            Status = "SUBMITTED",
            IsShuffled = false,
            QuestionOrderSnapshot = JsonSerializer.Serialize(snapshot),
            TotalQuestions = questions.Count,
            CorrectCount = correct,
            ScorePercentage = Percentage(correct, questions.Count),
            StartedAt = now,
            SubmittedAt = now,
            AttemptAnswers = questions.Select(q => new AttemptAnswer
            {
                QuestionId = q.Id,
                IsCorrect = IsCorrect(q, answers[q.Id]),
                AttemptAnswerOptions = answers[q.Id].Select(id => new AttemptAnswerOption { SelectedOptionId = id }).ToList()
            }).ToList()
        };
    }

    private async Task<Exam> RequirePublicExamAsync(long examId, CancellationToken cancellationToken) =>
        await repository.GetPublicExamReadOnlyAsync(examId, cancellationToken)
        ?? throw new AppException(404, "Đề không còn khả dụng.");

    private async Task<ExamAttempt> RequireDraftAsync(
        long studentId, long attemptId, CancellationToken cancellationToken)
    {
        var attempt = await repository.GetAttemptReadOnlyAsync(attemptId, cancellationToken)
            ?? throw new AppException(404, "Lượt làm không tồn tại.");
        if (attempt.StudentId != studentId)
            throw new AppException(403, "Bạn không sở hữu lượt làm này.");
        if (attempt.AttemptMode != "ONLINE" || attempt.Status != "IN_PROGRESS")
            throw new AppException(409, "Lượt làm không còn ở trạng thái làm bài.");
        await RequirePublicExamAsync(attempt.ExamId, cancellationToken);
        return attempt;
    }

    private static StudentQuestionDto SafeQuestion(ExamQuestion q, int order) =>
        new(q.Id, order, q.QuestionType, q.Content,
            q.QuestionOptions.OrderBy(o => o.OptionOrder)
                .Select(o => new StudentQuestionOptionDto(o.Id, o.OptionLabel, o.Content)).ToList());

    private static Dictionary<long, List<long>> ValidateAnswers(
        IReadOnlyList<long> order, IReadOnlyList<ExamQuestion> questions,
        IReadOnlyList<StudentAnswerInputDto> submitted)
    {
        if (submitted.Select(a => a.QuestionId).Distinct().Count() != submitted.Count)
            throw new AppException(400, "QuestionId bị trùng.");

        var allowed = questions.ToDictionary(
            q => q.Id,
            q => q.QuestionOptions.Select(o => o.Id).ToHashSet());
        if (order.Count != questions.Count || order.Any(id => !allowed.ContainsKey(id)))
            throw new AppException(409, "Nội dung đề đã thay đổi.");

        var result = order.ToDictionary(id => id, _ => new List<long>());
        foreach (var answer in submitted)
        {
            if (!allowed.TryGetValue(answer.QuestionId, out var options))
                throw new AppException(422, "Câu hỏi không thuộc đề.");
            if (answer.SelectedOptionIds is null
                || answer.SelectedOptionIds.Distinct().Count() != answer.SelectedOptionIds.Count
                || answer.SelectedOptionIds.Any(id => !options.Contains(id)))
                throw new AppException(422, "Lựa chọn không thuộc câu hỏi hoặc bị trùng.");

            result[answer.QuestionId] = answer.SelectedOptionIds;
        }
        return result;
    }

    private static bool IsCorrect(ExamQuestion question, IReadOnlyCollection<long> selected)
    {
        var correct = question.QuestionOptions.Where(o => o.IsCorrect).Select(o => o.Id).ToArray();
        return StudentAnswerGrader.IsCorrect(correct, selected);
    }

    private static int Score(
        IReadOnlyList<ExamQuestion> questions, IReadOnlyDictionary<long, List<long>> answers) =>
        questions.Count(q => IsCorrect(q, answers[q.Id]));

    private static decimal Percentage(int correct, int total) =>
        StudentAnswerGrader.Percentage(correct, total);

    private static void RequireAnswersVisible(Exam exam)
    {
        if (exam.AnswerVisibility != "WITH_ANSWERS")
            throw new AppException(403, "Đề chưa cho phép xem đáp án.");
        if (!exam.HasAnswerKey)
            throw new AppException(422, "Đề chưa có khóa đáp án.");
    }

    private static void ValidateVersion(AttemptSnapshot snapshot, IReadOnlyList<ExamQuestion> questions)
    {
        if (snapshot.Order.Length != questions.Count
            || questions.Any(q => !snapshot.Versions.TryGetValue(q.Id, out var version)
                || version != Fingerprint(q)))
            throw new AppException(409, "Nội dung đề đã thay đổi, vui lòng bắt đầu lượt mới.");
    }

    private static string Fingerprint(ExamQuestion question) => Hash(JsonSerializer.Serialize(new
    {
        question.Id,
        question.QuestionOrder,
        question.QuestionType,
        question.Content,
        question.UpdatedAt,
        Options = question.QuestionOptions.OrderBy(o => o.Id)
            .Select(o => new { o.Id, o.Content, o.IsCorrect, o.OptionOrder })
    }));

    private static string PayloadHash(SubmitStudentAttemptDto request) => Hash(
        JsonSerializer.Serialize(request.Answers.OrderBy(a => a.QuestionId)
            .Select(a => new
            {
                a.QuestionId,
                Options = a.SelectedOptionIds?.OrderBy(id => id).ToArray()
            })));

    private static string Hash(string input) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input)));

    private static void ValidateKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length is < 8 or > 128)
            throw new AppException(400, "Idempotency-Key phải dài từ 8 đến 128 ký tự.");
    }

    private static AttemptSnapshot ParseSnapshot(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new AppException(409, "Lượt làm thiếu dữ liệu thứ tự câu hỏi.");
        try
        {
            return JsonSerializer.Deserialize<AttemptSnapshot>(json)
                ?? throw new JsonException();
        }
        catch (JsonException)
        {
            throw new AppException(409, "Dữ liệu lượt làm không tương thích.");
        }
    }

    private async Task<StudentSubmissionDto> BuildResultAsync(
        ExamAttempt attempt, CancellationToken cancellationToken)
    {
        var exam = await RequirePublicExamAsync(attempt.ExamId, cancellationToken);
        var questions = await repository.GetExamQuestionsWithOptionsReadOnlyAsync(attempt.ExamId, cancellationToken);
        var snapshot = ParseSnapshot(attempt.QuestionOrderSnapshot);
        var answerRows = await repository.GetAttemptAnswersWithOptionsReadOnlyAsync(attempt.Id, cancellationToken);
        var answerByQuestion = answerRows.ToDictionary(a => a.QuestionId);
        var answers = answerByQuestion.ToDictionary(
            row => row.Key,
            row => row.Value.AttemptAnswerOptions.Select(o => o.SelectedOptionId).ToList());
        foreach (var id in snapshot.Order)
            answers.TryAdd(id, []);

        var reveal = exam.AnswerVisibility == "WITH_ANSWERS" && attempt.ScorePercentage != null;
        var byId = questions.ToDictionary(q => q.Id);
        var contentUnchanged = questions.Count == snapshot.Order.Length
            && questions.All(q => snapshot.Versions.TryGetValue(q.Id, out var version)
                && version == Fingerprint(q));

        var results = snapshot.Order.Select(id =>
        {
            var selected = answers.GetValueOrDefault(id) ?? [];
            answerByQuestion.TryGetValue(id, out var stored);
            var question = byId.GetValueOrDefault(id);
            var showKey = reveal && contentUnchanged && question is not null;
            return new StudentQuestionResultDto(
                id,
                selected,
                reveal ? stored?.IsCorrect : null,
                showKey ? question!.QuestionOptions.Where(o => o.IsCorrect).Select(o => o.Id).ToList() : null,
                showKey ? question!.Explanation : null);
        }).ToList();

        return new StudentSubmissionDto(
            attempt.Id, attempt.ExamId, attempt.AttemptMode,
            "SUBMITTED", attempt.TotalQuestions,
            reveal ? attempt.CorrectCount : null,
            reveal ? attempt.ScorePercentage : null,
            attempt.SubmittedAt ?? attempt.StartedAt, results);
    }

    private static StudentSubmissionDto BuildResult(
        long attemptId, long examId, string mode, DateTime submittedAt,
        IReadOnlyList<long> order, IReadOnlyList<ExamQuestion> questions,
        IReadOnlyDictionary<long, List<long>> answers, bool reveal)
    {
        var byId = questions.ToDictionary(q => q.Id);
        var results = order.Where(byId.ContainsKey).Select(id =>
        {
            var q = byId[id];
            var selected = answers.GetValueOrDefault(id) ?? [];
            return new StudentQuestionResultDto(
                id,
                selected,
                reveal ? IsCorrect(q, selected) : null,
                reveal ? q.QuestionOptions.Where(o => o.IsCorrect).Select(o => o.Id).ToList() : null,
                reveal ? q.Explanation : null);
        }).ToList();

        var correct = reveal ? results.Count(r => r.IsCorrect == true) : (int?)null;
        return new StudentSubmissionDto(
            attemptId, examId, mode, "SUBMITTED",
            order.Count, correct,
            correct is int value ? Percentage(value, order.Count) : null,
            submittedAt, results);
    }

    private sealed record AttemptSnapshot(
        long[] Order,
        Dictionary<long, string> Versions,
        string? KeyHash,
        string? PayloadHash);
}
