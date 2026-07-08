using FModelMcpServer.Models;
using Newtonsoft.Json;

namespace FModelMcpServer.Configuration;

/// <summary>
/// Reads FModel's own persisted settings file instead of re-implementing instance/config discovery.
/// FModel writes this via <c>FModel.Settings.UserSettings.Save()</c> to:
///   %AppData%\FModel\AppSettings.json      (Release builds)
///   %AppData%\FModel\AppSettings_Debug.json (Debug builds)
/// </summary>
public sealed class FModelSettingsReader
{
    private static readonly string AppDataDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FModel");

    private static readonly string ReleasePath = Path.Combine(AppDataDir, "AppSettings.json");
    private static readonly string DebugPath = Path.Combine(AppDataDir, "AppSettings_Debug.json");

    public string ResolveSettingsPath()
    {
        if (File.Exists(ReleasePath)) return ReleasePath;
        if (File.Exists(DebugPath)) return DebugPath;

        throw new FModelToolException(
            "FMODEL_SETTINGS_NOT_FOUND",
            "Could not find FModel's settings file. Launch FModel at least once and add/select a game so it " +
            "persists its configuration, then retry.",
            new { checkedPaths = new[] { ReleasePath, DebugPath } });
    }

    public FModelUserSettingsDto Read()
    {
        var path = ResolveSettingsPath();
        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new FModelToolException(
                "FMODEL_SETTINGS_UNREADABLE",
                $"Found FModel's settings file but could not read it: {ex.Message}. " +
                "FModel may currently have it locked - close FModel and retry.",
                new { path });
        }

        FModelUserSettingsDto? settings;
        try
        {
            settings = JsonConvert.DeserializeObject<FModelUserSettingsDto>(json);
        }
        catch (JsonException ex)
        {
            throw new FModelToolException(
                "FMODEL_SETTINGS_INVALID",
                $"FModel's settings file is not valid JSON: {ex.Message}",
                new { path });
        }

        if (settings is null)
        {
            throw new FModelToolException(
                "FMODEL_SETTINGS_INVALID",
                "FModel's settings file parsed to nothing unexpected.",
                new { path });
        }

        return settings;
    }
}
