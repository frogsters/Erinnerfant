using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards the personal "Du" tone, the mascot name Eli and intact format placeholders of all UI texts (issue #130).
/// </summary>
public sealed partial class Issue130DuToneTests
{
    /// <summary>
    /// Texts in which a capitalized "Sie" is a pronoun for a thing or person in the third person, not a formal address.
    /// </summary>
    private static readonly HashSet<string> ThirdPersonSieAllowlist = new(StringComparer.Ordinal)
    {
        "FeaturePackageAiHelperNote", // "Sie arbeiten nur über den Erinnerfant-Server" (die KI-Helfer)
        "DiceQuizNotRecognized", // "Sie zählt diesmal nicht" (die Antwort)
        "ContactsBookSettingsDescription", // "Sie ist im Seitenmenü … erreichbar" (die Seite)
    };

    /// <summary>Texts that still name the comic figure Hugo of the game "Finde Hugo", which is not the mascot.</summary>
    private static readonly HashSet<string> HugoGameNames = new(StringComparer.Ordinal)
    {
        "FindHugoTitle",
        "GamesFindHugoTitle",
        "OpenGameFindHugoFormat",
    };

    [Fact]
    public void ResxValues_ContainNoFormalAddress()
    {
        var formal = FormalAddress();
        var offenders = Texts()
            .Where(t => formal.IsMatch(t.Value) && !ThirdPersonSieAllowlist.Contains(t.Key))
            .Select(t => $"{t.Key}: {t.Value}")
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void ThirdPersonSieAllowlist_OnlyNamesExistingTextsThatContainSie()
    {
        var texts = Texts();
        Assert.All(ThirdPersonSieAllowlist, key =>
        {
            Assert.True(texts.ContainsKey(key), key);
            Assert.Contains("Sie", texts[key], StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ResxValues_NameTheMascotEliAndNotHugoOrErinnerfant()
    {
        var texts = Texts();
        var hugo = texts.Where(t => t.Value.Contains("Hugo", StringComparison.Ordinal) && !HugoGameNames.Contains(t.Key)).ToList();
        Assert.Empty(hugo);

        var oldMascotName = OldMascotName();
        Assert.DoesNotContain(texts, t => oldMascotName.IsMatch(t.Value));
        Assert.Contains("Eli", texts["SetupWelcomeEliDescription"], StringComparison.Ordinal);
        Assert.StartsWith("Eli ist", texts["TamagotchiStatusHappy"], StringComparison.Ordinal);
    }

    [Fact]
    public void ResxValues_HaveValidFormatStringsThatFormatWithTheirArguments()
    {
        var failures = new List<string>();
        foreach (var (key, value) in Texts())
        {
            var indexes = PlaceholderIndex().Matches(value).Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)).ToList();
            if (indexes.Count == 0)
            {
                continue;
            }

            var args = Enumerable.Range(0, indexes.Max() + 1).Select(i => (object)(i + 1)).ToArray();
            try
            {
                _ = string.Format(CultureInfo.GetCultureInfo("de-DE"), value, args);
            }
            catch (FormatException ex)
            {
                failures.Add($"{key}: {ex.Message}");
            }
        }

        Assert.Empty(failures);
    }

    [Fact]
    public void ResxValues_KeepTheSamePlaceholdersAsBeforeTheRewrite()
    {
        // Spot checks of format strings touched by the rewrite (issue #130).
        var texts = Texts();
        Assert.Contains("{0}", texts["DashboardMissedCallsFormat"], StringComparison.Ordinal);
        Assert.Contains("{0}", texts["TamagotchiFeedIntroFormat"], StringComparison.Ordinal);
        Assert.Contains("{0}", texts["EmergencyTestSmsFailedWithCodeFormat"], StringComparison.Ordinal);
    }

    private static Dictionary<string, string> Texts() =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Strings", "AppResources.resx"))
            .Root!
            .Elements("data")
            .ToDictionary(e => (string)e.Attribute("name")!, e => e.Element("value")?.Value ?? string.Empty, StringComparer.Ordinal);

    [GeneratedRegex(@"\b(Sie|Ihr|Ihre|Ihren|Ihrem|Ihrer|Ihres|Ihnen)\b|\b\w+en Sie\b")]
    private static partial Regex FormalAddress();

    [GeneratedRegex(@"(?<![\w-])(der|den|dem|des|Der|Den|Dem|Des) Erinnerfant(?![\w-])")]
    private static partial Regex OldMascotName();

    [GeneratedRegex(@"\{(\d+)(?:[,:][^}]*)?\}")]
    private static partial Regex PlaceholderIndex();
}
