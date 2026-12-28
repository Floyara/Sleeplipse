using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization.Json;

namespace Sleeplipse;

/// <summary>
/// The texts of the interface. Each language is a file Languages/&lt;code&gt;.json embedded into the exe, so adding
/// one more language only takes one more file.
/// </summary>
internal static class Strings
{
    private const string Prefix = "Sleeplipse.Languages.", Extension = ".json", Fallback = "en";

    private static readonly Assembly Resources = typeof(Strings).Assembly;
    private static readonly Dictionary<string, Dictionary<string, string>> Tables = Resources.GetManifestResourceNames()
        .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal))
        .ToDictionary(name => name.Substring(Prefix.Length, name.Length - Prefix.Length - Extension.Length), Load);

    private static string language = Choose();

    /// <summary>Codes with the names of the languages in themselves, sorted by name.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> Languages { get; } = Tables
        .Select(table => new KeyValuePair<string, string>(table.Key, table.Value["name"]))
        .OrderBy(pair => pair.Value, StringComparer.InvariantCulture)
        .ToArray();

    public static string Language
    {
        get => language;
        set => Settings.Language = language = value;
    }

    public static string LanguageName(string code) => Tables[code]["name"];

    /// <summary>Segoe UI has no CJK characters, and Windows would take them from different fonts.</summary>
    public static string FontFor(string code) => code switch
    {
        "ja" => "Yu Gothic UI",
        "ko" => "Malgun Gothic",
        "zh" => "Microsoft YaHei UI",
        _ => "Segoe UI",
    };

    public static string T(string key) => Tables[language][key];

    public static string T(string key, params object[] values) => string.Format(CultureInfo.CurrentCulture, T(key), values);

    // The language from the settings, or else the one of Windows.
    private static string Choose()
    {
        string[] wanted = { Settings.Language, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName };
        return wanted.FirstOrDefault(code => code != null && Tables.ContainsKey(code)) ?? Fallback;
    }

    private static Dictionary<string, string> Load(string resource)
    {
        var settings = new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true };
        var serializer = new DataContractJsonSerializer(typeof(Dictionary<string, string>), settings);
        using var stream = Resources.GetManifestResourceStream(resource);
        return (Dictionary<string, string>)serializer.ReadObject(stream);
    }
}
