using OwlCore.Storage.System.Net.Http;

namespace OwlCore.Storage.HttpExtensions;

public class HttpSitemapFile : HttpFile, IStorableChild
{
    private readonly IFolder? _parent;

    public DateTimeOffset? LastModified { get; }

    public decimal? Priority { get; }

    public string? ChangeFrequency { get; }

    public IReadOnlyDictionary<string, string> OtherValues { get; }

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

    public HttpSitemapFile(Uri uri, IFolder? parent, DateTimeOffset? lastModified, decimal? priority, string? changeFrequency, IReadOnlyDictionary<string, string> otherValues) : base(uri)
    {
        _parent = parent;
        LastModified = lastModified;
        Priority = priority;
        ChangeFrequency = changeFrequency;
        OtherValues = otherValues;
    }

    public HttpSitemapFile(string uri, IFolder? parent, DateTimeOffset? lastModified, decimal? priority, string? changeFrequency, IReadOnlyDictionary<string, string> otherValues) : this(new Uri(uri), parent, lastModified, priority, changeFrequency, otherValues)
    {
    }

    public Task<IFolder?> GetParentAsync(CancellationToken cancellationToken = default) => Task.FromResult(_parent);
}
