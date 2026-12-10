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
                  "id": 101,
                  "title": "Kiểm tra 15 phút — Hàm số bậc hai",
                  "folderId": 12,
                  "subjectId": 1,
                  "subjectName": "Toán học",
                  "gradeLevelId": 1,
                  "gradeLevelName": "Lớp 10",
                  "materialType": "EXAM",
                  "paperSize": "A4",
                  "durationMinutes": 15,
                  "visibility": "PUBLIC",
                  "shareSlug": "ham-so-bac-hai-10a",
                  "questionCount": 15,
                  "downloadCount": 128,
                  "attemptCount": 46,
                  "updatedAt": "2026-12-10T04:28:44.594282Z"
                },
                {
                  "id": 103,
                  "title": "Đề ôn tập Chương 2 — Dòng điện không đổi",
                  "folderId": 14,
                  "subjectId": 2,
                  "subjectName": "Vật lý",
                  "gradeLevelId": 2,
                  "gradeLevelName": "Lớp 11",
                  "materialType": "PRACTICE",
                  "paperSize": "A4",
                  "durationMinutes": 30,
                  "visibility": "PUBLIC",
                  "shareSlug": "dong-dien-khong-doi-11",
                  "questionCount": 20,
                  "downloadCount": 92,
                  "attemptCount": 31,
                  "updatedAt": "2026-12-09T14:00:00.000Z"
                },
                {
                  "id": 104,
                  "title": "Đề thi thử THPT Quốc gia — Tiếng Anh (Đề số 01)",
                  "folderId": 15,
                  "subjectId": 4,
                  "subjectName": "Tiếng Anh",
                  "gradeLevelId": 3,
                  "gradeLevelName": "Lớp 12",
                  "materialType": "EXAM",
                  "paperSize": "A4",
                  "durationMinutes": 60,
                  "visibility": "PUBLIC",
                  "shareSlug": "thi-thu-anh-12-so-1",
                  "questionCount": 50,
                  "downloadCount": 245,
                  "attemptCount": 112,
                  "updatedAt": "2026-12-08T10:30:00.000Z"
                },
                {
                  "id": 105,
                  "title": "Kiểm tra 1 tiết — Este & Lipit",
                  "folderId": 10,
                  "subjectId": 3,
                  "subjectName": "Hóa học",
                  "gradeLevelId": 3,
                  "gradeLevelName": "Lớp 12",
                  "materialType": "EXAM",
                  "paperSize": "B5",
                  "durationMinutes": 45,
                  "visibility": "PUBLIC",
                  "shareSlug": "este-lipit-12",
                  "questionCount": 30,
                  "downloadCount": 67,
                  "attemptCount": 29,
                  "updatedAt": "2026-12-07T09:00:00.000Z"
                }
              ],
              "page": 1,
              "pageSize": 20,
              "totalItems": 4,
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
                  "attemptId": 501,
                  "examId": 101,
                  "examTitle": "Kiểm tra 15 phút — Hàm số bậc hai",
                  "attemptMode": "ONLINE",
                  "score": 9.0,
                  "correctCount": 14,
                  "totalQuestions": 15,
                  "submittedAt": "2026-12-10T04:28:44.8851063Z"
                },
                {
                  "attemptId": 502,
                  "examId": 103,
                  "examTitle": "Đề ôn tập Chương 2 — Dòng điện không đổi",
                  "attemptMode": "ONLINE",
                  "score": 8.5,
                  "correctCount": 17,
                  "totalQuestions": 20,
                  "submittedAt": "2026-12-09T15:20:00.000Z"
                },
                {
                  "attemptId": 503,
                  "examId": 104,
                  "examTitle": "Đề thi thử THPT Quốc gia — Tiếng Anh (Đề số 01)",
                  "attemptMode": "OFFLINE_CHECK",
                  "score": 7.8,
                  "correctCount": 39,
                  "totalQuestions": 50,
                  "submittedAt": "2026-12-08T19:45:00.000Z"
                }
              ],
              "page": 1,
              "pageSize": 20,
              "totalItems": 3,
              "totalPages": 1
            }
            """)!,
            "exams" => JsonNode.Parse(
                """
            [
              {
                "id": 101,
                "title": "Kiểm tra 15 phút — Hàm số bậc hai",
                "folderId": 12,
                "subjectId": 1,
                "subjectName": "Toán học",
                "gradeLevelId": 1,
                "gradeLevelName": "Lớp 10",
                "materialType": "EXAM",
                "paperSize": "A4",
                "durationMinutes": 15,
                "visibility": "PUBLIC",
                "shareSlug": "ham-so-bac-hai-10a",
                "questionCount": 15,
                "downloadCount": 128,
                "attemptCount": 46,
                "updatedAt": "2026-12-10T04:28:44.9173722Z"
              },
              {
                "id": 103,
                "title": "Đề ôn tập Chương 2 — Dòng điện không đổi",
                "folderId": 14,
                "subjectId": 2,
                "subjectName": "Vật lý",
                "gradeLevelId": 2,
                "gradeLevelName": "Lớp 11",
                "materialType": "PRACTICE",
                "paperSize": "A4",
                "durationMinutes": 30,
                "visibility": "PUBLIC",
                "shareSlug": "dong-dien-khong-doi-11",
                "questionCount": 20,
                "downloadCount": 92,
                "attemptCount": 31,
                "updatedAt": "2026-12-09T14:00:00.000Z"
              },
              {
                "id": 104,
                "title": "Đề thi thử THPT Quốc gia — Tiếng Anh (Đề số 01)",
                "folderId": 15,
                "subjectId": 4,
                "subjectName": "Tiếng Anh",
                "gradeLevelId": 3,
                "gradeLevelName": "Lớp 12",
                "materialType": "EXAM",
                "paperSize": "A4",
                "durationMinutes": 60,
                "visibility": "PUBLIC",
                "shareSlug": "thi-thu-anh-12-so-1",
                "questionCount": 50,
                "downloadCount": 245,
                "attemptCount": 112,
                "updatedAt": "2026-12-08T10:30:00.000Z"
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

        if (sample is JsonObject pageResult && pageResult.ContainsKey("page"))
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
