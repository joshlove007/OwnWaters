using System.Globalization;
using System.Text;

// These tests are about culture-aware comparison, so they use it on purpose.
#pragma warning disable CA1309

namespace OwnWaters.UI.Tests;

/// <summary>The library runs with ICU, as HomePort does, so names with accents compare the way people expect.</summary>
public sealed class GlobalizationTests
{
    private const string Precomposed = "Ren\u00e9e";   // é as one character
    private const string Decomposed = "Rene\u0301e";   // e followed by a combining acute accent

    [Fact]
    public void Icu_is_loaded()
    {
        Assert.False(IsInvariantMode(), "The tests must run with InvariantGlobalization off.");
        Assert.Equal("en-US", CultureInfo.GetCultureInfo("en-US").CompareInfo.Name);
    }

    [Fact]
    public void Both_spellings_of_an_accent_are_the_same_text_after_normalizing()
    {
        Assert.NotEqual(Precomposed, Decomposed, StringComparer.Ordinal);
        Assert.Equal(Precomposed.Normalize(NormalizationForm.FormC), Decomposed.Normalize(NormalizationForm.FormC), StringComparer.Ordinal);
        Assert.Equal(0, string.Compare(Precomposed, Decomposed, CultureInfo.InvariantCulture, CompareOptions.None));
    }

    [Fact]
    public void Ignoring_case_and_accents_matches_the_plain_spelling()
    {
        // Invariant mode compares ordinally here and returns non-zero, so this only passes with ICU.
        Assert.Equal(0, string.Compare("Ren\u00e9e", "RENEE", CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace));
    }

    [Fact]
    public void Accented_names_sort_next_to_their_plain_letter()
    {
        string[] names = ["Zo\u00eb", "\u00c9mile", "Adam", "Eve"];

        Array.Sort(names, StringComparer.Create(CultureInfo.GetCultureInfo("en-US"), ignoreCase: true));

        Assert.Equal(["Adam", "\u00c9mile", "Eve", "Zo\u00eb"], names);
    }

    private static bool IsInvariantMode() =>
        AppContext.TryGetSwitch("System.Globalization.Invariant", out var invariant) && invariant;
}
