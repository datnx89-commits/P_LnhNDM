using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/mock/profile")]
public sealed class MockProfileController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(Sample("user"));
    }

    [HttpPut]
    public IActionResult Put([FromBody] JsonElement body)
    {
        return Updated("user", body);
    }

    [HttpPut("password")]
    public IActionResult PutPassword([FromBody] JsonElement body)
    {
        return Updated("message", body);
    }

    private JsonNode Sample(string kind)
    {
        var sample = kind switch
        {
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
            "message" => JsonNode.Parse(
                """
            {
              "message": "Đã nhận yêu cầu mẫu."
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
