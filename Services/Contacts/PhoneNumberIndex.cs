namespace Erinnerfant.Services.Contacts;

/// <summary>
/// A set of phone numbers that answers in constant time whether it holds the same line as a given number (issue #146),
/// instead of comparing the number with every stored one.
/// </summary>
/// <remarks>
/// Two numbers are the same line if <see cref="PhoneNumberMatcher.AreSame"/> says so: both have at least
/// <see cref="PhoneNumberMatcher.MatchKeyLength"/> significant digits and the shorter one is a suffix of the longer one.
/// The index therefore keeps the significant digits of every stored number and all their suffixes of at least
/// <see cref="PhoneNumberMatcher.MatchKeyLength"/> digits. With <c>includeExactText</c> a number written exactly the same
/// is found too, as the duplicate checks of the contacts page do.
/// </remarks>
public sealed class PhoneNumberIndex
{
    private readonly HashSet<string> _digits = new(StringComparer.Ordinal);
    private readonly HashSet<string> _suffixes = new(StringComparer.Ordinal);
    private readonly HashSet<string>? _texts;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhoneNumberIndex"/> class.
    /// </summary>
    /// <param name="includeExactText">Also finds a number whose trimmed text is stored exactly, even if it is too short to match.</param>
    public PhoneNumberIndex(bool includeExactText = false)
    {
        _texts = includeExactText ? new HashSet<string>(StringComparer.Ordinal) : null;
    }

    /// <summary>Adds a number; blank numbers are ignored.</summary>
    public void Add(string? number)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            return;
        }

        _texts?.Add(number.Trim());
        if (PhoneNumberMatcher.GetSignificantDigits(number) is { } digits)
        {
            _digits.Add(digits);
            for (var length = PhoneNumberMatcher.MatchKeyLength; length <= digits.Length; length++)
            {
                _suffixes.Add(digits[^length..]);
            }
        }
    }

    /// <summary>Adds several numbers.</summary>
    public void AddRange(IEnumerable<string> numbers)
    {
        ArgumentNullException.ThrowIfNull(numbers);
        foreach (var number in numbers)
        {
            Add(number);
        }
    }

    /// <summary>Gets a value indicating whether the index holds the same line as <paramref name="number"/>.</summary>
    public bool Contains(string? number)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            return false;
        }

        if (_texts is not null && _texts.Contains(number.Trim()))
        {
            return true;
        }

        if (PhoneNumberMatcher.GetSignificantDigits(number) is not { } digits)
        {
            return false;
        }

        // A stored number ends with the query, or the query ends with a stored number.
        if (_suffixes.Contains(digits))
        {
            return true;
        }

        for (var length = PhoneNumberMatcher.MatchKeyLength; length < digits.Length; length++)
        {
            if (_digits.Contains(digits[^length..]))
            {
                return true;
            }
        }

        return false;
    }
}
