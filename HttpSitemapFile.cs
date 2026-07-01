using OwlCore.Storage.System.Net.Http;

namespace OwlCore.Storage.HttpExtensions;

public class HttpSitemapFile(Uri uri, IFolder? parent, DateTimeOffset? lastModified, decimal? priority, string? changeFrequency, IReadOnlyDictionary<string, string> otherValues) : HttpFile(uri), IStorableChild
{
    public DateTimeOffset? LastModified { get; } = lastModified;

    public decimal? Priority { get; } = priority;

    public string? ChangeFrequency { get; } = changeFrequency;

    public IReadOnlyDictionary<string, string> OtherValues { get; } = otherValues;

    public HttpSitemapFile(Uri uri) : this(uri, null)
    {
    }

    public HttpSitemapFile(string uri) : this(new Uri(uri), null)
    {
    }

    public HttpSitemapFile(Uri uri, IFolder? parent) : this(uri, parent, null, null, null, new Dictionary<string, string>())
    {
    }

    public HttpSitemapFile(string uri, IFolder? parent) : this(new Uri(uri), parent)
    {
    }

    public HttpSitemapFile(string uri, IFolder? parent, DateTimeOffset? lastModified, decimal? priority, string? changeFrequency, IReadOnlyDictionary<string, string> otherValues) : this(new Uri(uri), parent, lastModified, priority, changeFrequency, otherValues)
    {
    }

    public Task<IFolder?> GetParentAsync(CancellationToken cancellationToken = default) => Task.FromResult(parent);
}
