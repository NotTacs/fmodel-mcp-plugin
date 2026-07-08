using System.ComponentModel;
using FModelMcpServer.Models;
using FModelMcpServer.Providers;
using ModelContextProtocol.Server;

namespace FModelMcpServer.Tools;

[McpServerToolType]
public static class InstanceTools
{
    [McpServerTool(Name = "list_instances")]
    [Description(
        "List every FModel-configured game archive/project (what FModel calls a game directory) found in " +
        "FModel's own settings file. Each entry is a candidate for set_active_instance. Live-streamed " +
        "instances (Fortnite [LIVE], VALORANT [LIVE]) are flagged via is_live=true because this server " +
        "cannot mount them (they require FModel's manifest-download flow).")]
    public static string ListInstances(SessionState session) => ToolResponse.Run(() =>
    {
        var settings = session.LoadUserSettings();
        var instances = settings.PerDirectory
            .Select(kv =>
            {
                var (id, config) = (kv.Key, kv.Value);
                return new InstanceSummary
                {
                    Id = id,
                    Name = config.GameName,
                    GamePath = config.GameDirectory,
                    EngineVersion = config.UeVersion.ToString(),
                    IsManual = config.IsManual,
                    HasAesKey = !string.IsNullOrWhiteSpace(config.AesKeys?.MainKey) || (config.AesKeys?.DynamicKeys.Count ?? 0) > 0,
                    IsLive = ProviderFactory.IsLiveTrigger(config.GameDirectory),
                    DirectoryExists = Directory.Exists(config.GameDirectory),
                };
            })
            .OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new
        {
            count = instances.Count,
            instances,
            activeInstanceId = session.ActiveInstanceId,
        };
    });

    [McpServerTool(Name = "set_active_instance")]
    [Description(
        "Mount the given FModel instance (by the id returned from list_instances, which is its configured " +
        "game directory path) and make it the active instance for search_packages/read_asset_json/" +
        "decompile_blueprint/export_mesh. Replaces any previously active instance. This can take a while " +
        "the first time for games with many/large archives.")]
    public static string SetActiveInstance(
        SessionState session,
        [Description("Instance id from list_instances (its GameDirectory path).")] string instance_id,
        [Description("Optional explicit path to a .usmap/.jmap mappings file, overriding auto-detection.")] string? mappings_path = null,
        [Description("Remount even if this instance is already active.")] bool force = false)
        => ToolResponse.Run(() => session.Activate(instance_id, mappings_path, force));

    [McpServerTool(Name = "get_active_instance")]
    [Description("Report which FModel instance (if any) is currently active/mounted, plus mount health details.")]
    public static string GetActiveInstance(SessionState session) => ToolResponse.Run(() =>
        session.GetActiveDetails() is { } details
            ? details
            : (object)new { active = false, message = "No instance active. Call list_instances then set_active_instance." });
}
