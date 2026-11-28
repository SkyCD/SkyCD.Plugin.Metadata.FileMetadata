# File Metadata for SkyCD

Capture tags, comments and ratings assigned through the operating system. The plugin can apply to any file extension.

## Install and use

Open **Options → Plugins → Browse** in SkyCD 3. Search for **File Metadata**, install it, and restart SkyCD. Scan or rescan the media you want the plugin to inspect.

## What it reads

- [Windows file properties](https://learn.microsoft.com/en-us/windows/win32/properties/windows-properties-system)
- [Linux extended attributes](https://man7.org/linux/man-pages/man7/xattr.7.html)
- [macOS Finder tags](https://support.apple.com/guide/mac-help/tag-files-and-folders-mchlp15236/mac)

## Run the tests

With the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source, run:

    dotnet test tests/SkyCD.Plugin.Metadata.FileMetadata.Tests/SkyCD.Plugin.Metadata.FileMetadata.Tests.csproj -c Release

## License

[MIT](LICENSE). The [original SkyCD notice](NOTICE-SkyCD-BSD-2-Clause.txt) applies to code extracted from SkyCD. Bundled dependencies retain their own licenses.
