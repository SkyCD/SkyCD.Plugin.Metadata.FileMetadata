using SkyCD.SDK.Capabilities.Properties;
using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.TestSupport;
using Xunit;
using SkyCD.Plugin.Metadata.FileMetadata.Models;
using SkyCD.Plugin.Metadata.FileMetadata.Parsing;

namespace SkyCD.Plugin.Metadata.FileMetadata.Tests;

/// <summary>
/// The OS-assigned metadata reader publishes what a user typed into Explorer, Dolphin or Finder. The
/// platform tests write the same attributes with the same APIs the file managers use, so the round trip is
/// real; on other systems the generic tests still cover the contract.
/// </summary>
public sealed class OsMetadataPluginTests
{
    [Fact]
    public void Descriptor_ClaimsEverySourceAndSortsAfterEmbeddedProviders()
    {
        var descriptor = new OsMetadataPlugin();

        Assert.Equal(["*"], descriptor.SupportedExtensions);
        Assert.Equal(FileMetadataSchema.OsSchemaId, descriptor.OutputSchemaId);
        Assert.Contains(MetadataPropertyNames.Tags, descriptor.OutputPropertyKeys);
        Assert.True(descriptor.GatheringPriority < 10, "OS values must yield to an embedded value for the same field.");
    }

    [Fact]
    public async Task SourceWithoutReadableProperties_YieldsNoValuesInsteadOfFailing()
    {
        using var workspace = new TestWorkspace();
        var missing = workspace.GetPath("missing.bin");

        var result = await ReadAsync(missing);

        Assert.Empty(result);
    }

    [Fact]
    public async Task FileWithoutAssignedProperties_YieldsNoValues()
    {
        using var file = new TemporaryFile(".txt");

        var result = await ReadAsync(file.Path);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Progress_ReachesCompletion()
    {
        using var workspace = new TestWorkspace();
        var missing = workspace.GetPath("missing.bin");
        var progress = new RecordingProgress();

        await ReadAsync(missing, progress);

        Assert.Equal(new[] { 1d }, progress.Fractions);
    }

    [Fact]
    public async Task Cancellation_Propagates()
    {
        using var workspace = new TestWorkspace();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadAsync(workspace.GetPath("missing.bin"), cancellationToken: cancellation.Token));
    }

