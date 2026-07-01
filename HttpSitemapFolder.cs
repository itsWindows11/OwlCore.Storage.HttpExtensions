using System.Runtime.CompilerServices;
using System.Xml;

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
        : this(client, uri, null, null)
    {
    }

    private HttpSitemapFolder(HttpClient client, Uri uri, DateTimeOffset? lastModified, IReadOnlyDictionary<string, string>? otherValues)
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
        LastModified = lastModified;
        OtherValues = otherValues ?? new Dictionary<string, string>();
    }

    public HttpSitemapFolder(HttpSitemapFile file) : this(file.Client, file.Uri, file.LastModified, file.OtherValues)
    {
    }

    public HttpSitemapFolder(HttpSitemapFile file, HttpClient client) : this(client, file.Uri, file.LastModified, file.OtherValues)
    {
    }

    private HttpSitemapFolder(HttpClient client, Uri uri, HttpSitemapFolder parent, DateTimeOffset? lastModified, IReadOnlyDictionary<string, string> otherValues)
        : this(client, uri, lastModified, otherValues)
    {
        _parent = parent;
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

        await foreach (var entry in SitemapXmlParser.ReadEntriesAsync(reader, cancellationToken).ConfigureAwait(false))
            yield return CreateEntry(entry);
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
}
