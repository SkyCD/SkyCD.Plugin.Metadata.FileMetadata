using System.Collections.Generic;
using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.FileMetadata.Models;
using SkyCD.Plugin.Metadata.FileMetadata.Parsing;
using SkyCD.Plugin.MediaMetadata.Parsing;

namespace SkyCD.Plugin.Metadata.FileMetadata;

/// <summary>
/// Publishes the tags, comment and rating a user or a colleague assigned through the operating system: the
/// Explorer Details tab on Windows, XDG extended attributes on Linux and Finder tags on macOS. These values
/// are not stored in the file bytes, so they are read by path while the source is available locally.
/// </summary>
public sealed class OsMetadataPlugin : IMetadataGatherer
{
    public string SourceId => Descriptor.Schema.Id;
    public string DisplayName => "Os Metadata";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public MediaDescriptor FileDescriptor => Descriptor;

    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) =>
        input.FileName is not null && target.Kind == MetadataTargetKind.FilePath;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private const int ProviderPriority = 5;

    public MediaDescriptor Descriptor => new(FileMetadataSchema.AnyExtensions, [],
        FileMetadataSchema.Os, Priority: ProviderPriority);

    public Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsSupported(target, input, properties))
            return Task.FromResult(MetadataGatheringResult.Skip(SourceId));

        MetadataScan scan;
        try
        {
            scan = OsMetadataReader.Read(target.Value);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A file without readable shell metadata still belongs in the catalog.
            scan = new MetadataScan();
        }

        input.Progress?.Report(new MediaProgress(1));
        if (scan.Keywords.Count > 0)
            properties[FileMetadataSchema.Tags] = string.Join("; ", scan.Keywords);
        if (scan.Comment is not null)
            properties[FileMetadataSchema.Comment] = scan.Comment;
        if (scan.Rating is { } rating)
            properties[FileMetadataSchema.Rating] = rating;

        return Task.FromResult(MetadataGatheringResult.Success(SourceId));
    }
}
