namespace FModelMcpServer.Models;

/// <summary>
/// Thrown by tool implementations to signal a structured, user-actionable error. Every MCP tool in this
/// server catches this (see <see cref="Tools.ToolResponse"/>) and turns it into a JSON error payload
/// instead of an unstructured exception, so Claude always gets { error: { code, message, details } }
/// back and can explain the problem/next step to the user.
/// </summary>
public sealed class FModelToolException : Exception
{
    public string Code { get; }
    public object? Details { get; }

    public FModelToolException(string code, string message, object? details = null) : base(message)
    {
        Code = code;
        Details = details;
    }
}
