using SkyCD.SDK.Properties;
using System;

namespace SkyCD.Plugin.Metadata.FileMetadata.Parsing;

/// <summary>Dispatches to the reader of the operating system the host runs on.</summary>
internal static class OsMetadataReader
{
    public static void Read(string path, IPropertiesCollection properties)
    {
        if (OperatingSystem.IsWindows())
        {
            WindowsPropertyReader.Read(path, properties);
        }
        else if (OperatingSystem.IsMacOS())
        {
            MacXattrReader.Read(path, properties);
        }
        else if (OperatingSystem.IsLinux())
        {
            LinuxXattrReader.Read(path, properties);
        }

    }
    internal static void SetIfPresent(IPropertiesCollection properties, string key, object? value)
    {
        if (value is not null && (value is not string text || !string.IsNullOrWhiteSpace(text)))
            properties[key] = value;
    }
}
