using System.Collections.Generic;
using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.SDK.Properties;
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
    public string SourceId => FileMetadataSchema.OsSchemaId;
    public string DisplayName => "Os Metadata";
    public bool IsSupported(MetadataGatheringInput input) =>
        input.MatchesFile(SupportedExtensions, ContentTypes) &&
        input.FileName is not null && input.Path is { } path && System.IO.Path.IsPathFullyQualified(path);

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private const int ProviderPriority = 5;

    public IReadOnlyList<string> SupportedExtensions => FileMetadataSchema.AnyExtensions;
    private static IReadOnlyList<string> ContentTypes => [];
    public int GatheringPriority => ProviderPriority;
    public bool IsOptIn => false;

    public Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsSupported(input))
            return Task.FromResult(MetadataGatheringResult.Skip(SourceId));

        var collected = properties as IPropertiesCollection ?? new PropertiesCollection();
        try
        {
            OsMetadataReader.Read(input.Path!, collected);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A file without readable shell metadata still belongs in the catalog.
        }

        if (!ReferenceEquals(collected, properties))
        {
            foreach (var (key, value) in collected)
            {
                if (value is not null && (value is not string text || !string.IsNullOrWhiteSpace(text)))
                    properties[key] = value;
            }
        }

        input.Progress?.Report(new MediaProgress(1));
        return Task.FromResult(MetadataGatheringResult.Success(SourceId));
    }
}
