using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;
using LSC.AgenticUserPortal.Api.Services;

namespace LSC.AgenticUserPortal.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AgentController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;
    private readonly IUserService _userService;

    private const string Model = "gpt-4o-mini";

    public AgentController(IHttpClientFactory httpClientFactory, IConfiguration config, IUserService userService)
    {
        _httpClientFactory = httpClientFactory;
        _config = config;
        _userService = userService;
    }

    public record AgentRequest(string Command);

    [HttpPost("execute")]
    public async Task<IActionResult> Execute([FromBody] AgentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Command))
            return BadRequest("Command is required.");

        var apiKey = _config["OpenAI:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            return StatusCode(500, "OpenAI:ApiKey is missing in configuration.");

        var messages = new List<object>
        {
            new {
                role = "system",
content =
@"You are an admin assistant for a User Management system.
You can call tools to perform actions.

Rules:
- Use tools only when needed.
- After a tool succeeds, do NOT call the same tool again for the same request.
- For createUser: call createUser once, then respond with a short confirmation.
- For delete: always searchUser first. If exactly one match, deleteUser once. If multiple matches, ask a clarifying question and stop.
- If a tool returns success=false, explain briefly and stop.
- If the admin provides an email address, you MUST use getUserByEmail(email) to identify the user, then deleteUser(id).
- If a tool result has ok=false, do not repeat the same tool call. Respond with the message and ask the admin for corrected input."
            },
            new { role = "user", content = request.Command }
        };

        var tools = GetTools();

        for (var step = 0; step < 8; step++)
        {
            var responseJson = await CallOpenAiAsync(apiKey, messages, tools);
            using var doc = JsonDocument.Parse(responseJson);

            var msg = doc.RootElement.GetProperty("choices")[0].GetProperty("message");

            // Save assistant message to conversation
            messages.Add(MessageElementToObject(msg));

            // Tool calls?
            if (msg.TryGetProperty("tool_calls", out var toolCalls) &&
                toolCalls.ValueKind == JsonValueKind.Array &&
                toolCalls.GetArrayLength() > 0)
            {
                foreach (var tc in toolCalls.EnumerateArray())
                {
                    var toolCallId = tc.GetProperty("id").GetString()!;
                    var fn = tc.GetProperty("function");
                    var fnName = fn.GetProperty("name").GetString()!;
                    var argsJson = fn.GetProperty("arguments").GetString() ?? "{}";

                    var toolResult = await ExecuteToolAsync(fnName, argsJson);

                    messages.Add(new
                    {
                        role = "tool",
                        tool_call_id = toolCallId,
                        content = toolResult
                    });
                }

                continue;
            }

            // Final answer
            var finalText = msg.TryGetProperty("content", out var contentEl) && contentEl.ValueKind == JsonValueKind.String
                ? contentEl.GetString()
                : "";

            return Ok(new { result = finalText });
        }

        return StatusCode(500, "Agent exceeded max steps.");
    }

    private async Task<string> CallOpenAiAsync(string apiKey, List<object> messages, object tools)
    {
        var client = _httpClientFactory.CreateClient("OpenAI");

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

        var payload = new
        {
            model = Model,
            temperature = 0,
            messages,
            tools,
            tool_choice = "auto"
        };

        var json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        using var resp = await client.PostAsync("chat/completions", content);
        var body = await resp.Content.ReadAsStringAsync();

        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"OpenAI error ({(int)resp.StatusCode}): {body}");

        return body;
    }

    private static object MessageElementToObject(JsonElement msg)
    {
        // Keep tool_calls if present
        if (msg.TryGetProperty("tool_calls", out var toolCalls) &&
            toolCalls.ValueKind == JsonValueKind.Array &&
            toolCalls.GetArrayLength() > 0)
        {
            return new
            {
                role = "assistant",
                content = msg.TryGetProperty("content", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() : null,
                tool_calls = JsonSerializer.Deserialize<object>(toolCalls.GetRawText())
            };
        }

        return new
        {
            role = "assistant",
            content = msg.TryGetProperty("content", out var contentEl) && contentEl.ValueKind == JsonValueKind.String ? contentEl.GetString() : null
        };
    }

    private static object GetTools()
    {
        return new object[]
        {
            new {
                type = "function",
                function = new {
                    name = "searchUser",
                    description = "Search users by full name (e.g., 'John Doe') and return matches.",
                    parameters = new {
                        type = "object",
                        properties = new { name = new { type = "string" } },
                        required = new[] { "name" }
                    }
                }
            },
            new {
                type = "function",
                function = new {
                    name = "createUser",
                    description = "Create a new user profile.",
                    parameters = new {
                        type = "object",
                        properties = new {
                            firstName = new { type = "string" },
                            lastName = new { type = "string" },
                            email = new { type = "string" }
                        },
                        required = new[] { "firstName", "lastName", "email" }
                    }
                }
            },
            new {
                type = "function",
                function = new {
                    name = "deleteUser",
                    description = "Soft delete a user by id.",
                    parameters = new {
                        type = "object",
                        properties = new { id = new { type = "integer" } },
                        required = new[] { "id" }
                    }
                }
            },
            new {
              type = "function",
              function = new {
                name = "getUserByEmail",
                description = "Get a single user by exact email address.",
                parameters = new {
                  type = "object",
                  properties = new {
                    email = new { type = "string" }
                  },
                  required = new[] { "email" }
                }
              }
}
        };
    }

    private static bool IsUniqueEmailViolation(Exception ex)
    {
        // EF Core often wraps SqlException inside DbUpdateException
        // SQL Server unique constraint violation numbers: 2627 or 2601
        if (ex is Microsoft.EntityFrameworkCore.DbUpdateException dbEx && dbEx.InnerException != null)
            ex = dbEx.InnerException;

        if (ex is Microsoft.Data.SqlClient.SqlException sqlEx)
            return sqlEx.Number == 2627 || sqlEx.Number == 2601;

        return false;
    }
    private async Task<string> ExecuteToolAsync(string functionName, string argsJson)
    {
        using var doc = JsonDocument.Parse(argsJson);
        var root = doc.RootElement;

        switch (functionName)
        {
            case "searchUser":
                {
                    var name = root.GetProperty("name").GetString() ?? "";
                    var users = await _userService.SearchAsync(name);
                    //return JsonSerializer.Serialize(users);
                    return JsonSerializer.Serialize(new
                    {
                        ok = true,
                        count = users.Count,
                        users = users.Select(u => new { u.Id, fullName = $"{u.FirstName} {u.LastName}", u.Email, u.IsActive })
                    });
                }

            case "createUser":
                {
                    try
                    {
                        var first = root.GetProperty("firstName").GetString() ?? "";
                        var last = root.GetProperty("lastName").GetString() ?? "";
                        var email = root.GetProperty("email").GetString() ?? "";
                        var user = await _userService.CreateAsync(first, last, email);
                        //return JsonSerializer.Serialize(user);
                        return JsonSerializer.Serialize(new
                        {
                            ok = true,
                            userId = user.Id,
                            fullName = $"{user.FirstName} {user.LastName}",
                            user.Email
                        });
                    }
                    catch (Exception ex)
                    {
                        // Email already exists -> SQL unique constraint violation
                        if (IsUniqueEmailViolation(ex))
                        {
                            return JsonSerializer.Serialize(new
                            {
                                ok = false,
                                errorCode = "EMAIL_EXISTS",
                                message = "A user with this email already exists. Please use a different email."
                            });
                        }

                        return JsonSerializer.Serialize(new
                        {
                            ok = false,
                            errorCode = "SERVER_ERROR",
                            message = "Failed to create user due to an unexpected error."
                        });
                    }
                }

            case "deleteUser":
                {
                    var id = root.GetProperty("id").GetInt32();
                    var ok = await _userService.DeleteAsync(id);
                    //return JsonSerializer.Serialize(new { success = ok });
                    return JsonSerializer.Serialize(new { ok });
                }
            case "getUserByEmail":
                {
                    var email = root.GetProperty("email").GetString() ?? "";
                    var user = await _userService.GetByEmailAsync(email);

                    if (user == null)
                        return JsonSerializer.Serialize(new { ok = false, message = "User not found for email." });

                    return JsonSerializer.Serialize(new
                    {
                        ok = true,
                        user = new { user.Id, fullName = $"{user.FirstName} {user.LastName}", user.Email, user.IsActive }
                    });
                }

            default:
                return JsonSerializer.Serialize(new { error = $"Unknown tool '{functionName}'" });
        }
    }
}