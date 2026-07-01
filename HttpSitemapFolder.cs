using System.Runtime.CompilerServices;
using System.Xml;
using OwlCore.Storage.System.Net.Http;

namespace OwlCore.Storage.HttpExtensions;

public partial class HttpSitemapFolder : IChildFolder
{
    private readonly HttpClient _httpClient;
    private readonly Uri _uri;
    private readonly HttpSitemapFolder? _parent;

    public string Id => _uri.ToString();

    public string Name { get; }

    public DateTimeOffset? LastModified { get; }

    public IReadOnlyDictionary<string, string> OtherValues { get; }

    public Uri Uri => _uri;

    public HttpSitemapFolder(HttpClient client, string url) : this(client, new Uri(url))
    {
    }

    public HttpSitemapFolder(HttpClient client, Uri uri)
    {
        if (client is null)
            throw new ArgumentNullException(nameof(client));

        if (uri is null)
            throw new ArgumentNullException(nameof(uri));

        if (!uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) && !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The URL must use the HTTP or HTTPS scheme.", nameof(uri));

        _httpClient = client;
        _uri = uri;
        Name = GetName(uri);
        OtherValues = new Dictionary<string, string>();
    }

    public HttpSitemapFolder(HttpSitemapFile file) : this(file.Client, file.Uri)
    {
    }

    public HttpSitemapFolder(HttpSitemapFile file, HttpClient client) : this(client, file.Uri)
    {
    }

    private HttpSitemapFolder(HttpClient client, Uri uri, HttpSitemapFolder parent, DateTimeOffset? lastModified, IReadOnlyDictionary<string, string> otherValues)
        : this(client, uri)
    {
        _parent = parent;
        LastModified = lastModified;
        OtherValues = otherValues;
    }

    public async IAsyncEnumerable<IStorableChild> GetItemsAsync(
        StorableType type = StorableType.All,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        using var response = await _httpClient.GetAsync(_uri, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { Async = true, IgnoreComments = true, IgnoreWhitespace = true });

        while (await reader.ReadAsync().ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.NodeType != XmlNodeType.Element)
                continue;

            if (reader.LocalName.Equals("urlset", StringComparison.OrdinalIgnoreCase))
            {
                await foreach (var child in ReadUrlSetAsync(reader, cancellationToken).ConfigureAwait(false))
                    yield return child;

                yield break;
            }

            if (reader.LocalName.Equals("sitemapindex", StringComparison.OrdinalIgnoreCase))
            {
                await foreach (var child in ReadSitemapIndexAsync(reader, cancellationToken).ConfigureAwait(false))
                    yield return child;

                yield break;
            }
        }
    }

#pragma warning disable CS8425
    private async IAsyncEnumerable<IStorableChild> ReadUrlSetAsync(XmlReader reader, CancellationToken cancellationToken)
#pragma warning restore CS8425
    {
        while (await reader.ReadAsync().ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.NodeType != XmlNodeType.Element || !reader.LocalName.Equals("url", StringComparison.OrdinalIgnoreCase))
                continue;

            var location = await ReadEntryAsync(reader, cancellationToken).ConfigureAwait(false);
            if (location is null)
                continue;

            yield return CreateEntry(location);
        }
    }

#pragma warning disable CS8425
    private async IAsyncEnumerable<IStorableChild> ReadSitemapIndexAsync(XmlReader reader, CancellationToken cancellationToken)
#pragma warning restore CS8425
    {
        while (await reader.ReadAsync().ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.NodeType != XmlNodeType.Element || !reader.LocalName.Equals("sitemap", StringComparison.OrdinalIgnoreCase))
                continue;

            var location = await ReadEntryAsync(reader, cancellationToken).ConfigureAwait(false);
            if (location is null)
                continue;

            yield return CreateEntry(location);
        }
    }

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

    private IStorableChild CreateEntry(SitemapEntry entry)
    {
        if (IsSitemapFolderLocation(entry.Location))
            return new HttpSitemapFolder(_httpClient, entry.Location, this, entry.LastModified, entry.OtherValues);

        return new HttpSitemapFile(entry.Location, this, entry.LastModified, entry.Priority, entry.ChangeFrequency, entry.OtherValues);
    }

    private static bool IsSitemapFolderLocation(Uri uri)
    {
        var path = uri.AbsolutePath;
        return path.EndsWith("sitemap.xml", StringComparison.OrdinalIgnoreCase) || path.EndsWith("sitemaps.xml", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetName(Uri uri)
    {
        var segments = uri.Segments;

        for (var i = segments.Length - 1; i >= 0; i--)
        {
            var segment = segments[i].Trim('/');

            if (!string.IsNullOrEmpty(segment))
                return Uri.UnescapeDataString(segment);
        }

        return uri.Host;
    }


    public Task<IFolder?> GetParentAsync(CancellationToken cancellationToken = default) => Task.FromResult<IFolder?>(_parent);

    private sealed record SitemapEntry(Uri Location, DateTimeOffset? LastModified, decimal? Priority, string? ChangeFrequency, IReadOnlyDictionary<string, string> OtherValues);
}
