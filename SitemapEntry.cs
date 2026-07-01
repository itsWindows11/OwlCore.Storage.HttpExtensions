namespace OwlCore.Storage.HttpExtensions;

internal sealed record SitemapEntry(Uri Location, DateTimeOffset? LastModified, decimal? Priority, string? ChangeFrequency, IReadOnlyDictionary<string, string> OtherValues);