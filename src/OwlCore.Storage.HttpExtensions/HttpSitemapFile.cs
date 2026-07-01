using OwlCore.Storage.System.Net.Http;
using System.Xml;

namespace OwlCore.Storage.HttpExtensions;

public class HttpSitemapFile(Uri uri, HttpSitemapFolder? parent, DateTimeOffset? lastModified, decimal? priority, string? changeFrequency, IReadOnlyDictionary<string, string> otherValues) : HttpFile(uri), IStorableChild
{
    /// <summary>Gets the optional last modified timestamp from the sitemap entry.</summary>
    public DateTimeOffset? LastModified { get; } = lastModified;

    /// <summary>Gets the optional sitemap priority.</summary>
    public decimal? Priority { get; } = priority;

    /// <summary>Gets the optional sitemap change frequency.</summary>
    public string? ChangeFrequency { get; } = changeFrequency;

    /// <summary>Gets additional metadata captured from the sitemap entry.</summary>
    public IReadOnlyDictionary<string, string> OtherValues { get; } = otherValues;

    /// <summary>Initializes a new sitemap file from a URI.</summary>
    /// <param name="uri">The file URI.</param>
    public HttpSitemapFile(Uri uri) : this(uri, null)
    {
    }

    /// <summary>Initializes a new sitemap file from a URI string.</summary>
    /// <param name="uri">The file URI string.</param>
    public HttpSitemapFile(string uri) : this(new Uri(uri), null)
    {
    }

    /// <summary>Initializes a new sitemap file with an optional parent.</summary>
    /// <param name="uri">The file URI.</param>
    /// <param name="parent">The parent folder.</param>
    public HttpSitemapFile(Uri uri, HttpSitemapFolder? parent) : this(uri, parent, null, null, null, new Dictionary<string, string>())
    {
    }

    /// <summary>Initializes a new sitemap file with an optional parent.</summary>
    /// <param name="uri">The file URI string.</param>
    /// <param name="parent">The parent folder.</param>
    public HttpSitemapFile(string uri, HttpSitemapFolder? parent) : this(new Uri(uri), parent)
    {
    }

    /// <summary>Initializes a new sitemap file with metadata.</summary>
    /// <param name="uri">The file URI.</param>
    /// <param name="parent">The parent folder.</param>
    /// <param name="lastModified">The optional last modified timestamp.</param>
    /// <param name="priority">The optional priority value.</param>
    /// <param name="changeFrequency">The optional change frequency value.</param>
    /// <param name="otherValues">Additional metadata captured from the sitemap entry.</param>
    public HttpSitemapFile(string uri, HttpSitemapFolder? parent, DateTimeOffset? lastModified, decimal? priority, string? changeFrequency, IReadOnlyDictionary<string, string> otherValues) : this(new Uri(uri), parent, lastModified, priority, changeFrequency, otherValues)
    {
    }

    /// <summary>Initializes a new sitemap file from an XML reader positioned on a sitemap entry.</summary>
    /// <param name="uri">The file URI.</param>
    /// <param name="reader">The XML reader positioned on a sitemap entry element.</param>
    /// <param name="parent">The parent folder.</param>
    public HttpSitemapFile(Uri uri, XmlReader reader, HttpSitemapFolder? parent = null)
        : this(uri, parent, GetLastModified(reader), GetPriority(reader), GetChangeFrequency(reader), GetOtherValues(reader))
    {
    }

    /// <summary>Initializes a new sitemap file from a URI string and XML reader.</summary>
    /// <param name="uri">The file URI string.</param>
    /// <param name="reader">The XML reader positioned on a sitemap entry element.</param>
    /// <param name="parent">The parent folder.</param>
    public HttpSitemapFile(string uri, XmlReader reader, HttpSitemapFolder? parent = null) : this(new Uri(uri), reader, parent)
    {
    }

    /// <summary>Initializes a new sitemap file from an XML reader positioned on a sitemap entry.</summary>
    /// <param name="reader">The XML reader positioned on a sitemap entry element.</param>
    /// <param name="parent">The parent folder.</param>
    public HttpSitemapFile(XmlReader reader, HttpSitemapFolder? parent = null)
        : this(GetEntry(reader), parent)
    {
    }

    private HttpSitemapFile(SitemapEntry entry, HttpSitemapFolder? parent)
        : this(entry.Location, parent, entry.LastModified, entry.Priority, entry.ChangeFrequency, entry.OtherValues)
    {
    }

    private static SitemapEntry GetEntry(XmlReader reader)
        => SitemapXmlParser.ReadEntry(reader) ?? throw new ArgumentException("The XmlReader must be positioned on a valid sitemap entry.", nameof(reader));

    /// <inheritdoc/>
    public Task<IFolder?> GetParentAsync(CancellationToken cancellationToken = default) => Task.FromResult<IFolder?>(parent);
}
