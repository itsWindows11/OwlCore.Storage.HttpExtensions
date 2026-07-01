using System.Runtime.CompilerServices;
using System.Xml;

namespace OwlCore.Storage.HttpExtensions;

internal static class SitemapXmlParser
{
    /// <summary>Reads sitemap entries from the current XML reader position.</summary>
    /// <param name="reader">The XML reader positioned at the sitemap document.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An asynchronous stream of parsed sitemap entries.</returns>
    public static async IAsyncEnumerable<SitemapEntry> ReadEntriesAsync(
        XmlReader reader,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        while (await reader.ReadAsync().ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.NodeType != XmlNodeType.Element)
                continue;

            if (reader.LocalName.Equals("urlset", StringComparison.OrdinalIgnoreCase))
            {
                await foreach (var entry in ReadEntryContainerAsync(reader, "url", cancellationToken).ConfigureAwait(false))
                    yield return entry;

                yield break;
            }

            if (reader.LocalName.Equals("sitemapindex", StringComparison.OrdinalIgnoreCase))
            {
                await foreach (var entry in ReadEntryContainerAsync(reader, "sitemap", cancellationToken).ConfigureAwait(false))
                    yield return entry;

                yield break;
            }
        }
    }

    /// <summary>Reads sitemap entries from a specific container element.</summary>
    /// <param name="reader">The XML reader positioned at the container element.</param>
    /// <param name="elementName">The expected child element name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An asynchronous stream of parsed sitemap entries.</returns>
    private static async IAsyncEnumerable<SitemapEntry> ReadEntryContainerAsync(
        XmlReader reader,
        string elementName,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (await reader.ReadAsync().ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.NodeType != XmlNodeType.Element || !reader.LocalName.Equals(elementName, StringComparison.OrdinalIgnoreCase))
                continue;

            var entry = await ReadEntryAsync(reader, cancellationToken).ConfigureAwait(false);
            if (entry is not null)
                yield return entry;
        }
    }

    /// <summary>Reads a single sitemap entry element.</summary>
    /// <param name="reader">The XML reader positioned at the entry element.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The parsed sitemap entry, or <see langword="null"/> if the entry is incomplete.</returns>
    private static async Task<SitemapEntry?> ReadEntryAsync(XmlReader reader, CancellationToken cancellationToken)
    {
        Uri? location = null;
        DateTimeOffset? lastModified = null;
        decimal? priority = null;
        string? changeFrequency = null;
        var otherValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var elementName = reader.LocalName;

        if (reader.IsEmptyElement)
            return null;

        while (await reader.ReadAsync().ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.NodeType == XmlNodeType.EndElement && reader.LocalName.Equals(elementName, StringComparison.OrdinalIgnoreCase))
                break;

            if (reader.NodeType != XmlNodeType.Element)
                continue;

            var value = await reader.ReadElementContentAsStringAsync().ConfigureAwait(false);

            if (reader.LocalName.Equals("loc", StringComparison.OrdinalIgnoreCase))
            {
                if (Uri.TryCreate(value, UriKind.Absolute, out var uri))
                    location = uri;
            }
            else if (reader.LocalName.Equals("lastmod", StringComparison.OrdinalIgnoreCase))
            {
                if (DateTimeOffset.TryParse(value, out var parsed))
                    lastModified = parsed;
            }
            else if (!string.IsNullOrWhiteSpace(value))
            {
                otherValues[reader.LocalName] = value;
            }
        }

        return location is null ? null : new SitemapEntry(location, lastModified, priority, changeFrequency, otherValues);
    }

}