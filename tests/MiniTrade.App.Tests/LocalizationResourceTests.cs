using System.IO;
using System.Xml.Linq;

namespace MiniTrade.App.Tests;

public sealed class LocalizationResourceTests
{
    [Fact]
    public void EnglishAndArabicDictionaries_HaveExactKeyParityAndNonEmptyValues()
    {
        var enPath = FindResourceFile("Strings.en.xaml");
        var arPath = FindResourceFile("Strings.ar.xaml");

        var enEntries = LoadEntries(enPath);
        var arEntries = LoadEntries(arPath);

        var missingInAr = enEntries.Keys.Except(arEntries.Keys).ToList();
        var missingInEn = arEntries.Keys.Except(enEntries.Keys).ToList();

        Assert.Empty(missingInAr);
        Assert.Empty(missingInEn);
        Assert.All(enEntries.Values, v => Assert.False(string.IsNullOrWhiteSpace(v)));
        Assert.All(arEntries.Values, v => Assert.False(string.IsNullOrWhiteSpace(v)));
    }

    private static string FindResourceFile(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "MiniTrade.App", "Resources", "Strings", fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException($"Could not locate {fileName} from {AppContext.BaseDirectory}.");
    }

    private static Dictionary<string, string> LoadEntries(string path)
    {
        var doc = XDocument.Load(path);
        XNamespace xNs = "http://schemas.microsoft.com/winfx/2006/xaml";

        return doc.Root!
            .Elements()
            .ToDictionary(
                e => e.Attribute(xNs + "Key")!.Value,
                e => e.Value);
    }
}
