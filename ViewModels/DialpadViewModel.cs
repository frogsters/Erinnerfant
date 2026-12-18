using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Dialpad of the phone page (issue #97): big keys, the formatted number, the contact it belongs to and contacts matching the
/// digits typed so far.
/// </summary>
public sealed partial class DialpadViewModel : ViewModelBase
{
    /// <summary>Maximum number of contacts suggested while typing.</summary>
    public const int MaxSuggestions = 3;

    private readonly IPhoneCallLauncher _launcher;
    private readonly IPhonebookService _phonebook;
    private readonly IPhoneNumberFormatter _formatter;
    private IReadOnlyList<PhonebookEntry> _entries = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNumber), nameof(DisplayNumber))]
    private string number = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMatchedName))]
    private string? matchedName;

    [ObservableProperty]
    private bool hasSuggestions;

    /// <summary>
    /// Initializes a new instance of the <see cref="DialpadViewModel"/> class.
    /// </summary>
    public DialpadViewModel(
        IPhoneCallLauncher launcher,
        IPhonebookService phonebook,
        IPhoneNumberFormatter formatter,
        ILogger<DialpadViewModel> logger)
        : base(logger)
    {
        _launcher = launcher;
        _phonebook = phonebook;
        _formatter = formatter;
    }

    /// <summary>Gets a value indicating whether a number was typed.</summary>
    public bool HasNumber => Number.Length > 0;

    /// <summary>Gets the typed number formatted for reading.</summary>
    public string DisplayNumber => HasNumber ? _formatter.Format(Number) : string.Empty;

    /// <summary>Gets a value indicating whether the typed number belongs to a contact.</summary>
    public bool HasMatchedName => !string.IsNullOrEmpty(MatchedName);

    /// <summary>Gets the contacts matching the typed digits.</summary>
    public ObservableCollection<DialSuggestionViewModel> Suggestions { get; } = new();

    /// <summary>
    /// Reads the address book again for the live lookup if the contacts may be read; never asks for the permission and never
    /// throws.
    /// </summary>
    public async Task LoadAsync()
    {
        _uiContext ??= SynchronizationContext.Current;
        if (!_observing)
        {
            // A cached phonebook may be updated in the background (issue #146); the lookup then uses the new entries.
            _observing = true;
            _phonebook.Changed += OnPhonebookChanged;
        }

        try
        {
            _entries = _phonebook.HasReadAccess ? await _phonebook.GetEntriesAsync().ConfigureAwait(false) : [];
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Reading the phonebook for the dialpad failed");
            _entries = [];
        }

        if (_uiContext is { } ui && ui != SynchronizationContext.Current)
        {
            ui.Post(_ => UpdateLookup(), null);
            return;
        }

        UpdateLookup();
    }

    private bool _observing;
    private SynchronizationContext? _uiContext;

    private void OnPhonebookChanged(object? sender, EventArgs e)
    {
        if (_uiContext is { } ui && ui != SynchronizationContext.Current)
        {
            ui.Post(_ => ReloadAfterChange(), null);
            return;
        }

        ReloadAfterChange();
    }

    private void ReloadAfterChange() =>
        _ = LoadAsync().ContinueWith(
            t => Logger.LogWarning(t.Exception, "Updating the dialpad after a phonebook change failed"),
            TaskContinuationOptions.OnlyOnFaulted);

    /// <summary>Shows <paramref name="text"/> on the dialpad, keeping only the characters a number can have.</summary>
    public void SetNumber(string? text) => Number = DialRequest.ToDialpadText(text);

    /// <summary>Types one key: a digit, <c>*</c>, <c>#</c>, or <c>+</c> at the start.</summary>
    [RelayCommand]
    private void Press(string? key)
    {
        if (key is not { Length: 1 } || Number.Length >= PhonebookValidation.MaxNumberLength)
        {
            return;
        }

        var c = key[0];
        if (char.IsAsciiDigit(c) || c is '*' or '#' || (c == '+' && Number.Length == 0))
        {
            Number += key;
        }
    }

    [RelayCommand]
    private void Backspace()
    {
        if (HasNumber)
        {
            Number = Number[..^1];
        }
    }

    [RelayCommand]
    private void Clear() => Number = string.Empty;

    /// <summary>Calls the typed number through the shared call launcher, which uses the own call screen where possible.</summary>
    [RelayCommand]
    private async Task CallAsync()
    {
        if (!HasNumber)
        {
            return;
        }

        ErrorMessage = null;
        if (!await _launcher.CallAsync(Number))
        {
            ErrorMessage = AppResources.DialpadCallFailed;
        }
    }

    partial void OnNumberChanged(string value)
    {
        ErrorMessage = null;
        UpdateLookup();
    }

    private void UpdateLookup()
    {
        var digits = Number.Count(char.IsAsciiDigit);
        var match = digits >= ContactPickerSearch.MinPhoneDigits ? _phonebook.FindByNumber(Number) : null;
        MatchedName = match?.DisplayName;

        Suggestions.Clear();
        if (match is null && digits >= ContactPickerSearch.MinPhoneDigits && _entries.Count > 0)
        {
            var typedDigits = new string(Number.Where(char.IsAsciiDigit).ToArray()).TrimStart('0');
            foreach (var entry in ContactPickerSearch.Find(_entries, Number, MaxSuggestions).Contacts)
            {
                var matching = entry.PhoneNumbers.FirstOrDefault(n => Digits(n).Contains(typedDigits, StringComparison.Ordinal))
                    ?? entry.PhoneNumbers.FirstOrDefault();
                if (matching is not null)
                {
                    Suggestions.Add(new DialSuggestionViewModel(entry.DisplayName, matching, _formatter.Format(matching), Pick, entry.PhotoUri));
                }
            }
        }

        HasSuggestions = Suggestions.Count > 0;
    }

    private void Pick(DialSuggestionViewModel suggestion) => SetNumber(suggestion.Number);

    private static string Digits(string text) => new(text.Where(char.IsAsciiDigit).ToArray());
}
