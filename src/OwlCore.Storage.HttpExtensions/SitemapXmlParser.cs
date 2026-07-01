using System.Runtime.CompilerServices;
using System.Xml;
using System.Xml.Linq;

namespace OwlCore.Storage.HttpExtensions;

internal static class SitemapXmlParser
{
    /// <summary>Reads sitemap entries from XML or plain-text sitemap content.</summary>
    /// <param name="content">The raw sitemap content.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An asynchronous stream of parsed sitemap entries.</returns>
    public static async IAsyncEnumerable<SitemapEntry> ReadEntriesAsync(
        string content,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(content))
            yield break;

        var trimmed = content.Trim();

#if NETSTANDARD2_0
        if (!trimmed.StartsWith("<", StringComparison.Ordinal))
#else
        if (!trimmed.StartsWith('<'))
#endif
        {
            foreach (var line in trimmed.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (Uri.TryCreate(line.Trim(), UriKind.Absolute, out var uri))
                    yield return new SitemapEntry(uri, null, null, null, new Dictionary<string, string>());

                await Task.Yield();
            }

            yield break;
        }

        using var stringReader = new StringReader(content);
        using var reader = XmlReader.Create(stringReader, new XmlReaderSettings { Async = true, IgnoreComments = true, IgnoreWhitespace = true });
        await foreach (var entry in ReadEntriesAsync(reader, cancellationToken).ConfigureAwait(false))
            yield return entry;
    }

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

            if (!reader.LocalName.Equals("urlset", StringComparison.OrdinalIgnoreCase) && !reader.LocalName.Equals("sitemapindex", StringComparison.OrdinalIgnoreCase))
                continue;

            var containerName = reader.LocalName;

            while (await reader.ReadAsync().ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (reader.NodeType == XmlNodeType.EndElement && reader.LocalName.Equals(containerName, StringComparison.OrdinalIgnoreCase))
                    yield break;

                if (reader.NodeType != XmlNodeType.Element)
                    continue;

                if (!reader.LocalName.Equals("url", StringComparison.OrdinalIgnoreCase) && !reader.LocalName.Equals("sitemap", StringComparison.OrdinalIgnoreCase))
                    continue;

                var entry = ReadEntry(reader);
                if (entry is not null)
                    yield return entry;

                await Task.Yield();
            }

            yield break;
        }
    }

    /// <summary>Reads a single sitemap entry element.</summary>
    /// <param name="element">The entry element.</param>
    /// <returns>The parsed sitemap entry, or <see langword="null"/> if the entry is incomplete.</returns>
    private static SitemapEntry? ParseEntry(XElement element)
    {
        Uri? location = null;
        DateTimeOffset? lastModified = null;
        decimal? priority = null;
        string? changeFrequency = null;
        var otherValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var child in element.Elements())
        {
            var childName = child.Name.LocalName;
            var value = child.Value;

            if (childName.Equals("loc", StringComparison.OrdinalIgnoreCase))
            {
                if (Uri.TryCreate(value, UriKind.Absolute, out var uri))
                    location = uri;
            }
            else if (childName.Equals("lastmod", StringComparison.OrdinalIgnoreCase))
            {
                if (DateTimeOffset.TryParse(value, out var parsed))
                    lastModified = parsed;
            }
            else if (childName.Equals("priority", StringComparison.OrdinalIgnoreCase))
            {
                if (decimal.TryParse(value, out var parsed))
                    priority = parsed;
            }
            else if (childName.Equals("changefreq", StringComparison.OrdinalIgnoreCase))
            {
                changeFrequency = string.IsNullOrWhiteSpace(value) ? null : value;
            }
            else if (!string.IsNullOrWhiteSpace(value))
            {
                otherValues[childName] = value;
            }
        }

        return location is null ? null : new SitemapEntry(location, lastModified, priority, changeFrequency, otherValues);
    }

    /// <summary>Reads a single sitemap entry from the current XML reader position for constructor-based XML reader consumption.</summary>
    /// <param name="reader">The XML reader positioned on a sitemap entry element.</param>
    /// <returns>The parsed sitemap entry, or <see langword="null"/> if the entry is incomplete.</returns>
    internal static SitemapEntry? ReadEntry(XmlReader reader)
    {
        using var subtree = reader.ReadSubtree();
        var element = XElement.Load(subtree, LoadOptions.None);
        return ParseEntry(element);
    }

}