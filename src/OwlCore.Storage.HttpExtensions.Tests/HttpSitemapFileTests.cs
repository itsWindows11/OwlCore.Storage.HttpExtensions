namespace OwlCore.Storage.HttpExtensions.Tests;

[TestClass]
public sealed class HttpSitemapFileTests
{
    private static HttpSitemapFile CreateSubject() => new(new Uri("https://sitemaps.org/sitemap.xml"), null, null, null, null, new Dictionary<string, string>());

    [TestMethod]
    public void Metadata_IsPreserved()
    {
        var lastModified = new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var otherValues = new Dictionary<string, string> { ["custom"] = "value" };
        var file = new HttpSitemapFile(new Uri("https://example.com/page"), null, lastModified, 0.5m, "daily", otherValues);

        Assert.AreEqual(lastModified, file.LastModified);
        Assert.AreEqual(0.5m, file.Priority);
        Assert.AreEqual("daily", file.ChangeFrequency);
        CollectionAssert.AreEquivalent(otherValues, file.OtherValues.ToDictionary(kvp => kvp.Key, kvp => kvp.Value));
    }

    [TestMethod]
    public async Task CommonContract_UsesSitemapUrlSetSample()
    {
        var client = new HttpClient();
        var folder = new HttpSitemapFolder(client, new Uri("https://sitemaps.org/sitemap.xml"));
        var items = await folder.GetItemsAsync().ToListAsync();

        Assert.IsGreaterThanOrEqualTo(1, items.Count);
        var first = items[0] as HttpSitemapFile;
        Assert.IsNotNull(first);
        Assert.AreEqual(first!.Uri.ToString(), first.Id);
        Assert.AreEqual(first.Uri.Segments.Last(s => !string.IsNullOrWhiteSpace(s)).Trim('/'), first.Name);
        Assert.IsNotNull(await first.GetParentAsync());
    }
}
