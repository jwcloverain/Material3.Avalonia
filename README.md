# Material3.Avalonia
A modern Material Design 3 theme library for Avalonia applications.

> **Status:** Work in progress / early preview.  
> Controls coverage is still limited; the M3 theming foundation is mostly in place.

## Requirements
- **Avalonia:** 12.1.2+
- **Target Framework:** .NET 8.0 or .NET 10.0

Progress on implemented controls is tracked in [issue #1](https://github.com/klorman/Material3.Avalonia/issues/1).

## Getting started

### Install from GitHub Packages

GitHub Packages requires authentication even when the package is public. Create a GitHub personal access token with the `read:packages` scope, then register the package source once:

```bash
dotnet nuget add source \
  --username YOUR_GITHUB_USERNAME \
  --password YOUR_GITHUB_TOKEN \
  --store-password-in-clear-text \
  --name github \
  https://nuget.pkg.github.com/klorman/index.json
```

Add the package from the registered source:

```bash
dotnet add package Material3.Avalonia \
  --version VERSION \
  --source github
```

The repository publishes a package when a `vMAJOR.MINOR.PATCH` tag is pushed. A release can also be started from the `Publish NuGet package` workflow with a manually entered version. The workflow uses `GITHUB_TOKEN` and the repository's `packages: write` permission.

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
