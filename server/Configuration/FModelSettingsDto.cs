using CUE4Parse.UE4.Assets.Exports.Texture;
using CUE4Parse.UE4.Objects.Core.Serialization;
using CUE4Parse.UE4.Versions;
using Newtonsoft.Json;

namespace FModelMcpServer.Configuration;

/// <summary>
/// Mirrors <c>FModel.ViewModels.ApiEndpoints.Models.DynamicKey</c>. Field names/casing must match
/// FModel's real AppSettings.json exactly - those properties carry explicit [JsonProperty] overrides
/// in FModel's own source (see FModel/ViewModels/ApiEndpoints/Models/AesResponse.cs).
/// </summary>
public sealed class FModelDynamicKeyDto
{
    [JsonProperty("name")] public string Name { get; set; } = "";
    [JsonProperty("guid")] public string Guid { get; set; } = "";
    [JsonProperty("key")] public string Key { get; set; } = "";
}

/// <summary>Mirrors <c>FModel.ViewModels.ApiEndpoints.Models.AesResponse</c>.</summary>
public sealed class FModelAesResponseDto
{
    [JsonProperty("mainKey")] public string MainKey { get; set; } = "";
    [JsonProperty("dynamicKeys")] public List<FModelDynamicKeyDto> DynamicKeys { get; set; } = new();
}

/// <summary>Mirrors <c>FModel.Settings.VersioningSettings</c> (plain PascalCase, no overrides in FModel).</summary>
public sealed class FModelVersioningDto
{
    public List<FCustomVersion>? CustomVersions { get; set; }
    public Dictionary<string, bool>? Options { get; set; }
    public Dictionary<string, KeyValuePair<string, string>>? MapStructTypes { get; set; }
}

/// <summary>
/// Mirrors <c>FModel.Settings.DirectorySettings</c> - this is FModel's own "instance" abstraction:
/// one entry per configured game directory, keyed by GameDirectory in UserSettings.PerDirectory.
/// </summary>
public sealed class FModelDirectorySettingsDto
{
    public string GameName { get; set; } = "";
    public string GameDirectory { get; set; } = "";
    public bool IsManual { get; set; }
    public EGame UeVersion { get; set; } = EGame.GAME_UE4_LATEST;
    public ETexturePlatform TexturePlatform { get; set; } = ETexturePlatform.DesktopMobile;
    public FModelVersioningDto? Versioning { get; set; }
    public FModelAesResponseDto? AesKeys { get; set; }
}

/// <summary>
/// Mirrors the root of <c>FModel.Settings.UserSettings</c> - i.e. the real
/// %AppData%\FModel\AppSettings.json (or AppSettings_Debug.json) file FModel itself reads/writes.
/// We only declare the fields this server actually needs.
/// </summary>
public sealed class FModelUserSettingsDto
{
    public Dictionary<string, FModelDirectorySettingsDto> PerDirectory { get; set; } = new();
    public string OutputDirectory { get; set; } = "";
    public string ModelDirectory { get; set; } = "";
    public string GameDirectory { get; set; } = "";
    public bool ShowDecompileOption { get; set; }
    public bool ReadScriptData { get; set; }
    public bool ReadShaderMaps { get; set; }
}
