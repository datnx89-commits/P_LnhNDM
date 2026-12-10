using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/student")]
public sealed class MockStudentController : ControllerBase
{
    [HttpGet("dashboard")]
    public IActionResult GetDashboard()
    {
        return Ok(Sample("studentDashboard"));
    }

    [HttpGet("exams")]
    public IActionResult GetExams()
    {
        return Ok(Sample("pagedExams"));
    }

    [HttpGet("exams/{examId:int}")]
    public IActionResult GetExamsByExamId(int examId)
    {
        return Ok(Sample("exam"));
    }

    [HttpGet("collections/{collectionSlug}")]
    public IActionResult GetCollectionsByCollectionSlug(string collectionSlug)
    {
        return Ok(Sample("collection"));
    }

    [HttpPost("exams/{examId:int}/offline-check")]
    public IActionResult PostExamsByExamIdOfflineCheck(int examId, [FromBody] JsonElement body)
    {
        return Updated("attemptResult", body);
    }

    [HttpPost("exams/{examId:int}/attempts")]
    public IActionResult PostExamsByExamIdAttempts(int examId, [FromBody] JsonElement body)
    {
        return Updated("attemptStart", body);
    }

    [HttpPost("attempts/{attemptId:int}/submit")]
    public IActionResult PostAttemptsByAttemptIdSubmit(int attemptId, [FromBody] JsonElement body)
    {
        return Updated("attemptResult", body);
    }

    [HttpGet("attempts/{attemptId:int}/result")]
    public IActionResult GetAttemptsByAttemptIdResult(int attemptId)
    {
        return Ok(Sample("attemptResult"));
    }

    [HttpGet("history")]
    public IActionResult GetHistory()
    {
        return Ok(Sample("pagedAttempts"));
    }

    [HttpGet("bookmarks")]
    public IActionResult GetBookmarks()
    {
        return Ok(Sample("exams"));
    }

    [HttpPost("bookmarks")]
    public IActionResult PostBookmarks([FromBody] JsonElement body)
    {
        return Updated("ok", body);
    }

    [HttpDelete("bookmarks/{examId:int}")]
    public IActionResult DeleteBookmarksByExamId(int examId)
    {
        return NoContent();
    }

    [HttpGet("error-reports")]
    public IActionResult GetErrorReports()
    {
        return Ok(Sample("reports"));
    }

    [HttpPost("error-reports")]
    public IActionResult PostErrorReports([FromBody] JsonElement body)
    {
        return Updated("report", body);
    }

