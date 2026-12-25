using System;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using KamiToolKit.Internal;
using KamiToolKit.UI.Overlays.UiOverlay;

namespace KamiToolKit.Core.Extensions;

/// <summary>
/// Extensions for <see cref="INativeOverlayProvider"/> to add async add and remove
/// </summary>
public static class NativeOverlayProviderExtensions {
    extension(INativeOverlayProvider overlayProvider) {

        /// <summary>
        /// Adds a node to the overlay provider,
        /// awaiting the next frame and early returning if provided node is null.
        /// </summary>
        public async Task AddNodeAsync(OverlayNode? overlayNode, int depthLayer) {
            if (overlayNode is null) return;

            await IFramework.Get().Run(() => {
                overlayProvider.AddNode(overlayNode, depthLayer);
            });
        }

        /// <summary>
        /// Adds a node via a factory method to the overlay provider,
        /// awaits operation on main thread on the next frame.
        /// </summary>
        public async Task AddNodeAsync(Func<OverlayNode> nodeFactory, int depthLayer) {
            await IFramework.Get().Run(() => {
                overlayProvider.AddNode(nodeFactory(), depthLayer);
            });
        }

        /// <summary>
        /// Removes and disposes the overlay node from the provider,
        /// awaiting the next frame and early returning if provided node is null.
        /// </summary>
        public async Task DisposeNodeAsync(OverlayNode? overlayNode, int depthLayer) {
            if (overlayNode is null) return;

            await IFramework.Get().Run(() => {
                overlayProvider.RemoveNode(overlayNode, depthLayer);
                overlayNode.Dispose();
            });
        }
    }
}
