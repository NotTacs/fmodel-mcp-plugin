using CUE4Parse.FileProvider;
using CUE4Parse.FileProvider.Vfs;
using CUE4Parse.GameTypes.AshEchoes.FileProvider;
using CUE4Parse.GameTypes.HonorOfKings.FileProvider;
using CUE4Parse.UE4.Versions;
using CUE4Parse.Utils;
using FModelMcpServer.Models;

namespace FModelMcpServer.Providers;

/// <summary>
/// Reproduces the provider-selection switch in FModel's own
/// <c>FModel.ViewModels.CUE4ParseViewModel</c> constructor (the "default:" branch, i.e. local
/// directory-backed instances). This is the same logic FModel uses to pick a specialized
/// <see cref="DefaultFileProvider"/> subclass for a handful of games with non-standard archive
/// layouts, instead of re-implementing per-game parsing here.
///
/// TODO: FModel's real switch also has two "[LIVE]" branches (Fortnite/Valorant streamed from Epic's/
/// Riot's CDN via a `StreamedFileProvider`, driven by manifest downloads + FModel's own API endpoints).
/// Those pseudo-instances are intentionally NOT supported here - see InstanceTools.IsLiveInstance.
/// </summary>
public static class ProviderFactory
{
    public static AbstractVfsFileProvider Create(string gameDirectory, VersionContainer versionContainer)
    {
        var pathComparer = StringComparer.OrdinalIgnoreCase;

        // FModel derives the "project" folder name to special-case a few games with extra
        // loose-file/DLC directories that live outside the main pak folder.
        var project = gameDirectory
            .SubstringBeforeLast(gameDirectory.Contains("eFootball") ? "\\pak" : "\\Content")
            .SubstringAfterLast("\\");

        AbstractVfsFileProvider provider = project switch
        {
            "StateOfDecay2" => new DefaultFileProvider(new DirectoryInfo(gameDirectory),
            [
                new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "\\StateOfDecay2\\Saved\\Paks"),
                new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "\\StateOfDecay2\\Saved\\DisabledPaks")
            ], SearchOption.AllDirectories, versionContainer, pathComparer),

            "eFootball" => new DefaultFileProvider(new DirectoryInfo(gameDirectory),
            [
                new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData) + "\\KONAMI\\eFootball\\ST\\Download")
            ], SearchOption.AllDirectories, versionContainer, pathComparer),

            "DeadByDaylight" => new DefaultFileProvider(new DirectoryInfo(gameDirectory),
            [
                new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "\\DeadByDaylight\\Saved\\PersistentDownloadDir\\DynamicContent")
            ], SearchOption.AllDirectories, versionContainer, pathComparer),

            _ when versionContainer.Game is EGame.GAME_AshEchoes =>
                new AEDefaultFileProvider(gameDirectory, SearchOption.AllDirectories, versionContainer, pathComparer),

            _ when versionContainer.Game is EGame.GAME_BlackStigma =>
                new DefaultFileProvider(gameDirectory, SearchOption.AllDirectories, versionContainer, StringComparer.Ordinal),

            _ when versionContainer.Game is EGame.GAME_HonorofKingsWorld =>
                new HoKWDefaultFileProvider(gameDirectory, SearchOption.AllDirectories, versionContainer, pathComparer),

            _ => new DefaultFileProvider(gameDirectory, SearchOption.AllDirectories, versionContainer, pathComparer)
        };

        return provider;
    }

    // Matches FModel.Constants._FN_LIVE_TRIGGER / ._VAL_LIVE_TRIGGER (FModel/Constants.cs).
    public static bool IsLiveTrigger(string gameDirectory) =>
        gameDirectory is "fortnite-live.manifest" or "valorant-live.manifest" || gameDirectory.Contains("[LIVE]");

    /// <summary>Raised when construction/mount fails for reasons a caller can act on.</summary>
    public static void ValidateDirectory(string gameDirectory)
    {
        if (IsLiveTrigger(gameDirectory))
        {
            throw new FModelToolException(
                "LIVE_INSTANCE_UNSUPPORTED",
                "This instance streams assets live from Epic/Riot's CDN via FModel's manifest-download " +
                "flow, which this headless server does not reproduce. Pick a locally-installed instance instead.",
                new { gameDirectory });
        }

        if (!Directory.Exists(gameDirectory))
        {
            throw new FModelToolException(
                "GAME_DIRECTORY_NOT_FOUND",
                $"Configured game directory does not exist on disk: {gameDirectory}",
                new { gameDirectory });
        }
    }
}
