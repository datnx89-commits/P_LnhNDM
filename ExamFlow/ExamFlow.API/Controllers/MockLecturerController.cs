using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/lecturer")]
public sealed class MockLecturerController : ControllerBase
{
    [HttpGet("dashboard")]
    public IActionResult GetDashboard()
    {
        return Ok(Sample("lecturerDashboard"));
    }

    [HttpGet("folders/tree")]
    public IActionResult GetFoldersTree()
    {
        return Ok(Sample("folders"));
    }

    [HttpPost("folders")]
    public IActionResult PostFolders([FromBody] JsonElement body)
    {
        return Updated("folder", body);
    }

    [HttpPatch("folders/{folderId:int}")]
    public IActionResult PatchFoldersByFolderId(int folderId, [FromBody] JsonElement body)
    {
        return Updated("folder", body);
    }

    [HttpPatch("folders/{folderId:int}/visibility")]
    public IActionResult PatchFoldersByFolderIdVisibility(int folderId, [FromBody] JsonElement body)
    {
        return Updated("ok", body);
    }

    [HttpDelete("folders/{folderId:int}")]
    public IActionResult DeleteFoldersByFolderId(int folderId)
    {
        return NoContent();
    }

    [HttpGet("exams")]
    public IActionResult GetExams()
    {
        return Ok(Sample("pagedExams"));
    }

    [HttpPost("exams")]
    public IActionResult PostExams([FromBody] JsonElement body)
    {
        return Updated("exam", body);
    }

    [HttpPost("exams/import")]
    [Consumes("multipart/form-data")]
    public IActionResult PostExamsImport(
        [FromForm] IFormFile file,
        [FromForm] string? title,
        [FromForm] int? folderId)
    {
        var exam = Sample("exam");
        if (exam is JsonObject item)
        {
            if (!string.IsNullOrWhiteSpace(title))
                item["title"] = title;
            if (folderId.HasValue)
                item["folderId"] = folderId.Value;
        }

        return Ok(exam);
    }

    [HttpGet("exams/{examId:int}")]
    public IActionResult GetExamsByExamId(int examId)
    {
        return Ok(Sample("exam"));
    }

    [HttpPut("exams/{examId:int}")]
    public IActionResult PutExamsByExamId(int examId, [FromBody] JsonElement body)
    {
        return Updated("exam", body);
    }

    [HttpPatch("exams/{examId:int}/visibility")]
    public IActionResult PatchExamsByExamIdVisibility(int examId, [FromBody] JsonElement body)
    {
        return Updated("ok", body);
    }

    [HttpPatch("exams/{examId:int}/move")]
    public IActionResult PatchExamsByExamIdMove(int examId, [FromBody] JsonElement body)
    {
        return Updated("ok", body);
    }

    [HttpPost("exams/{examId:int}/clone")]
    public IActionResult PostExamsByExamIdClone(int examId, [FromBody] JsonElement body)
    {
        return Updated("exam", body);
    }

    [HttpDelete("exams/{examId:int}")]
    public IActionResult DeleteExamsByExamId(int examId)
    {
        return NoContent();
    }

    [HttpGet("header-templates")]
    public IActionResult GetHeaderTemplates()
    {
        return Ok(Sample("templates"));
    }

    [HttpPost("header-templates")]
    public IActionResult PostHeaderTemplates([FromBody] JsonElement body)
    {
        return Updated("template", body);
    }

    [HttpPut("header-templates/{templateId:int}")]
    public IActionResult PutHeaderTemplatesByTemplateId(int templateId, [FromBody] JsonElement body)
    {
        return Updated("template", body);
    }

    [HttpDelete("header-templates/{templateId:int}")]
    public IActionResult DeleteHeaderTemplatesByTemplateId(int templateId)
    {
        return NoContent();
    }

    [HttpGet("print-layout-presets")]
    public IActionResult GetPrintLayoutPresets()
    {
        return Ok(Sample("presets"));
    }

    [HttpPost("print-layout-presets")]
    public IActionResult PostPrintLayoutPresets([FromBody] JsonElement body)
    {
        return Updated("preset", body);
    }

    [HttpPut("print-layout-presets/{presetId:int}")]
    public IActionResult PutPrintLayoutPresetsByPresetId(int presetId, [FromBody] JsonElement body)
    {
        return Updated("preset", body);
    }

