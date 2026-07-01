using System.Runtime.CompilerServices;
using System.Xml;

namespace OwlCore.Storage.HttpExtensions;

public partial class HttpSitemapFolder : IChildFolder
{
    private readonly HttpClient _httpClient;
    private readonly Uri _uri;
    private readonly HttpSitemapFolder? _parent;
    private readonly XmlReader? _reader;

    /// <inheritdoc/>
    public string Id => _uri.ToString();

    /// <inheritdoc/>
    public string Name { get; }

    /// <summary>Gets the optional last modified timestamp from the sitemap entry.</summary>
    public DateTimeOffset? LastModified { get; }

    /// <summary>Gets additional metadata captured from the sitemap entry.</summary>
    public IReadOnlyDictionary<string, string> OtherValues { get; }

    /// <inheritdoc/>
    public Uri Uri => _uri;

    /// <summary>Initializes a new instance from an HTTP or HTTPS sitemap URL string.</summary>
    /// <param name="client">The HTTP client used to retrieve the sitemap.</param>
    /// <param name="url">The sitemap URL.</param>
    public HttpSitemapFolder(HttpClient client, string url) : this(client, new Uri(url))
    {
    }

    /// <summary>Initializes a new instance from an HTTP or HTTPS sitemap URI.</summary>
    /// <param name="client">The HTTP client used to retrieve the sitemap.</param>
    /// <param name="uri">The sitemap URI.</param>
    public HttpSitemapFolder(HttpClient client, Uri uri)
        : this(client, uri, null, null)
    {
    }

    /// <summary>Initializes a new instance from an HTTP or HTTPS sitemap URI and XML reader.</summary>
    /// <param name="client">The HTTP client used for recursive child sitemap retrieval.</param>
    /// <param name="uri">The sitemap URI.</param>
    /// <param name="reader">The XML reader positioned on the sitemap document.</param>
    public HttpSitemapFolder(HttpClient client, Uri uri, XmlReader reader)
        : this(client, uri, null, null)
    {
        ValidateReader(reader);
        _reader = reader;
    }

    /// <summary>Initializes a new instance from an HTTP or HTTPS sitemap URL string and XML reader.</summary>
    /// <param name="client">The HTTP client used for recursive child sitemap retrieval.</param>
    /// <param name="url">The sitemap URL.</param>
    /// <param name="reader">The XML reader positioned on the sitemap document.</param>
    public HttpSitemapFolder(HttpClient client, string url, XmlReader reader) : this(client, new Uri(url), reader)
    {
    }

    /// <summary>Initializes a new sitemap folder with metadata.</summary>
    /// <param name="client">The HTTP client used to retrieve the sitemap.</param>
    /// <param name="uri">The sitemap URI.</param>
    /// <param name="lastModified">The optional last modified timestamp.</param>
    /// <param name="otherValues">Additional metadata captured from the sitemap entry.</param>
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

    /// <summary>Initializes a new sitemap folder from an existing sitemap file entry.</summary>
    /// <param name="file">The sitemap file entry.</param>
    public HttpSitemapFolder(HttpSitemapFile file) : this(file.Client, file.Uri, file.LastModified, file.OtherValues)
    {
    }

    /// <summary>Initializes a new sitemap folder from an existing sitemap file entry and client.</summary>
    /// <param name="file">The sitemap file entry.</param>
    /// <param name="client">The HTTP client used to retrieve the sitemap.</param>
    public HttpSitemapFolder(HttpSitemapFile file, HttpClient client) : this(client, file.Uri, file.LastModified, file.OtherValues)
    {
    }

    /// <summary>Initializes a new sitemap folder with a parent and captured metadata.</summary>
    /// <param name="client">The HTTP client used to retrieve the sitemap.</param>
    /// <param name="uri">The sitemap URI.</param>
    /// <param name="parent">The parent folder.</param>
    /// <param name="lastModified">The optional last modified timestamp.</param>
    /// <param name="otherValues">Additional metadata captured from the sitemap entry.</param>
    private HttpSitemapFolder(HttpClient client, Uri uri, HttpSitemapFolder parent, DateTimeOffset? lastModified, IReadOnlyDictionary<string, string> otherValues)
        : this(client, uri, lastModified, otherValues)
    {
        _parent = parent;
    }