    [Fact]
    public async Task NullContext_IsRejected()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            new OsMetadataPlugin().GatherAsync(new MetadataTarget(MetadataTargetKind.FilePath, "test.bin"),
                new Dictionary<string, object>(), null!, CancellationToken.None));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void Windows_ScalarStringIsDecodedAndCleared()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var variant = new WindowsPropertyReader.PropVariant
        {
            VariantType = VtLpwstr,
            Pointer = Marshal.StringToCoTaskMemUni("Comment typed in Explorer")
        };

        Assert.Equal("Comment typed in Explorer", WindowsPropertyReader.ReadString(ref variant));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void Windows_KeywordVectorIsDecoded()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var pointer = Marshal.AllocCoTaskMem(IntPtr.Size * 2);
        Marshal.WriteIntPtr(pointer, 0, Marshal.StringToCoTaskMemUni("holiday"));
        Marshal.WriteIntPtr(pointer, IntPtr.Size, Marshal.StringToCoTaskMemUni("2024"));
        var variant = new WindowsPropertyReader.PropVariant
        {
            VariantType = VtVector | VtLpwstr,
            StringArray = new WindowsPropertyReader.CapStringArray { Count = 2, Values = pointer }
        };

        Assert.Equal(["holiday", "2024"], WindowsPropertyReader.ReadStrings(ref variant));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void Windows_RatingVariantsAreClampedToValidStars()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var rating = new WindowsPropertyReader.PropVariant { VariantType = VtUi4, UInt32 = 75 };
        Assert.Equal(75, WindowsPropertyReader.ReadInteger(ref rating));

        var rejected = new WindowsPropertyReader.PropVariant { VariantType = VtI4, Int32 = -1 };
        Assert.Null(WindowsPropertyReader.ReadInteger(ref rejected));

        var unsupported = new WindowsPropertyReader.PropVariant { VariantType = VtLpwstr };
        Assert.Null(WindowsPropertyReader.ReadInteger(ref unsupported));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [SupportedOSPlatform("linux")]
    public async Task Linux_XdgExtendedAttributesRoundTrip(bool useLatin1)
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var file = new TemporaryFile(".jpg");
        var encoding = useLatin1 ? Encoding.Latin1 : Encoding.UTF8;
        Assert.Equal(0, LinuxXattrs.Set(file.Path, "user.xdg.tags", encoding.GetBytes(" café, beach\0 ")));
        Assert.Equal(0, LinuxXattrs.Set(file.Path, "user.xdg.comment", encoding.GetBytes(" Été\0 ")));

        var result = await ReadAsync(file.Path);

        Assert.Equal(" café, beach\0 ", Text(result, KnownPropertyKeys.Tags));
        Assert.Equal(" Été\0 ", Text(result, KnownPropertyKeys.Comment));
    }

    [Fact]
    [SupportedOSPlatform("macos")]
    public async Task MacOS_FinderAttributesRoundTrip()
    {
        if (!OperatingSystem.IsMacOS())
        {
            return;
        }

        using var file = new TemporaryFile(".jpg");
        var tags = BinaryPlistFixtures.ArrayOfStrings("Red\n6", "Work\n4");
        var comment = BinaryPlistFixtures.SingleString("Note from Finder");
        Assert.Equal(0, MacXattrs.Set(file.Path, "com.apple.metadata:_kMDItemUserTags", tags));
        Assert.Equal(0, MacXattrs.Set(file.Path, "com.apple.metadata:kMDItemFinderComment", comment));

        var result = await ReadAsync(file.Path);

        Assert.Equal("Red; Work", Text(result, KnownPropertyKeys.Tags));
        Assert.Equal("Note from Finder", Text(result, KnownPropertyKeys.Comment));
    }

    private const ushort VtI4 = 3;
    private const ushort VtUi4 = 19;
    private const ushort VtLpwstr = 31;
    private const ushort VtVector = 0x1000;

    private static async Task<Dictionary<string, object>> ReadAsync(string path,
        IProgress<MediaProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        using var input = new MetadataGatheringInput(path) { Progress = progress };
        var properties = new Dictionary<string, object>();
        await new OsMetadataPlugin().GatherAsync(new MetadataTarget(MetadataTargetKind.FilePath, path),
            properties, input, cancellationToken);
        return properties;
    }

    private static string? Text(Dictionary<string, object> properties, string key) =>
        properties.GetValueOrDefault(key) as string;

    private sealed class RecordingProgress : IProgress<MediaProgress>
    {
        public System.Collections.Generic.List<double> Fractions { get; } = [];

        public void Report(MediaProgress value) => Fractions.Add(value.Fraction);
    }

    private sealed class TemporaryFile : IDisposable
    {
        private readonly TestWorkspace workspace = new();

        public TemporaryFile(string extension)
        {
            Path = workspace.CreateFile("metadata" + extension, [1, 2, 3]);
        }

        public string Path { get; }

        public void Dispose() => workspace.Dispose();
    }

    [SupportedOSPlatform("linux")]
    private static class LinuxXattrs
    {
        public static int Set(string path, string name, byte[] value) =>
            SetXattr(path, name, value, (nuint)value.Length, 0);

        [DllImport("libc", SetLastError = true, EntryPoint = "setxattr")]
        private static extern int SetXattr([MarshalAs(UnmanagedType.LPUTF8Str)] string path,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string name, byte[] value, nuint size, int flags);
    }

    [SupportedOSPlatform("macos")]
    private static class MacXattrs
    {
        public static int Set(string path, string name, byte[] value) =>
            SetXattr(path, name, value, (nuint)value.Length, 0, 0);

        [DllImport("libc", SetLastError = true, EntryPoint = "setxattr")]
        private static extern int SetXattr([MarshalAs(UnmanagedType.LPUTF8Str)] string path,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string name, byte[] value, nuint size, uint position,
            int options);
    }
}
