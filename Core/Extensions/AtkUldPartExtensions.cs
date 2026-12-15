using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Graphics.Kernel;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Internal.Classes;
using Lumina.Data.Files;

namespace KamiToolKit.Core.Extensions;

/// <summary>
/// Extension methods for AtkUldParts and their contained Assets/Textures.
/// </summary>
public static unsafe class AtkUldPartExtensions {
    extension(ref AtkUldPart part) {

        /// <summary>
        /// Gets if the texture is not null and ready.
        /// </summary>
        public bool IsTextureReady {
            get {
                if (part.UldAsset is null) return false;
                if (part.UldAsset->AtkTexture.Resource is null) return false;
                if (part.UldAsset->AtkTexture.Resource->TexFileResourceHandle is null) return false;

                return part.UldAsset is not null && part.UldAsset->AtkTexture.IsTextureReady();
            }
        }

        /// <summary>
        /// Gets the size of the loaded texture, or <see cref="Vector2.Zero"/> if null or not ready.
        /// </summary>
        public Vector2 LoadedTextureSize
            => part.GetActualTextureSize();

        /// <summary>
        /// Gets the texture path of the loaded texture, or <see cref="string.Empty"/> if null or not ready.
        /// </summary>
        public string LoadedPath
            => part.GetLoadedPath();

        /// <summary>
        /// Load the texture from the given path.
        /// </summary>
        /// <remarks>
        /// Omit '_hr1' from provided paths as they will be stripped.
        /// The game's own texture loading system will load the appropriate texture resolution according to the current in-game settings.
        /// Additionally, ensure that you are not loading textures before login, as that will lock the loaded texture's themes to the game's default theme texture,
        /// even in places where native uses the texture.
        /// </remarks>
        /// <param name="path"></param>
        /// <param name="resolveTheme"></param>
        public void LoadTexture(string path, bool resolveTheme = true) {
            try {
                if (part.UldAsset is null) return;

                part.TryUnloadTexture();

                // Check for empty path after unloading, as setting empty
                // path may indicate intention to unload the texture.
                if (path is "") return;

                var texturePath = path.Replace("_hr1", string.Empty);

                var themedPath = texturePath.Replace("uld", GetThemePathModifier());
                if (FileExists(themedPath) && resolveTheme) {
                    texturePath = themedPath;
                }

                if (FileExists(texturePath)) {
                    part.UldAsset->AtkTexture.LoadTextureWithDefaultVersion(texturePath);
                }
            }
            catch (Exception e) {
                IPluginLog.Get().Error(e, "Error in AtkUldPartExtensions LoadTexture");
            }
        }

        /// <summary>
        /// Loads a texture based on an iconId.
        /// </summary>
        /// <remarks>
        /// This will attempt to find which icon sub folder the iconId actually lives in.
        /// </remarks>
        public void LoadIcon(uint iconId)
            => part.UldAsset->AtkTexture.LoadIconTexture(iconId, GetIconSubFolder(iconId));

        /// <summary>
        /// Load a texture from a Texture* directly.
        /// </summary>
        /// <remarks>
        /// <em>Warning, calling this multiple times on the same part may corrupt the game state.</em>
        /// Additionally unloading this part with a Texture* set may attempt to release the texture that wasn't owned in the first place.
        /// Undefined behavior may result.
        /// </remarks>
        /// <param name="texture">Texture to load.</param>
        public void LoadTexture(Texture* texture) {
            if (part.UldAsset is null) return;

            part.TryUnloadTexture();
            part.UldAsset->AtkTexture.KernelTexture = texture;
            part.UldAsset->AtkTexture.TextureType = TextureType.KernelTexture;
        }

        /// <summary>
        /// Loads texture from a IDalamudTextureWrap.
        /// </summary>
        /// <remarks>
        /// The texture wrap must remain valid for the lifetime of this node.
        /// </remarks>
        /// <param name="textureWrap">Texture wrap to load.</param>
        public void LoadTexture(IDalamudTextureWrap textureWrap) {
            var texturePointer = (Texture*)ITextureProvider.Get().ConvertToKernelTexture(textureWrap, true);
            if (texturePointer is null) return;

            part.LoadTexture(texturePointer);
        }

