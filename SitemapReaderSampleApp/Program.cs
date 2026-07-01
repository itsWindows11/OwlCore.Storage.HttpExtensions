using System.Xml;
using OwlCore.Storage.HttpExtensions;

if (args.Length == 0 || HasHelp(args))
{
    PrintHelp();
    return;
}

var recursive = HasRecursive(args);
var url = GetUrl(args);

if (string.IsNullOrWhiteSpace(url))
{
    PrintHelp();
    return;
}

if (!Uri.TryCreate(url, UriKind.Absolute, out var sitemapUri))
{
    Console.Error.WriteLine($"Invalid URL: {url}");
    Environment.ExitCode = 1;
    return;
}

var client = new HttpClient();
try
{
    var root = new HttpSitemapFolder(client, sitemapUri);
    await PrintFolderAsync(root, recursive);
}
catch (Exception ex) when (ex is ArgumentException or HttpRequestException or XmlException)
{
    Console.Error.WriteLine($"Unable to read sitemap from '{url}': {ex.Message}");
    Environment.ExitCode = 1;
}

static bool HasHelp(string[] arguments)
{
    foreach (var argument in arguments)
    {
        if (string.Equals(argument, "-h", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(argument, "--help", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(argument, "/?", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
    }

    return false;
}

static bool HasRecursive(string[] arguments)
{
    foreach (var argument in arguments)
    {
        if (string.Equals(argument, "-r", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(argument, "--recursive", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
    }

    return false;
}

static string? GetUrl(string[] arguments)
{
    for (var i = 0; i < arguments.Length; i++)
    {
        var argument = arguments[i];

        if (string.Equals(argument, "-u", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(argument, "--url", StringComparison.OrdinalIgnoreCase))
        {
            if (i + 1 < arguments.Length)
                return arguments[i + 1];

            return null;
        }

        if (argument.StartsWith("-", StringComparison.Ordinal))
            continue;

        return argument;
    }

    return null;
}

static async Task PrintFolderAsync(HttpSitemapFolder folder, bool recursive)
{
    var stack = new Stack<(HttpSitemapFolder Folder, int IndentLevel)>();
    stack.Push((folder, 0));

    while (stack.Count > 0)
    {
        var (current, indentLevel) = stack.Pop();
        var indent = new string(' ', indentLevel * 2);
        Console.WriteLine($"{indent}[folder] {current.Uri}");

        var nestedFolders = recursive ? new List<HttpSitemapFolder>() : [];

        await foreach (var item in current.GetItemsAsync())
        {
            switch (item)
            {
                case HttpSitemapFile file:
                    Console.WriteLine($"{indent}  [file] {file.Uri}");
                    break;
                case HttpSitemapFolder nestedFolder:
                    Console.WriteLine($"{indent}  [folder] {nestedFolder.Uri}");
                    if (recursive)
                        nestedFolders.Add(nestedFolder);
                    break;
            }
        }

        if (recursive)
        {
            for (var i = nestedFolders.Count - 1; i >= 0; i--)
            {
                stack.Push((nestedFolders[i], indentLevel + 1));
            }
        }
    }
}

static void PrintHelp()
{
    Console.WriteLine("SitemapReaderSampleApp");
    Console.WriteLine();
    Console.WriteLine("Usage:");
    Console.WriteLine("  SitemapReaderSampleApp --help");
    Console.WriteLine("  SitemapReaderSampleApp <url>");
    Console.WriteLine("  SitemapReaderSampleApp <url> --recursive");
    Console.WriteLine("  SitemapReaderSampleApp --url <url> --recursive");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  -h, --help, /?        Show this help.");
    Console.WriteLine("  -u, --url <url>       Sitemap URL to parse.");
    Console.WriteLine("  -r, --recursive       Recursively parse nested sitemap indexes.");
}