    private JsonNode Sample(string kind)
    {
        var sample = kind switch
        {
            "studentDashboard" => JsonNode.Parse(
                """
            {
              "publicExamsCount": 12,
              "completedAttempts": 3,
              "averageScore": 7.5,
              "bookmarkCount": 1
            }
            """)!,
            "pagedExams" => JsonNode.Parse(
                """
            {
              "items": [
                {
                  "id": 1,
                  "title": "Đề Toán mẫu",
                  "folderId": 1,
                  "subjectId": 1,
                  "subjectName": "Toán",
                  "gradeLevelId": 1,
                  "gradeLevelName": "Lớp 10",
                  "materialType": "EXAM",
                  "paperSize": "A4",
                  "durationMinutes": 45,
                  "visibility": "PUBLIC",
                  "shareSlug": "de-toan-mau",
                  "questionCount": 1,
                  "downloadCount": 0,
                  "attemptCount": 0,
                  "updatedAt": "2026-12-10T04:28:44.594282Z"
                }
              ],
              "page": 1,
              "pageSize": 20,
              "totalItems": 1,
              "totalPages": 1
            }
            """)!,
            "exam" => JsonNode.Parse(
                """
            {
              "id": 1,
              "title": "Đề Toán mẫu",
              "folderId": 1,
              "subjectId": 1,
              "gradeLevelId": 1,
              "materialType": "EXAM",
              "paperSize": "A4",
              "durationMinutes": 45,
              "visibility": "PUBLIC",
              "shareSlug": "de-toan-mau",
              "rawText": "Câu hỏi mẫu?",
              "updatedAt": "2026-12-10T04:28:44.6533281Z",
              "questions": [
                {
                  "id": 1,
                  "questionOrder": 1,
                  "questionType": "SINGLE_CHOICE",
                  "content": "Câu hỏi mẫu?",
                  "explanation": "Giải thích mẫu",
                  "options": [
                    {
                      "id": 1,
                      "optionOrder": 1,
                      "optionLabel": "A",
                      "content": "Đáp án mẫu",
                      "isCorrect": true
                    }
                  ]
                }
              ]
            }
            """)!,
            "collection" => JsonNode.Parse(
                """
            {
              "id": 1,
              "title": "Bộ đề mẫu",
              "description": "Dữ liệu thử nghiệm",
              "visibility": "PUBLIC",
              "shareSlug": "bo-de-mau",
              "examIds": [
                1
              ],
              "createdAt": "2026-12-10T04:28:44.7073374Z"
            }
            """)!,
            "attemptResult" => JsonNode.Parse(
                """
            {
              "attemptId": 1,
              "examId": 1,
              "examTitle": "Đề Toán mẫu",
              "attemptMode": "ONLINE",
              "score": 8.5,
              "correctCount": 1,
              "totalQuestions": 1,
              "submittedAt": "2026-12-10T04:28:44.7635716Z"
            }
            """)!,
            "attemptStart" => JsonNode.Parse(
                """
            {
              "attemptId": 1,
              "examId": 1,
              "title": "Đề Toán mẫu",
              "durationMinutes": 45,
              "startedAt": "2026-12-10T04:28:44.8402887Z",
              "questions": [
                {
                  "id": 1,
                  "questionOrder": 1,
                  "questionType": "SINGLE_CHOICE",
                  "content": "Câu hỏi mẫu?",
                  "explanation": "Giải thích mẫu",
                  "options": [
                    {
                      "id": 1,
                      "optionOrder": 1,
                      "optionLabel": "A",
                      "content": "Đáp án mẫu",
                      "isCorrect": true
                    }
                  ]
                }
              ]
            }
            """)!,
            "pagedAttempts" => JsonNode.Parse(
                """
            {
              "items": [
                {
                  "attemptId": 1,
                  "examId": 1,
                  "examTitle": "Đề Toán mẫu",
                  "attemptMode": "ONLINE",
                  "score": 8.5,
                  "correctCount": 1,
                  "totalQuestions": 1,
                  "submittedAt": "2026-12-10T04:28:44.8851063Z"
                }
              ],
              "page": 1,
              "pageSize": 20,
              "totalItems": 1,
              "totalPages": 1
            }
            """)!,
            "exams" => JsonNode.Parse(
                """
            [
              {
                "id": 1,
                "title": "Đề Toán mẫu",
                "folderId": 1,
                "subjectId": 1,
                "subjectName": "Toán",
                "gradeLevelId": 1,
                "gradeLevelName": "Lớp 10",
                "materialType": "EXAM",
                "paperSize": "A4",
                "durationMinutes": 45,
                "visibility": "PUBLIC",
                "shareSlug": "de-toan-mau",
                "questionCount": 1,
                "downloadCount": 0,
                "attemptCount": 0,
                "updatedAt": "2026-12-10T04:28:44.9173722Z"
              }
            ]
            """)!,
            "ok" => JsonNode.Parse(
                """
            {
              "success": true,
              "mock": true
            }
            """)!,
            "reports" => JsonNode.Parse(
                """
            [
              {
                "id": 1,
                "examId": 1,
                "questionId": 1,
                "reporterId": 1,
                "reason": "Nội dung cần kiểm tra",
                "status": "OPEN",
                "handlerNote": null,
                "createdAt": "2026-12-10T04:28:45.1643983Z",
                "resolvedAt": null
              }
            ]
            """)!,
            "report" => JsonNode.Parse(
                """
            {
              "id": 1,
              "examId": 1,
              "questionId": 1,
              "reporterId": 1,
              "reason": "Nội dung cần kiểm tra",
              "status": "OPEN",
              "handlerNote": null,
              "createdAt": "2026-12-10T04:28:45.1643983Z",
              "resolvedAt": null
            }
            """)!,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        var routeId = RouteData.Values
            .Where(pair => pair.Key.EndsWith("Id", StringComparison.OrdinalIgnoreCase))
            .Select(pair => int.TryParse(pair.Value?.ToString(), out var value) ? value : 1)
            .FirstOrDefault(1);

        if (sample is JsonObject item)
        {
            if (item.ContainsKey("id"))
                item["id"] = routeId;
            if (item.ContainsKey("attemptId") && RouteData.Values.ContainsKey("attemptId"))
                item["attemptId"] = routeId;
            if (item.ContainsKey("examId") && RouteData.Values.ContainsKey("examId"))
                item["examId"] = routeId;
            if (item.ContainsKey("shareSlug") && RouteData.Values.ContainsKey("shareSlug"))
                item["shareSlug"] = RouteData.Values["shareSlug"]?.ToString();
            if (item.ContainsKey("shareSlug") && RouteData.Values.ContainsKey("collectionSlug"))
                item["shareSlug"] = RouteData.Values["collectionSlug"]?.ToString();
        }

        +        if (sample is JsonObject pageResult && pageResult.ContainsKey("page"))
        {
            if (int.TryParse(Request.Query["page"], out var page))
                pageResult["page"] = Math.Max(1, page);
            if (int.TryParse(Request.Query["pageSize"], out var pageSize))
                pageResult["pageSize"] = Math.Clamp(pageSize, 1, 100);
        }

        return sample;
    }

    private IActionResult Updated(string kind, JsonElement body)
    {
        var sample = Sample(kind);
        if (sample is JsonObject target && body.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in body.EnumerateObject())
            {
                if (target.ContainsKey(property.Name))
                    target[property.Name] = JsonNode.Parse(property.Value.GetRawText());
            }
        }

        return Ok(sample);
    }
}
