# KamiToolKit

C# library wrapping Final Fantasy XIV's native UI (`AddonToolKit`) for Dalamud plugins.

## Overview

KamiToolKit provides an easy-to-use API for generating ui elements that are baked into the games ui systems directly, and behave as any other native windows would.

## Getting Started

The recommended way to use this API is via [NuGet](https://www.nuget.org/packages/KamiToolKit)

Alternatively if you are intending to contribute to this API, adding KamiToolKit as a submodule allows you to easily PR changes.

## Initialize and dispose KamiToolKit

Initialize KamiToolKit before using any of its features. Pass your plugin's `IDalamudPluginInterface` so the library can configure its services and logging. The optional subtitle is used to identify native windows created by your plugin; providing your plugin's name is recommended.

Call `InitializeAsync` from your plugin's `IAsyncDalamudPlugin.LoadAsync` method, and await it:

```csharp
await KamiToolKitLibrary.InitializeAsync(PluginInterface, "MyPlugin");
```

When your plugin is disposed, await `KamiToolKitLibrary.DisposeAsync()` to release KamiToolKit resources, including any remaining addons, nodes, and event listeners:

```csharp
await KamiToolKitLibrary.DisposeAsync();
```

Using these methods from `IAsyncDalamudPlugin.LoadAsync` and `IAsyncDalamudPlugin.DisposeAsync` is recommended. Awaiting initialization and disposal ensures cleanup completes before the plugin is reloaded, avoiding native resources being left behind.

If your plugin must dispose KamiToolKit from a synchronous context, `KamiToolKitLibrary.Dispose()` is also available. It must be called on the game's main thread; calls from other threads are rejected. Unlike `DisposeAsync()`, it does not wait for native addons to finish closing, so prefer the async method when possible.

Do not use `Task.Run` to invoke these methods. They coordinate with Dalamud and the game framework; call and await them directly from the plugin lifecycle methods.
