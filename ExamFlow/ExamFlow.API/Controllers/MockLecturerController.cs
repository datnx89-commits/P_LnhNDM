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
    public IActionResult PostExamsImport([FromForm] ImportExamFormRequest request)
    {
        var exam = Sample("exam");
        if (exam is JsonObject item)
        {
            if (!string.IsNullOrWhiteSpace(request.Title))
                item["title"] = request.Title;
            if (request.FolderId.HasValue)
                item["folderId"] = request.FolderId.Value;
        }

        return Ok(exam);
    }

    public sealed class ImportExamFormRequest
    {
        public IFormFile? File { get; set; }
        public string? Title { get; set; }
        public int? FolderId { get; set; }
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
              "totalFolders": 6,
              "totalExams": 14,
              "publicExams": 9,
              "openErrorReports": 2,
              "recentExams": [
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
                  "updatedAt": "2026-12-10T04:28:45.2028025Z"
                },
                {
                  "id": 102,
                  "title": "Kiểm tra Giữa kỳ I — Hình học 10",
                  "folderId": 11,
                  "subjectId": 1,
                  "subjectName": "Toán học",
                  "gradeLevelId": 1,
                  "gradeLevelName": "Lớp 10",
                  "materialType": "WORKSHEET",
                  "paperSize": "A5",
                  "durationMinutes": 45,
                  "visibility": "PRIVATE",
                  "shareSlug": "hinh-hoc-10-gk1",
                  "questionCount": 25,
                  "downloadCount": 18,
                  "attemptCount": 0,
                  "updatedAt": "2026-12-09T09:15:00.000Z"
                },
                {
                  "id": 103,
                  "title": "Ôn tập Chương 2 — Dòng điện không đổi",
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
                  "updatedAt": "2026-12-08T14:20:00.000Z"
                }
              ]
            }
            """)!,
            "folders" => JsonNode.Parse(
                """
            [
              { "id": 10, "parentId": null, "level": 1, "subjectId": 1, "gradeLevelId": null, "name": "Toán học", "sortOrder": 1, "deletedAt": null },
              { "id": 11, "parentId": 10, "level": 2, "subjectId": 1, "gradeLevelId": 1, "name": "Lớp 10", "sortOrder": 1, "deletedAt": null },
              { "id": 12, "parentId": 11, "level": 3, "subjectId": 1, "gradeLevelId": 1, "name": "Chương 1 — Hàm số bậc hai", "sortOrder": 1, "deletedAt": null },
              { "id": 13, "parentId": null, "level": 1, "subjectId": 2, "gradeLevelId": null, "name": "Vật lý", "sortOrder": 2, "deletedAt": null },
              { "id": 14, "parentId": 13, "level": 2, "subjectId": 2, "gradeLevelId": 2, "name": "Lớp 11", "sortOrder": 1, "deletedAt": null },
              { "id": 15, "parentId": null, "level": 1, "subjectId": 4, "gradeLevelId": null, "name": "Tiếng Anh", "sortOrder": 3, "deletedAt": null }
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
                  "id": 102,
                  "title": "Phiếu bài tập — Vectơ trong mặt phẳng",
                  "folderId": 11,
                  "subjectId": 1,
                  "subjectName": "Toán học",
                  "gradeLevelId": 1,
                  "gradeLevelName": "Lớp 10",
                  "materialType": "WORKSHEET",
                  "paperSize": "A5",
                  "durationMinutes": 20,
                  "visibility": "PRIVATE",
                  "shareSlug": "vecto-10a",
                  "questionCount": 12,
                  "downloadCount": 14,
                  "attemptCount": 0,
                  "updatedAt": "2026-12-09T11:30:00.000Z"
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
                  "updatedAt": "2026-12-08T15:10:00.000Z"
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
                  "updatedAt": "2026-12-07T08:45:00.000Z"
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
                  "updatedAt": "2026-12-06T16:00:00.000Z"
                }
              ],
              "page": 1,
              "pageSize": 20,
              "totalItems": 5,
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
                "name": "Mẫu chuẩn THPT Chu Văn An",
                "schoolName": "TRƯỜNG THPT CHUYÊN CHU VĂN AN",
                "departmentName": "TỔ TOÁN - TIN",
                "subjectLabel": "Toán học",
                "showStudentFields": true,
                "customNote": "Thí sinh không được sử dụng tài liệu.",
                "isDefault": true
              },
              {
                "id": 2,
                "name": "Mẫu kiểm tra nhanh 15 phút",
                "schoolName": "TRƯỜNG THPT NGUYỄN HUỆ",
                "departmentName": "TỔ KHOA HỌC TỰ NHIÊN",
                "subjectLabel": "Vật lý",
                "showStudentFields": true,
                "customNote": null,
                "isDefault": false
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
