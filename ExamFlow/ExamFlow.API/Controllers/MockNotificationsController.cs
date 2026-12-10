using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/notifications")]
public sealed class MockNotificationsController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(Sample("pagedNotifications"));
    }

    [HttpGet("unread-count")]
    public IActionResult GetUnreadCount()
    {
        return Ok(Sample("unreadCount"));
    }

    [HttpPatch("{notificationId:int}/read")]
    public IActionResult PatchByNotificationIdRead(int notificationId, [FromBody] JsonElement body)
    {
        return Updated("notification", body);
    }

    [HttpPatch("read-all")]
    public IActionResult PatchReadAll([FromBody] JsonElement body)
    {
        return Updated("unreadZero", body);
    }

    private JsonNode Sample(string kind)
    {
        var sample = kind switch
        {
            "pagedNotifications" => JsonNode.Parse(
                """
            {
              "items": [
                {
                  "id": 1,
                  "type": "SYSTEM",
                  "title": "Thông báo mẫu",
                  "message": "Đây là dữ liệu thử nghiệm.",
                  "isRead": false,
                  "createdAt": "2026-12-10T04:28:45.8345754Z"
                }
              ],
              "page": 1,
              "pageSize": 20,
              "totalItems": 1,
              "totalPages": 1
            }
            """)!,
            "unreadCount" => JsonNode.Parse(
                """
            {
              "unreadCount": 1
            }
            """)!,
            "notification" => JsonNode.Parse(
                """
            {
              "id": 1,
              "type": "SYSTEM",
              "title": "Thông báo mẫu",
              "message": "Đây là dữ liệu thử nghiệm.",
              "isRead": false,
              "createdAt": "2026-12-10T04:28:45.9263001Z"
            }
            """)!,
            "unreadZero" => JsonNode.Parse(
                """
            {
              "unreadCount": 0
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
