[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Metadata.FileMetadata?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Metadata.FileMetadata?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.FileMetadata/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Metadata.FileMetadata/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.FileMetadata/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Metadata.FileMetadata/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.FileMetadata/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# File Metadata

Tags, comments and star ratings assigned through the operating system usually live next to the file, not inside it. This plugin reads them while your library is local: Explorer keywords, comments and ratings on [Windows](https://learn.microsoft.com/en-us/windows/win32/properties/windows-properties-system), XDG tags and comments on Linux, Finder tags and comments on macOS. The values join your catalog entries as ordinary properties, so tags you typed into your file manager stay searchable in SkyCD. The plugin only reads; it never writes metadata back.

## What this plugin supports

It applies to every file type and collects three fields:

- **Tags**: Windows keywords, the `user.xdg.tags` extended attribute used by XDG-aware file managers such as KDE Dolphin, and Finder tags. On Windows and macOS multiple tags are joined with `; `. macOS color suffixes are stripped.
- **Comment**: the Explorer Details comment, `user.xdg.comment` on Linux, and the Finder comment on macOS.
- **Rating**: star ratings from the Windows Details tab, normalized to one to five stars.

Files with no readable OS metadata are skipped silently, so a catalog scan never fails on them. When a value is already collected from the file itself, for example an embedded tag, the file's own value wins and the OS value only fills the gap.

Not supported:

- Ratings on Linux and macOS; those platforms carry tags and comments only.
- Writing values back to the operating system; the property stores are opened read-only.
- Relative or remote paths; only fully qualified local paths are inspected.
- Extended attributes beyond tags and comments; all other attributes are ignored.
- More than 64 Windows keywords per file; longer lists are truncated.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "File Metadata" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.Metadata.FileMetadata.<version>.nupkg` from the [releases page](https://github.com/SkyCD/SkyCD.Plugin.Metadata.FileMetadata/releases).
2. Extract it and copy the files under `lib/net10.0` into a new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Usage

Install the plugin, then scan or rescan the media you cataloged. The plugin inspects each file on your local disk and adds the tags, comment and rating it finds to the entry. Open an entry's Properties (Alt+Enter) to see the collected values.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Metadata.FileMetadata/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK; check out [SkyCD](https://github.com/SkyCD/SkyCD) at `main` under `.host/SkyCD` (or point the MSBuild property `SkyCDHostRoot` at that checkout); restore requires access to the SkyCD GitHub Packages feed.
- The repository has no solution file, so build and test each project:

      dotnet build src/SkyCD.Plugin.Metadata.FileMetadata/SkyCD.Plugin.Metadata.FileMetadata.csproj -c Release
      dotnet test tests/SkyCD.Plugin.Metadata.FileMetadata.Tests/SkyCD.Plugin.Metadata.FileMetadata.Tests.csproj -c Release --no-build

- Platform tests write real Windows shell properties, Linux extended attributes or macOS Finder attributes using the same APIs the file managers use, and skip themselves on other operating systems. Run the tests on Windows, Linux or macOS to exercise the matching reader; the contract tests run everywhere.

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses.