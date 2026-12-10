using SkyCD.SDK.Capabilities.Properties;
using System;

namespace SkyCD.Plugin.Metadata.FileMetadata.Parsing;

/// <summary>Dispatches to the reader of the operating system the host runs on.</summary>
internal static class OsMetadataReader
{
    public static PropertiesCollection Read(string path)
    {
        var scan = new PropertiesCollection(collecting: true);
        if (OperatingSystem.IsWindows())
        {
            WindowsPropertyReader.Read(path, scan);
        }
        else if (OperatingSystem.IsMacOS())
        {
            MacXattrReader.Read(path, scan);
        }
        else if (OperatingSystem.IsLinux())
        {
            LinuxXattrReader.Read(path, scan);
        }

        return scan;
    }
}
