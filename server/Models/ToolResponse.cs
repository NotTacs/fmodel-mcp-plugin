using Newtonsoft.Json;

namespace FModelMcpServer.Models;

/// <summary>
/// Every MCP tool method in this server funnels its result through <see cref="Run"/> so the shape
/// returned to Claude is consistent: either the tool's own result object, or a structured
/// { "error": { "code", "message", "details" } } object - never a raw stack trace.
/// </summary>
public static class ToolResponse
{
    private static readonly JsonSerializerSettings SerializerSettings = new()
    {
        Formatting = Formatting.Indented,
        NullValueHandling = NullValueHandling.Ignore,
    };

    public static string Run(Func<object> action)
    {
        try
        {
            return JsonConvert.SerializeObject(action(), SerializerSettings);
        }
        catch (FModelToolException ex)
        {
            return JsonConvert.SerializeObject(new
            {
                error = new { code = ex.Code, message = ex.Message, details = ex.Details }
            }, SerializerSettings);
        }
        catch (Exception ex)
        {
            return JsonConvert.SerializeObject(new
            {
                error = new
                {
                    code = "UNEXPECTED_ERROR",
                    message = ex.Message,
                    details = new { type = ex.GetType().FullName }
                }
            }, SerializerSettings);
        }
    }
}
