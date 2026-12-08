using System.Collections.Generic;
using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.MediaMetadata;
using SkyCD.Plugin.Metadata.FileMetadata.Models;
using SkyCD.Plugin.Metadata.FileMetadata.Parsing;
using SkyCD.Plugin.MediaMetadata.Models;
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

    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input) =>
        input.File is not null && target.Kind == MetadataTargetKind.FilePath;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, string> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Success(SourceId, null, NoFacts));

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, string> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        var item = input.File!;
        var data = await ExtractAsync(new LocalMediaContext(target.Value, item.Extension, item.ContentType, item.Length)
        {
            Properties = properties
        }, input.Progress, cancellationToken).ConfigureAwait(false);
        return new MetadataGatheringResult(SourceId, null, true, NoFacts, null) { Extraction = data };
    }

    private static readonly IReadOnlyDictionary<string, string> NoFacts = new Dictionary<string, string>();

    private const int ProviderPriority = 5;

    public MediaDescriptor Descriptor => new(FileMetadataSchema.AnyExtensions, [],
        FileMetadataSchema.Os, Priority: ProviderPriority);

    public Task<MediaExtractionResult> ExtractAsync(
        LocalMediaContext source,
        IProgress<MediaProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);
        cancellationToken.ThrowIfCancellationRequested();

        MetadataScan scan;
        try
        {
            scan = OsMetadataReader.Read(source.Path);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A file without readable shell metadata still belongs in the catalog.
            scan = new MetadataScan();
        }

        progress?.Report(new MediaProgress(1));
        return Task.FromResult(new MediaExtractionResult(MetadataValues.Build(scan, FileMetadataSchema.Tags,
            FileMetadataSchema.Comment, FileMetadataSchema.Rating)));
    }
}