        /// <summary>
        /// Loads a single part from a specified uld via part-set and part-id params.
        /// </summary>
        public bool TryLoadFromUld(string uldPath, uint partId, uint partSet, bool resolveTheme = true) {
            if (!uldPath.EndsWith(".uld", StringComparison.OrdinalIgnoreCase)) return false;
            if (IDataManager.Get().GetFile<UldFile>(uldPath) is not { } loadedUld) return false;
            if (partSet >= loadedUld.Parts.Length) return false;

            var parts = loadedUld.Parts[partSet].Parts;
            if (parts is null) return false;
            if (partId >= parts.Length) return false;

            var sourcePart = parts[partId];
            var asset = loadedUld.AssetData.FirstOrDefault(entry => entry.Id == sourcePart.TextureId);
            var path = asset.Path.AsSpan().TrimEnd('\0');
            if (path.IsEmpty) return false;

            part.U = sourcePart.U;
            part.V = sourcePart.V;
            part.Width = sourcePart.W;
            part.Height = sourcePart.H;

            var shouldResolveTheme = resolveTheme && loadedUld.WidgetData.AssetsHaveThemeSupport && asset.ThemeSupportBitmask is not 0;
            part.LoadTexture(path.ToString(), shouldResolveTheme);
            return true;
        }

        private string GetLoadedPath() {
            if (part.UldAsset is null) return string.Empty;
            if (part.UldAsset->AtkTexture.Resource is null) return string.Empty;
            if (part.UldAsset->AtkTexture.Resource->TexFileResourceHandle is null) return string.Empty;

            return part.UldAsset->AtkTexture.Resource->TexFileResourceHandle->FileName.ToString();
        }

        private void TryUnloadTexture() {
            if (part.UldAsset is null) return;
            if (!part.UldAsset->AtkTexture.IsTextureReady()) return;
            if (part.UldAsset->AtkTexture.TextureType is 0) return;
            if (part.UldAsset->AtkTexture.KernelTexture is null) return;

            part.UldAsset->AtkTexture.ReleaseTexture();
            part.UldAsset->AtkTexture.KernelTexture = null;
            part.UldAsset->AtkTexture.TextureType = 0;
        }

        private Vector2 GetActualTextureSize() {
            if (part.UldAsset is null) return Vector2.Zero;
            if (!part.UldAsset->AtkTexture.IsTextureReady()) return Vector2.Zero;
            if (part.UldAsset->AtkTexture.TextureType is 0) return Vector2.Zero;
            if (part.UldAsset->AtkTexture.KernelTexture is null) return Vector2.Zero;

            var width = part.UldAsset->AtkTexture.GetTextureWidth();
            var height = part.UldAsset->AtkTexture.GetTextureHeight();
            return new Vector2(width, height);
        }
    }

    private static IconSubFolder GetIconSubFolder(uint iconId) {
        var textureManager = AtkStage.Instance()->AtkTextureResourceManager;
        Span<byte> buffer = stackalloc byte[0x100];
        buffer.Clear();
        var bytePointer = (byte*)Unsafe.AsPointer(ref buffer[0]);

        var textureScale = textureManager->DefaultTextureScale;
        var targetFolder = (IconSubFolder)textureManager->IconLanguage;

        // Try to resolve the path using the current language
        AtkTexture.GetIconPath(bytePointer, iconId, textureScale, targetFolder);
        var pathResult = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(bytePointer).String;

        // If the resolved path doesn't exist, re-process with default folder
        return FileExists(pathResult) ? targetFolder : IconSubFolder.None;
    }

    private static string GetThemePathModifier() => AtkStage.Instance()->AtkUIColorHolder->ActiveColorThemeType switch {
        not 0 => $"uld/img{AtkStage.Instance()->AtkUIColorHolder->ActiveColorThemeType:00}",
        _ => "uld",
    };

    private static readonly ConcurrentDictionary<string, bool> FileExistsCache = [];

    private static bool FileExists(string path) =>
        FileExistsCache.GetOrAdd(path, static newPath => IDataManager.Get().FileExists(newPath));
}
