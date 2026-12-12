namespace Erinnerfant.Services.Matching;

/// <summary>Reads digits and German number words from 0 to 100 (issue #35), e.g. "drei", "zwo" or "einundzwanzig".</summary>
public static class GermanNumbers
{
    private static readonly Dictionary<string, int> Words = new(StringComparer.Ordinal)
    {
        ["null"] = 0,
        ["eins"] = 1,
        ["ein"] = 1,
        ["eine"] = 1,
        ["zwei"] = 2,
        ["zwo"] = 2,
        ["drei"] = 3,
        ["vier"] = 4,
        ["fuenf"] = 5,
        ["funf"] = 5,
        ["sechs"] = 6,
        ["sieben"] = 7,
        ["acht"] = 8,
        ["neun"] = 9,
        ["zehn"] = 10,
        ["elf"] = 11,
        ["zwoelf"] = 12,
        ["zwolf"] = 12,
        ["dreizehn"] = 13,
        ["vierzehn"] = 14,
        ["fuenfzehn"] = 15,
        ["sechzehn"] = 16,
        ["siebzehn"] = 17,
        ["achtzehn"] = 18,
        ["neunzehn"] = 19,
        ["zwanzig"] = 20,
        ["dreissig"] = 30,
        ["vierzig"] = 40,
        ["fuenfzig"] = 50,
        ["sechzig"] = 60,
        ["siebzig"] = 70,
        ["achtzig"] = 80,
        ["neunzig"] = 90,
        ["hundert"] = 100,
        ["einhundert"] = 100
    };

    /// <summary>Gets a value indicating whether a match-key token is an article that may also mean one.</summary>
    public static bool IsArticle(string token) => token is "ein" or "eine";

    /// <summary>Reads one match-key token (see <see cref="TextNormalizer.Tokenize"/>) as a number.</summary>
    public static bool TryParse(string token, out int value)
    {
        value = 0;
        if (string.IsNullOrEmpty(token))
        {
            return false;
        }

        if (token.All(char.IsAsciiDigit))
        {
            return token.Length <= 9 && int.TryParse(token, out value);
        }

        if (Words.TryGetValue(token, out value))
        {
            return true;
        }

        var und = token.IndexOf("und", StringComparison.Ordinal);
        if (und > 0
            && Words.TryGetValue(token[..und], out var unit) && unit is >= 1 and <= 9
            && Words.TryGetValue(token[(und + 3)..], out var tens) && tens is >= 20 and <= 90 && tens % 10 == 0)
        {
            value = tens + unit;
            return true;
        }

        return false;
    }
}
