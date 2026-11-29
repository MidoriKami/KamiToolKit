# KamiToolKit

C# library wrapping Final Fantasy XIV's native UI (`AddonToolKit`) for Dalamud plugins.

## Overview

KamiToolKit provides an easy-to-use API for generating ui elements that are baked into the games ui systems directly, and behave as any other native windows would.

## Getting Started

The recommended way to use this API is via [NuGet](https://www.nuget.org/packages/KamiToolKit)

Alternatively if you are intending to contribute to this API, adding KamiToolKit as a submodule allows you to easily PR changes.

## Initializing the API

KTK needs access to your plugins `IDalamudPluginInterface` to wire up services and logging, so to provide this and initialize the service
you are expected to call `KamiToolKitLibrary.InitializeAsync({IDalamudPluginInterface reference}, {subtitle});`

It is recommended to provide your plugins name as the subtitle argument to identify your custom NativeAddons (windows) as being from your plugin.

In your plugins dispose you are expected to invoke `KamiToolKitLibrary.DisposeAsync()`, this will safely unwire any leaked addons (windows), nodes, or event listeners.

It is recommended to use these function in tandem with IAsyncDalamudPlugin's InitializeAsync and DisposeAsync methods, but you can safely discard their task results if you're not in async.

This is not recommended and can potentially cause reloading problems as by the time your plugin reloads, not all the original native assets will have been released yet.
