using CUE4Parse.FileProvider.Vfs;
using CUE4Parse.UE4.Objects.Core.Serialization;
using CUE4Parse.UE4.Versions;
using FModelMcpServer.Configuration;
using FModelMcpServer.Models;
using FModelMcpServer.Providers;
using Microsoft.Extensions.Logging;

namespace FModelMcpServer;

/// <summary>
/// Holds the single "active instance" for this server process - one mounted CUE4Parse provider at a
/// time, matching the ask ("in memory, simple cache"). Registered as a DI singleton so every tool
/// invocation (each a separate MCP call) sees the same state for the life of the server process.
/// </summary>
public sealed class SessionState
{
    private readonly FModelSettingsReader _settingsReader;
    private readonly ILogger<SessionState> _logger;
    private readonly object _gate = new();

    public AbstractVfsFileProvider? Provider { get; private set; }
    public string? ActiveInstanceId { get; private set; }
    public FModelDirectorySettingsDto? ActiveConfig { get; private set; }
    public string? MappingsPathUsed { get; private set; }
    public string OutputDirectory { get; private set; }
    public string ModelDirectory { get; private set; }
    public bool ShowDecompileOptionEnabled { get; private set; }

    public SessionState(FModelSettingsReader settingsReader, ILogger<SessionState> logger)
    {
        _settingsReader = settingsReader;
        _logger = logger;
        OutputDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "FModel", "Output");
        ModelDirectory = Path.Combine(OutputDirectory, "Exports");
    }

    public FModelUserSettingsDto LoadUserSettings() => _settingsReader.Read();

    public InstanceSummary Activate(string instanceId, string? mappingsPathOverride, bool force)
    {
        lock (_gate)
        {
            var settings = LoadUserSettings();
            if (!settings.PerDirectory.TryGetValue(instanceId, out var config))
            {
                throw new FModelToolException(
                    "INSTANCE_NOT_FOUND",
                    $"No configured FModel instance with id '{instanceId}'. Call list_instances to see valid ids.",
                    new { instanceId });
            }

            if (!force && ActiveInstanceId == instanceId && Provider is not null)
            {
                // Already active - avoid the (potentially slow) remount.
                return ToSummary(instanceId, config);
            }

            ProviderFactory.ValidateDirectory(config.GameDirectory);

            var versionContainer = new VersionContainer(
                game: config.UeVersion,
                platform: config.TexturePlatform,
                customVersions: new FCustomVersionContainer(config.Versioning?.CustomVersions ?? new List<FCustomVersion>()),
                optionOverrides: config.Versioning?.Options,
                mapStructTypesOverrides: config.Versioning?.MapStructTypes);

            AbstractVfsFileProvider provider;
            try
            {
                provider = ProviderFactory.Create(config.GameDirectory, versionContainer);
                provider.ReadScriptData = settings.ReadScriptData;
                provider.ReadShaderMaps = settings.ReadShaderMaps;
                provider.ReadNaniteData = true;
                provider.Initialize();
            }
            catch (FModelToolException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new FModelToolException(
                    "PROVIDER_INIT_FAILED",
                    $"Failed to initialize the file provider for '{config.GameName}': {ex.Message}",
                    new { instanceId, config.GameDirectory });
            }

            try
            {
                provider.SubmitKeys(AesKeyBuilder.Build(config.AesKeys));
                provider.PostMount();
            }
            catch (Exception ex)
            {
                var real = ex is AggregateException agg ? agg.Flatten().InnerException ?? ex : ex;
                _logger.LogError(real, "Failed to mount archives for {InstanceId} ({GameName})", instanceId, config.GameName);
                throw new FModelToolException(
                    "PROVIDER_MOUNT_FAILED",
                    $"Failed to mount archives for '{config.GameName}': {real.Message}. This usually means the " +
                    "configured AES key is wrong, missing, or the game shipped an engine version FModel doesn't " +
                    "have mapped yet.",
                    new { instanceId });
            }

            var mappingsPath = mappingsPathOverride ?? MappingsLocator.TryFindCached(settings.OutputDirectory);
            if (!string.IsNullOrEmpty(mappingsPath) && File.Exists(mappingsPath))
            {
                try
                {
                    provider.MappingsContainer = MappingsLocator.Load(mappingsPath);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to load mappings from {Path}, continuing without them", mappingsPath);
                    mappingsPath = null;
                }
            }
            else
            {
                mappingsPath = null;
            }

            // Mirrors FModel's ClearProvider(): release the previous instance's archives before swapping.
            Provider?.UnloadNonStreamedVfs();

            Provider = provider;
            ActiveInstanceId = instanceId;
            ActiveConfig = config;
            MappingsPathUsed = mappingsPath;
            ShowDecompileOptionEnabled = settings.ShowDecompileOption;
            if (!string.IsNullOrWhiteSpace(settings.OutputDirectory))
                OutputDirectory = settings.OutputDirectory;
            ModelDirectory = !string.IsNullOrWhiteSpace(settings.ModelDirectory)
                ? settings.ModelDirectory
                : Path.Combine(OutputDirectory, "Exports");

            _logger.LogInformation(
                "Activated instance {InstanceId} ({GameName}) - {FileCount} files, mappings: {Mappings}",
                instanceId, config.GameName, provider.Files.Count, mappingsPath ?? "none");

            return ToSummary(instanceId, config);
        }
    }

    public AbstractVfsFileProvider RequireProvider()
    {
        lock (_gate)
        {
            return Provider ?? throw new FModelToolException(
                "NO_ACTIVE_INSTANCE",
                "No FModel instance is active yet. Call list_instances then set_active_instance first.");
        }
    }

    public (string instanceId, FModelDirectorySettingsDto config) RequireActiveConfig()
    {
        lock (_gate)
        {
            if (Provider is null || ActiveInstanceId is null || ActiveConfig is null)
            {
                throw new FModelToolException(
                    "NO_ACTIVE_INSTANCE",
                    "No FModel instance is active yet. Call list_instances then set_active_instance first.");
            }

            return (ActiveInstanceId, ActiveConfig);
        }
    }

    public ActiveInstanceDetails? GetActiveDetails()
    {
        lock (_gate)
        {
            if (Provider is null || ActiveInstanceId is null || ActiveConfig is null) return null;

            return new ActiveInstanceDetails
            {
                Id = ActiveInstanceId,
                Name = ActiveConfig.GameName,
                GamePath = ActiveConfig.GameDirectory,
                EngineVersion = ActiveConfig.UeVersion.ToString(),
                MountedArchiveCount = Provider.MountedVfs.Count,
                TotalArchiveCount = Provider.MountedVfs.Count + Provider.UnloadedVfs.Count,
                SubmittedAesKeyCount = Provider.Keys.Count,
                RequiredAesKeyCount = Provider.RequiredKeys.Count,
                FileCount = Provider.Files.Count,
                MappingsPath = MappingsPathUsed,
                HasMappings = Provider.MappingsContainer is not null,
            };
        }
    }

    private static InstanceSummary ToSummary(string instanceId, FModelDirectorySettingsDto config) => new()
    {
        Id = instanceId,
        Name = config.GameName,
        GamePath = config.GameDirectory,
        EngineVersion = config.UeVersion.ToString(),
        IsManual = config.IsManual,
        HasAesKey = !string.IsNullOrWhiteSpace(config.AesKeys?.MainKey) || (config.AesKeys?.DynamicKeys.Count ?? 0) > 0,
        IsLive = ProviderFactory.IsLiveTrigger(config.GameDirectory),
        DirectoryExists = Directory.Exists(config.GameDirectory),
    };
}