    [HttpDelete("print-layout-presets/{presetId:int}")]
    public IActionResult DeletePrintLayoutPresetsByPresetId(int presetId)
    {
        return NoContent();
    }

    [HttpGet("collections")]
    public IActionResult GetCollections()
    {
        return Ok(Sample("collections"));
    }

    [HttpPost("collections")]
    public IActionResult PostCollections([FromBody] JsonElement body)
    {
        return Updated("collection", body);
    }

    [HttpPut("collections/{collectionId:int}")]
    public IActionResult PutCollectionsByCollectionId(int collectionId, [FromBody] JsonElement body)
    {
        return Updated("collection", body);
    }

    [HttpDelete("collections/{collectionId:int}")]
    public IActionResult DeleteCollectionsByCollectionId(int collectionId)
    {
        return NoContent();
    }

    [HttpGet("trash")]
    public IActionResult GetTrash()
    {
        return Ok(Sample("trash"));
    }

    [HttpPost("trash/restore")]
    public IActionResult PostTrashRestore([FromBody] JsonElement body)
    {
        return Updated("ok", body);
    }

    [HttpDelete("trash/permanent")]
    public IActionResult DeleteTrashPermanent()
    {
        return NoContent();
    }

    [HttpGet("error-reports")]
    public IActionResult GetErrorReports()
    {
        return Ok(Sample("pagedReports"));
    }

    [HttpPatch("error-reports/{reportId:int}")]
    public IActionResult PatchErrorReportsByReportId(int reportId, [FromBody] JsonElement body)
    {
        return Updated("report", body);
    }

    private JsonNode Sample(string kind)
    {
        var sample = kind switch
        {
            "lecturerDashboard" => JsonNode.Parse(
                """
            {
              "totalFolders": 1,
              "totalExams": 1,
              "publicExams": 1,
              "openErrorReports": 1,
              "recentExams": [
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
                  "updatedAt": "2026-12-10T04:28:45.2028025Z"
                }
              ]
            }
            """)!,
            "folders" => JsonNode.Parse(
                """
            [
              {
                "id": 1,
                "parentId": null,
                "level": 0,
                "subjectId": 1,
                "gradeLevelId": 1,
                "name": "Đề kiểm tra mẫu",
                "sortOrder": 1,
                "deletedAt": null
              }
            ]
            """)!,
            "folder" => JsonNode.Parse(
                """
            {
              "id": 1,
              "parentId": null,
              "level": 0,
              "subjectId": 1,
              "gradeLevelId": 1,
              "name": "Đề kiểm tra mẫu",
              "sortOrder": 1,
              "deletedAt": null
            }
            """)!,
            "ok" => JsonNode.Parse(
                """
            {
              "success": true,
              "mock": true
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
            "templates" => JsonNode.Parse(
                """
            [
              {
                "id": 1,
                "name": "Mẫu đầu đề",
                "schoolName": "Trường mẫu",
                "departmentName": "Khoa mẫu",
                "subjectLabel": "Toán",
                "showStudentFields": true,
                "customNote": null,
                "isDefault": true
              }
            ]
            """)!,
            "template" => JsonNode.Parse(
                """
            {
              "id": 1,
              "name": "Mẫu đầu đề",
              "schoolName": "Trường mẫu",
              "departmentName": "Khoa mẫu",
              "subjectLabel": "Toán",
              "showStudentFields": true,
              "customNote": null,
              "isDefault": true
            }
            """)!,
            "presets" => JsonNode.Parse(
                """
            [
              {
                "id": 1,
                "name": "A4 cơ bản",
                "paperSize": "A4",
                "columns": 1,
                "fontSize": 12,
                "showAnswerKey": true
              }
            ]
            """)!,
            "preset" => JsonNode.Parse(
                """
            {
              "id": 1,
              "name": "A4 cơ bản",
              "paperSize": "A4",
              "columns": 1,
              "fontSize": 12,
              "showAnswerKey": true
            }
            """)!,
            "collections" => JsonNode.Parse(
                """
            [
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
            ]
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
            "trash" => JsonNode.Parse(
                """
            {
              "folders": [],
              "exams": []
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
