using System.Collections.Generic;
using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.FileMetadata.Models;
using SkyCD.Plugin.Metadata.FileMetadata.Parsing;

namespace SkyCD.Plugin.Metadata.FileMetadata;

/// <summary>
/// Publishes the tags, comment and rating a user or a colleague assigned through the operating system: the
/// Explorer Details tab on Windows, XDG extended attributes on Linux and Finder tags on macOS. These values
/// are not stored in the file bytes, so they are read by path while the source is available locally.
/// </summary>
public sealed class OsMetadataPlugin : IMetadataGatherer
{
    public string SourceId => OutputSchemaId;
    public string DisplayName => "Os Metadata";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) =>
        input.FileName is not null && target.Kind == MetadataTargetKind.FilePath;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private const int ProviderPriority = 5;

    public string OutputSchemaId => FileMetadataSchema.OsSchemaId;
    public int OutputSchemaVersion => FileMetadataSchema.OsSchemaVersion;
    public IReadOnlyList<string> OutputPropertyKeys => FileMetadataSchema.OsPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => null;
    public IReadOnlyList<string> SupportedExtensions => FileMetadataSchema.AnyExtensions;
    public IReadOnlyList<string> SupportedContentTypes => [];
    public int GatheringPriority => ProviderPriority;
    public bool IsOptIn => false;

    public Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsSupported(target, input, properties))
            return Task.FromResult(MetadataGatheringResult.Skip(SourceId));

        try
        {
            OsMetadataReader.Read(target.Value, (key, value) =>
            {
                if (value is not null && (value is not string text || !string.IsNullOrWhiteSpace(text)))
                    properties[key] = value;
            });
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A file without readable shell metadata still belongs in the catalog.
        }

        input.Progress?.Report(new MediaProgress(1));
        return Task.FromResult(MetadataGatheringResult.Success(SourceId));
    }
}
