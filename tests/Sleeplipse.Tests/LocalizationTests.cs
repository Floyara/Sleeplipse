using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace Sleeplipse.Tests;

public class LocalizationTests
{
    private const string Prefix = "Sleeplipse.Languages.", Extension = ".json";

    private static readonly Dictionary<string, Dictionary<string, string>> Tables = Load();

    public static TheoryData<string> Codes => new(Tables.Keys);

    [Theory]
    [MemberData(nameof(Codes))]
    public void Every_language_is_complete(string code)
    {
        var english = Tables["en"];
        var table = Tables[code];
        Assert.Equal(english.Keys, table.Keys); // in the same order, so that two files are easy to compare
        Assert.All(table, text => Assert.False(string.IsNullOrWhiteSpace(text.Value), text.Key));
        Assert.All(table, text => Assert.Equal(Placeholders(english[text.Key]), Placeholders(text.Value)));
    }

    [Fact]
    public void Every_text_is_used_and_every_used_text_exists()
    {
        string code = string.Join("\n", Directory
            .EnumerateFiles(Path.Combine(FindRoot(), "src", "Sleeplipse"), "*.cs", SearchOption.AllDirectories)
            .Select(File.ReadAllText));
        // T("key") uses a text; T("at." + id) uses all texts that begin so.
        var keys = Regex.Matches(code, """\bT\("([\w.]+)"(\s*\+)?""").ToLookup(match => match.Groups[2].Success, match => match.Groups[1].Value);
        var words = Regex.Matches(code, "\"([\\w.]+)\"").Select(match => match.Groups[1].Value).ToHashSet();

        Assert.All(keys[false], key => Assert.True(Tables["en"].ContainsKey(key), key));
        Assert.All(keys[true], start => Assert.Contains(Tables["en"].Keys, key => key.StartsWith(start, StringComparison.Ordinal)));
        Assert.All(Tables["en"].Keys, key => Assert.True(words.Contains(key) || keys[true].Any(start => key.StartsWith(start, StringComparison.Ordinal)), key));
    }

    [Fact]
    public void Every_theme_has_a_name() =>
        Assert.All(Palette.All, palette => Assert.True(Tables["en"].ContainsKey("theme." + palette.Id), palette.Id));

    [Fact]
    public void The_app_reads_the_same_tables()
    {
        Assert.Equal(Tables.Count, Strings.Languages.Count);
        Assert.All(Tables, table => Assert.Equal(table.Value["name"], Strings.LanguageName(table.Key)));
    }

    private static string Placeholders(string text) => string.Join(" ", Regex.Matches(text, @"\{\w+\}").Select(match => match.Value).Order());

    private static Dictionary<string, Dictionary<string, string>> Load()
    {
        var resources = Assembly.GetExecutingAssembly();
        return resources.GetManifestResourceNames()
            .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal))
            .ToDictionary(name => name[Prefix.Length..^Extension.Length], name =>
            {
                using var stream = resources.GetManifestResourceStream(name);
                return JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
            });
    }

    private static string FindRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "Sleeplipse.sln"))) folder = folder.Parent;
        return folder?.FullName ?? throw new DirectoryNotFoundException("Sleeplipse.sln was not found above the tests");
    }
}
