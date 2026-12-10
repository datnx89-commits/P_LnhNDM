using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/admin")]
public sealed class MockAdminController : ControllerBase
{
    [HttpGet("dashboard")]
    public IActionResult GetDashboard()
    {
        return Ok(Sample("adminDashboard"));
    }

    [HttpGet("users")]
    public IActionResult GetUsers()
    {
        return Ok(Sample("pagedUsers"));
    }

    [HttpPost("users")]
    public IActionResult PostUsers([FromBody] JsonElement body)
    {
        return Updated("user", body);
    }

    [HttpPut("users/{userId:int}")]
    public IActionResult PutUsersByUserId(int userId, [FromBody] JsonElement body)
    {
        return Updated("user", body);
    }

    [HttpPatch("users/{userId:int}/status")]
    public IActionResult PatchUsersByUserIdStatus(int userId, [FromBody] JsonElement body)
    {
        return Updated("ok", body);
    }

    [HttpGet("subjects")]
    public IActionResult GetSubjects()
    {
        return Ok(Sample("subjects"));
    }

    [HttpPost("subjects")]
    public IActionResult PostSubjects([FromBody] JsonElement body)
    {
        return Updated("subject", body);
    }

    [HttpPut("subjects/{subjectId:int}")]
    public IActionResult PutSubjectsBySubjectId(int subjectId, [FromBody] JsonElement body)
    {
        return Updated("subject", body);
    }

    [HttpDelete("subjects/{subjectId:int}")]
    public IActionResult DeleteSubjectsBySubjectId(int subjectId)
    {
        return NoContent();
    }

    [HttpGet("grade-levels")]
    public IActionResult GetGradeLevels()
    {
        return Ok(Sample("gradeLevels"));
    }

    [HttpPost("grade-levels")]
    public IActionResult PostGradeLevels([FromBody] JsonElement body)
    {
        return Updated("gradeLevel", body);
    }

    [HttpPut("grade-levels/{gradeLevelId:int}")]
    public IActionResult PutGradeLevelsByGradeLevelId(int gradeLevelId, [FromBody] JsonElement body)
    {
        return Updated("gradeLevel", body);
    }

    [HttpDelete("grade-levels/{gradeLevelId:int}")]
    public IActionResult DeleteGradeLevelsByGradeLevelId(int gradeLevelId)
    {
        return NoContent();
    }

    [HttpGet("public-exams")]
    public IActionResult GetPublicExams()
    {
        return Ok(Sample("pagedExams"));
    }

    [HttpPatch("public-exams/{examId:int}/moderation")]
    public IActionResult PatchPublicExamsByExamIdModeration(int examId, [FromBody] JsonElement body)
    {
        return Updated("ok", body);
    }

    [HttpGet("reports")]
    public IActionResult GetReports()
    {
        return Ok(Sample("pagedReports"));
    }

    [HttpPatch("reports/{reportId:int}")]
    public IActionResult PatchReportsByReportId(int reportId, [FromBody] JsonElement body)
    {
        return Updated("report", body);
    }

    [HttpGet("audit-logs")]
    public IActionResult GetAuditLogs()
    {
        return Ok(Sample("pagedAuditLogs"));
    }

    private JsonNode Sample(string kind)
    {
        var sample = kind switch
        {
            "adminDashboard" => JsonNode.Parse(
                """
            {
              "totalUsers": 1,
              "totalExams": 1,
              "publicExams": 1,
              "openReports": 1
            }
            """)!,
            "pagedUsers" => JsonNode.Parse(
                """
            {
              "items": [
                {
                  "id": 1,
                  "email": "student@example.test",
                  "fullName": "Nguyễn Văn Mẫu",
                  "phone": "0900000000",
                  "avatarUrl": null,
                  "role": "STUDENT",
                  "status": "ACTIVE"
                }
              ],
              "page": 1,
              "pageSize": 20,
              "totalItems": 1,
              "totalPages": 1
            }
            """)!,
            "user" => JsonNode.Parse(
                """
            {
              "id": 1,
              "email": "student@example.test",
              "fullName": "Nguyễn Văn Mẫu",
              "phone": "0900000000",
              "avatarUrl": null,
              "role": "STUDENT",
              "status": "ACTIVE"
            }
            """)!,
            "ok" => JsonNode.Parse(
                """
            {
              "success": true,
              "mock": true
            }
            """)!,
            "subjects" => JsonNode.Parse(
                """
            [
              {
                "id": 1,
                "code": "MATH",
                "name": "Toán",
                "isHidden": false,
                "sortOrder": 1
              }
            ]
            """)!,
            "subject" => JsonNode.Parse(
                """
            {
              "id": 1,
              "code": "MATH",
              "name": "Toán",
              "isHidden": false,
              "sortOrder": 1
            }
            """)!,
            "gradeLevels" => JsonNode.Parse(
                """
            [
              {
                "id": 1,
                "code": "G10",
                "name": "Lớp 10",
                "isHidden": false,
                "sortOrder": 1
              }
            ]
            """)!,
            "gradeLevel" => JsonNode.Parse(
                """
            {
              "id": 1,
              "code": "G10",
              "name": "Lớp 10",
              "isHidden": false,
              "sortOrder": 1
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
            "pagedReports" => JsonNode.Parse(
                """
            {
              "items": [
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
              ],
              "page": 1,
              "pageSize": 20,
              "totalItems": 1,
              "totalPages": 1
            }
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
            "pagedAuditLogs" => JsonNode.Parse(
                """
            {
              "items": [
                {
                  "id": 1,
                  "actorId": 1,
                  "actorEmail": "student@example.test",
                  "action": "CREATE",
                  "target": "EXAM",
                  "detail": "Thao tác mẫu",
                  "createdAt": "2026-12-10T04:28:45.7638095Z"
                }
              ],
              "page": 1,
              "pageSize": 20,
              "totalItems": 1,
              "totalPages": 1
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
