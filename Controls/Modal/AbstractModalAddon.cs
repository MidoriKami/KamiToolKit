using System;
using System.Threading;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Primitives;

namespace KamiToolKit.Controls.Modal;

/// <summary>
/// Abstract class representing a temporary modal window that returns a result.
/// </summary>
/// <typeparam name="TResult">The type of result returned when the modal is confirmed.</typeparam>
public abstract class AbstractModalAddon<TResult> : NativeAddon where TResult : class {

    private TaskCompletionSource<TResult?>? asyncCompletionSource;

    /// <summary>
    /// Creates and shows a modal addon of the specified derived type.
    /// </summary>
    /// <remarks>
    /// This call can safely be awaited from the main thread.
    /// However, after awaiting this call you will no longer be on the main thread.
    /// </remarks>
    /// <typeparam name="TAddon">The concrete modal addon type to create.</typeparam>
    /// <param name="cancellationToken">Token used to cancel the modal operation.</param>
    /// <returns>The confirmed result, or <see langword="null"/> if the user cancels or closes the addon.</returns>
    public static Task<TResult?> ShowAsync<TAddon>(CancellationToken cancellationToken = default) where TAddon : AbstractModalAddon<TResult>, new()
        => new TAddon().ShowModalAsync(cancellationToken);

    /// <summary>
    /// Token used to cancel this modal and any nested modal operations.
    /// </summary>
    protected CancellationToken ModalCancellationToken { get; private set; }

    /// <summary>
    /// Completes the modal with a result and closes it.
    /// </summary>
    /// <param name="result">The confirmed result, or <see langword="null"/> if canceled.</param>
    protected void Complete(TResult? result) {
        asyncCompletionSource?.TrySetResult(result);
        Close();
    }

    /// <inheritdoc />
    protected override unsafe void OnFinalize(AtkUnitBase* addon) {
        asyncCompletionSource?.TrySetResult(null);
        asyncCompletionSource = null;

        base.OnFinalize(addon);
    }

    /// <summary>
    /// Opens this modal addon and asynchronously waits for it to complete.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the modal operation.</param>
    /// <returns>The confirmed result, or <see langword="null"/> if the user cancels or closes the addon.</returns>
    protected async Task<TResult?> ShowModalAsync(CancellationToken cancellationToken = default) {
        asyncCompletionSource = asyncCompletionSource is null
                                    ? new TaskCompletionSource<TResult?>(TaskCreationOptions.RunContinuationsAsynchronously)
                                    : throw new InvalidOperationException($"This modal addon '{GetType().Name}' is already being shown.");

        ModalCancellationToken = cancellationToken;

        try {
            cancellationToken.ThrowIfCancellationRequested();
            await OpenAsync();
            return await asyncCompletionSource.Task.WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
            return null;
        }
        finally {
            asyncCompletionSource = null;

            // Intentionally pass CancellationToken.None, we don't want disposal to be canceled.
            await Task.Run(async () => await DisposeAsync(), CancellationToken.None).ConfigureAwait(false);
        }
    }
}
