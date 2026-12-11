using System;

namespace SkyCD.Plugin.Metadata.FileMetadata.Parsing;

/// <summary>Dispatches to the reader of the operating system the host runs on.</summary>
internal static class OsMetadataReader
{
    public static void Read(string path, Action<string, object?> publish)
    {
        if (OperatingSystem.IsWindows())
        {
            WindowsPropertyReader.Read(path, publish);
        }
        else if (OperatingSystem.IsMacOS())
        {
            MacXattrReader.Read(path, publish);
        }
        else if (OperatingSystem.IsLinux())
        {
            LinuxXattrReader.Read(path, publish);
        }

    }
}
