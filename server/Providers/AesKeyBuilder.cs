using CUE4Parse.Encryption.Aes;
using CUE4Parse.UE4.Objects.Core.Misc;
using FModelMcpServer.Configuration;

namespace FModelMcpServer.Providers;

/// <summary>
/// Reproduces FModel.ViewModels.ApplicationViewModel.UpdateProvider's key conversion: the main key is
/// submitted under the zero GUID, dynamic keys under their own GUID, and anything the wrong length
/// (not a 64 hex-char + "0x" key) is treated as absent rather than crashing the mount.
/// </summary>
public static class AesKeyBuilder
{
    private const string Zero64Char = "0x0000000000000000000000000000000000000000000000000000000000000000";

    public static IEnumerable<KeyValuePair<FGuid, FAesKey>> Build(FModelAesResponseDto? aes)
    {
        if (aes is null) yield break;

        if (!string.IsNullOrWhiteSpace(aes.MainKey))
        {
            var key = aes.MainKey.Trim();
            if (key.Length != 66) key = Zero64Char;
            yield return new KeyValuePair<FGuid, FAesKey>(new FGuid(), new FAesKey(key));
        }

        // FModel persists DynamicKeys as null (not an empty array) for manually-added games with only
        // a main key (see FModel/Settings/DirectorySettings.cs Default(): `DynamicKeys = null`).
        foreach (var dynamicKey in aes.DynamicKeys ?? [])
        {
            if (string.IsNullOrWhiteSpace(dynamicKey.Guid) || string.IsNullOrWhiteSpace(dynamicKey.Key))
                continue;

            var key = dynamicKey.Key.Trim();
            if (key.Length != 66) continue;

            yield return new KeyValuePair<FGuid, FAesKey>(new FGuid(dynamicKey.Guid), new FAesKey(key));
        }
    }
}
