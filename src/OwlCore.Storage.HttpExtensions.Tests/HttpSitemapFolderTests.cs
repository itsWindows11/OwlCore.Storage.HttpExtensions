using System.Net.Http;
using System.Text;
using OwlCore.Storage.CommonTests;
using OwlCore.Storage.HttpExtensions;

namespace OwlCore.Storage.HttpExtensions.Tests;

[TestClass]
public sealed class HttpSitemapFolderTests
{
    [TestMethod]
    public async Task GetItemsAsync_RequestsOnlyFiles_ReturnsOnlyFiles()
    {
        var folder = CreateFolder(@"<urlset xmlns=""http://www.sitemaps.org/schemas/sitemap/0.9"">
  <url><loc>https://example.com/page</loc></url>
  <sitemap><loc>https://example.com/sitemap.xml</loc></sitemap>
</urlset>");

        var items = await folder.GetItemsAsync(StorableType.File).ToListAsync();

        Assert.AreEqual(1, items.Count);
        Assert.IsTrue(items.All(item => item is HttpSitemapFile));
    }

    [TestMethod]
    public async Task GetItemsAsync_RequestsOnlyFolders_ReturnsOnlyFolders()
    {
        var folder = CreateFolder(@"<urlset xmlns=""http://www.sitemaps.org/schemas/sitemap/0.9"">
  <url><loc>https://example.com/page</loc></url>
  <sitemap><loc>https://example.com/sitemap.xml</loc></sitemap>
</urlset>");

        var items = await folder.GetItemsAsync(StorableType.Folder).ToListAsync();

        Assert.AreEqual(1, items.Count);
        Assert.IsTrue(items.All(item => item is HttpSitemapFolder));
    }

    [TestMethod]
    public async Task GetItemsAsync_RequestsAllOrBoth_ReturnsBothKinds()
    {
        var folder = CreateFolder(@"<urlset xmlns=""http://www.sitemaps.org/schemas/sitemap/0.9"">
  <url><loc>https://example.com/page</loc></url>
  <sitemap><loc>https://example.com/sitemap.xml</loc></sitemap>
</urlset>");

        var allItems = await folder.GetItemsAsync(StorableType.All).ToListAsync();
        var bothItems = await folder.GetItemsAsync(StorableType.File | StorableType.Folder).ToListAsync();

        Assert.AreEqual(2, allItems.Count);
        Assert.IsTrue(allItems.Any(item => item is HttpSitemapFile));
        Assert.IsTrue(allItems.Any(item => item is HttpSitemapFolder));

        Assert.AreEqual(2, bothItems.Count);
        Assert.IsTrue(bothItems.Any(item => item is HttpSitemapFile));
        Assert.IsTrue(bothItems.Any(item => item is HttpSitemapFolder));
    }

    [TestMethod]
    public async Task GetItemsAsync_RequestsNone_Throws()
    {
        var folder = CreateFolder(@"<urlset xmlns=""http://www.sitemaps.org/schemas/sitemap/0.9"">
  <url><loc>https://example.com/page</loc></url>
</urlset>");

        await AssertEx.ThrowsAsync<ArgumentOutOfRangeException>(async () =>
        {
            await foreach (var _ in folder.GetItemsAsync(StorableType.None))
            {
            }
        });
    }

    [TestMethod]
    public async Task GoogleSitemap_IsParsedAsFolderSet()
    {
        var folder = new HttpSitemapFolder(new HttpClient(), new Uri("https://google.com/sitemap.xml"));
        var items = await folder.GetItemsAsync().ToListAsync();

        Assert.IsTrue(items.Count >= 1);
        Assert.IsTrue(items.All(item => item is HttpSitemapFolder or HttpSitemapFile));
    }

    [TestMethod]
    public async Task SitemapsOrgSitemap_IsParsedAsUrlSet()
    {
        var folder = new HttpSitemapFolder(new HttpClient(), new Uri("https://sitemaps.org/sitemap.xml"));
        var items = await folder.GetItemsAsync().ToListAsync();

        Assert.IsTrue(items.Count >= 1);
        Assert.IsTrue(items.Any(item => item is HttpSitemapFile));
    }

    private static HttpSitemapFolder CreateFolder(string content)
        => new(new HttpClient(new StubHttpMessageHandler(content)), new Uri("https://example.com/sitemap.xml"));

    private sealed class StubHttpMessageHandler(string content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(global::System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(content, Encoding.UTF8, "application/xml")
            });
    }
}
