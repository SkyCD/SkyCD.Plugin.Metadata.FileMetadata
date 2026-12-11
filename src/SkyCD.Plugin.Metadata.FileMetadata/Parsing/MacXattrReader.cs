using SkyCD.SDK.Properties;
using System;
using System.Runtime.InteropServices;

namespace SkyCD.Plugin.Metadata.FileMetadata.Parsing;

/// <summary>
/// Reads the Finder tags and Finder comment, which macOS stores as binary property lists in extended
/// attributes next to the file. Both attributes are bounded before anything is read; Finder tags carry a
/// colour suffix after a line break, which the plist reader strips.
/// </summary>
internal static class MacXattrReader
{
    private const int MaxAttributeBytes = 256 * 1024;
    private const string TagsAttribute = "com.apple.metadata:_kMDItemUserTags";
    private const string CommentAttribute = "com.apple.metadata:kMDItemFinderComment";

    public static void Read(string path, IPropertiesCollection properties)
    {
        if (ReadAttribute(path, TagsAttribute) is { } tags)
        {
            OsMetadataReader.SetIfPresent(properties, KnownPropertyKeys.Tags, string.Join("; ", BinaryPlistReader.ReadStrings(tags)));
        }

        if (ReadAttribute(path, CommentAttribute) is { } comment)
        {
            OsMetadataReader.SetIfPresent(properties, KnownPropertyKeys.Comment, BinaryPlistReader.ReadString(comment));
        }
    }

    private static byte[]? ReadAttribute(string path, string name)
    {
        try
        {
            var length = GetXattr(path, name, null, 0, 0, 0);
            if (length <= 0 || length > MaxAttributeBytes)
            {
                return null;
            }

            var buffer = new byte[(int)length];
            var read = GetXattr(path, name, buffer, (nuint)buffer.Length, 0, 0);
            return read <= 0 ? null : buffer[..(int)read];
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    [DllImport("libc", SetLastError = true, EntryPoint = "getxattr")]
    private static extern nint GetXattr([MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string name, byte[]? value, nuint size, uint position, int options);
}