    /// <inheritdoc/>
    public async IAsyncEnumerable<IStorableChild> GetItemsAsync(
        StorableType type = StorableType.All,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        if (type == StorableType.None)
            throw new ArgumentOutOfRangeException(nameof(type), "The type must not be None.");

        if (_reader is not null)
        {
            ValidateReader(_reader);

            await foreach (var entry in SitemapXmlParser.ReadEntriesAsync(_reader, cancellationToken).ConfigureAwait(false))
            {
                foreach (var child in CreateEntries(entry, type))
                    yield return child;
            }

            yield break;
        }

        using var response = await _httpClient.GetAsync(_uri, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

#if NETSTANDARD2_0
        using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
#else
        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
#endif

        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            Async = true,
            IgnoreComments = true,
            IgnoreWhitespace = true,
        });

        await foreach (var entry in SitemapXmlParser.ReadEntriesAsync(reader, cancellationToken).ConfigureAwait(false))
        {
            foreach (var child in CreateEntries(entry, type))
                yield return child;
        }
    }

    /// <summary>Validates a caller-supplied XML reader before using it for sitemap parsing.</summary>
    /// <param name="reader">The XML reader to validate.</param>
    private static void ValidateReader(XmlReader reader)
    {
        if (reader is null)
            throw new ArgumentNullException(nameof(reader));

        if (reader.Settings?.Async != true)
            throw new ArgumentException("The XmlReader must be created with async enabled.", nameof(reader));

        if (reader.ReadState != ReadState.Initial)
            throw new ArgumentException("The XmlReader must be positioned at the beginning of the document.", nameof(reader));
    }

    /// <summary>Creates a sitemap folder or file from a parsed sitemap entry.</summary>
    /// <param name="entry">The parsed sitemap entry.</param>
    /// <returns>The created child item.</returns>
    private IStorableChild CreateEntry(SitemapEntry entry)
    {
        if (IsSitemapFolderLocation(entry.Location))
            return new HttpSitemapFolder(_httpClient, entry.Location, this, entry.LastModified, entry.OtherValues);

        return new HttpSitemapFile(entry.Location, this, entry.LastModified, entry.Priority, entry.ChangeFrequency, entry.OtherValues);
    }

    /// <summary>Creates sitemap entries and applies the requested storage type filter.</summary>
    /// <param name="entry">The parsed sitemap entry.</param>
    /// <param name="type">The requested storage type filter.</param>
    /// <returns>The matching child items.</returns>
    private IEnumerable<IStorableChild> CreateEntries(SitemapEntry entry, StorableType type)
    {
        var child = CreateEntry(entry);

        if (child is HttpSitemapFolder)
        {
            if (type.HasFlag(StorableType.Folder))
                yield return child;
        }
        else if (child is HttpSitemapFile)
        {
            if (type.HasFlag(StorableType.File))
                yield return child;
        }
    }

    /// <summary>Determines whether the specified URI points to another sitemap index or sitemap file.</summary>
    /// <param name="uri">The URI to inspect.</param>
    /// <returns><see langword="true"/> if the URI is treated as a sitemap folder; otherwise, <see langword="false"/>.</returns>
    private static bool IsSitemapFolderLocation(Uri uri)
    {
        var segments = uri.Segments;

        for (var i = segments.Length - 1; i >= 0; i--)
        {
            var segment = segments[i].Trim('/');

            if (!string.IsNullOrEmpty(segment))
                return segment.Equals("sitemap.xml", StringComparison.OrdinalIgnoreCase) || segment.Equals("sitemaps.xml", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    /// <summary>Gets a display name for the specified sitemap URI.</summary>
    /// <param name="uri">The URI to inspect.</param>
    /// <returns>The last non-empty path segment, or the host if no segment is available.</returns>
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
    /// <inheritdoc/>
    public Task<IFolder?> GetParentAsync(CancellationToken cancellationToken = default) => Task.FromResult<IFolder?>(_parent);
}
