# Material3.Avalonia
A Material Design 3 theme and control library for Avalonia desktop and Android applications.

> **Status:** Basically complete, but there may be bugs.  
> Most controls have been covered.

## Requirements
- **Avalonia:** 12.2.1+
- **Target frameworks:** `net10.0` and `net10.0-android36.0`
- **Android:** SDK 36 for building, Android 7.0 (API 24) or later for running

## Getting started

### Install from GitHub Packages

GitHub Packages requires authentication even when the package is public. Create a GitHub personal access token with the `read:packages` scope, then register the package source once:

```bash
dotnet nuget add source \
  --username YOUR_GITHUB_USERNAME \
  --password YOUR_GITHUB_TOKEN \
  --store-password-in-clear-text \
  --name github \
  https://nuget.pkg.github.com/jwcloverain/index.json
```

Add the package from the registered source:

```bash
dotnet add package Material3.Avalonia \
  --version VERSION \
  --source github
```

The repository publishes `Material3.Avalonia` when a `vMAJOR.MINOR.PATCH` tag is pushed. A release can also be started from the `Publish NuGet package` workflow with a manually entered version. The workflow uses `GITHUB_TOKEN` and the repository's `packages: write` permission.

### Use the theme on Android

Install `Material3.Avalonia` in the project that contains your `App.axaml` or other themed views. For a multi-project Avalonia app, this is usually the shared project referenced by both the desktop and Android hosts. The Android host uses `Avalonia.Android` for application startup.

Add `MaterialTheme` to `Application.Styles` in `App.axaml` using the example below. Use `Mode="System"` to follow the operating system's light or dark setting. The same XAML namespace, controls, and Material Symbols are available on both platforms.

Use `new SnackbarManager(rootGrid)` to show snackbars over an Avalonia page on either platform. Keep the manager for the page's lifetime and dispose it when the page is removed permanently. Open Material dialogs and modal bottom sheets respond to the Android Back action and the desktop Escape key.

To build the library from source, install the .NET `android` workload, Android SDK 36, and JDK 21.

### Publish for one platform

Set the runtime identifier on the application or select a target runtime in its publish profile. For Windows x64, publish to a fresh directory with

```bash
dotnet publish -c Release -r win-x64 --self-contained false
```

For a project with multiple target frameworks, pass the desktop framework as well, such as `-f net10.0`.

The .NET SDK selects the Windows x64 native libraries and places them beside the executable. A build without a runtime identifier can keep several platforms' libraries in a `runtimes` directory, even when `PlatformTarget` is set to `x64`.

### 1) Add the library to your app
### 2) Wire up styles and the theme (App.axaml)

Add the XML namespace for the theme type (adjust if you changed the CLR namespace):
```xaml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:theme="clr-namespace:Material3.Avalonia.Theme;assembly=Material3.Avalonia">
    <Application.Styles>
        <theme:MaterialTheme Mode="Light"
                             Variant="TonalSpot"
                             SourceColor="#6750A4"
                             Contrast="Standard"
                             MotionScheme="Standard"
                             SymbolStyle="Rounded"
                             SymbolWeight="400"
                             SymbolGrade="0"
                             SymbolIsFilled="False" />
    </Application.Styles>
</Application>
```

## Acknowledgements
Based on the [Material Design 3 guidelines](https://m3.material.io/) by Google.  
This is an **independent implementation** for Avalonia and is **not affiliated with or endorsed by Google**.

## License
This project is licensed under the [MIT License](LICENSE).

## Third-party assets
Embedded assets (e.g., fonts) are licensed by their respective owners under their own terms.
See [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)
and the files under third_party/ for details.
