using CUE4Parse.FileProvider.Objects;
using CUE4Parse.FileProvider.Vfs;
using FModelMcpServer.Models;

namespace FModelMcpServer.Providers;

/// <summary>Shared "find this package or fail clearly" logic used by every asset-level tool.</summary>
public static class AssetResolver
{
    public static GameFile Resolve(AbstractVfsFileProvider provider, string packagePath)
    {
        if (provider.TryGetGameFile(packagePath, out var file))
            return file;

        throw new FModelToolException(
            "PACKAGE_NOT_FOUND",
            $"No package found at path '{packagePath}' in the active instance. Use search_packages to find " +
            "the exact package_path first.",
            new { packagePath });
    }
}
