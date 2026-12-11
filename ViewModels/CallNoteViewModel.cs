using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model capturing what a phone call was about, by voice or text, for a call from the call log
/// or for a call entered manually; the note is saved as an <see cref="EventSource.CallLog"/> event.
/// </summary>
public partial class CallNoteViewModel : ViewModelBase, IQueryAttributable
{
    private const string CallRecordIdParameter = "callRecordId";
    private const string StartVoiceInputParameter = "startVoiceInput";
    private static readonly TimeSpan SavedConfirmationDelay = TimeSpan.FromSeconds(1.5);

    private readonly ICallLogService _callLog;
    private readonly IPersonRepository _people;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _timeProvider;
    private Guid? _callRecordId;
    private bool _startVoiceInput;
    private Guid _selectedPersonId;
    private CallDirection _direction = CallDirection.Incoming;
    private bool _isLoaded;

    [ObservableProperty]
    private string headline = AppResources.CallNoteManualHeadline;

    [ObservableProperty]
    private string? callDetail;

    [ObservableProperty]
    private string? callGlyph;

    [ObservableProperty]
    private bool isManual = true;

    [ObservableProperty]
    private ChoiceGroupViewModel? personGroup;

    [ObservableProperty]
    private ChoiceGroupViewModel? directionGroup;

    [ObservableProperty]
    private bool showContactName;

    [ObservableProperty]
    private string contactName = string.Empty;

    [ObservableProperty]
    private string? existingNote;

    [ObservableProperty]
    private string noteText = string.Empty;

    [ObservableProperty]
    private string statusMessage = AppResources.CallNoteQuestion;

    [ObservableProperty]
    private bool canSave;

    /// <summary>
    /// Initializes a new instance of the <see cref="CallNoteViewModel"/> class.
    /// </summary>
    public CallNoteViewModel(
        ICallLogService callLog,
        IPersonRepository people,
        VoiceInputViewModel voice,
        INavigationService navigation,
        TimeProvider timeProvider,
        ILogger<CallNoteViewModel> logger)
        : base(logger)
    {
        _callLog = callLog;
        _people = people;
        _navigation = navigation;
        _timeProvider = timeProvider;
        Voice = voice;
    }

    /// <summary>Gets the speech input behind the microphone button.</summary>
    public VoiceInputViewModel Voice { get; }

    /// <summary>Gets a value indicating whether an earlier note exists.</summary>
    public bool HasExistingNote => !string.IsNullOrEmpty(ExistingNote);

    /// <summary>Gets a value indicating whether call details are shown below the headline.</summary>
    public bool HasCallDetail => !string.IsNullOrEmpty(CallDetail);

    /// <summary>Creates the navigation parameters for a note on the processed call <paramref name="callRecordId"/>.</summary>
    /// <param name="callRecordId">The call, see <see cref="CallRecord.Id"/>.</param>
    /// <param name="startVoiceInput">Whether listening starts right away, e.g. after tapping the notification.</param>
    public static IDictionary<string, object> CreateParameters(Guid callRecordId, bool startVoiceInput) =>
        new Dictionary<string, object>
        {
            [CallRecordIdParameter] = callRecordId,
            [StartVoiceInputParameter] = startVoiceInput
        };

    /// <summary>Creates the navigation parameters for a call entered manually.</summary>
    public static IDictionary<string, object> CreateManualParameters() => new Dictionary<string, object>();

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        // Values arrive typed from code and as strings from a route, e.g. the call note hint card (issue #33).
        _callRecordId = query.TryGetValue(CallRecordIdParameter, out var id) ? id switch
        {
            Guid callRecordId => callRecordId,
            string text when Guid.TryParse(text, out var parsed) => parsed,
            _ => null
        } : null;
        _startVoiceInput = query.TryGetValue(StartVoiceInputParameter, out var start)
            && (start is true || (start is string flag && bool.TryParse(flag, out var startNow) && startNow));
        _isLoaded = false;
    }

    /// <summary>Loads the call and the people to choose from; starts listening if requested.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        Voice.RefreshAvailability();
        if (_isLoaded)
        {
            return;
        }

        await RunSafeAsync(LoadCallAsync);
        if (_startVoiceInput && CanSave && Voice.IsAvailable)
        {
            _startVoiceInput = false;
            await RunSafeAsync(ListenAsync);
        }
    }

    [RelayCommand]
    private Task SaveAsync() => RunSafeAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(NoteText))
        {
            StatusMessage = AppResources.CallNoteTextRequired;
            return;
        }

        var personId = _selectedPersonId == Guid.Empty ? (Guid?)null : _selectedPersonId;
        if (_callRecordId is { } callRecordId)
        {
            await _callLog.SaveCallNoteAsync(callRecordId, personId, NoteText);
        }
        else
        {
            if (personId is null && string.IsNullOrWhiteSpace(ContactName))
            {
                StatusMessage = AppResources.CallNoteContactRequired;
                return;
            }

            await _callLog.SaveManualCallNoteAsync(new ManualCallNote(personId, ContactName, _direction, NoteText));
        }

        CanSave = false;
        StatusMessage = AppResources.CallNoteSaved;
        await Task.Delay(SavedConfirmationDelay);
        await _navigation.GoBackAsync();
    });

    /// <summary>Starts listening, or stops it when already listening.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ToggleVoiceInputAsync()
    {
        if (Voice.IsListening)
        {
            Voice.Stop();
            return;
        }

        await RunSafeAsync(ListenAsync);
    }

    partial void OnExistingNoteChanged(string? value) => OnPropertyChanged(nameof(HasExistingNote));

    partial void OnCallDetailChanged(string? value) => OnPropertyChanged(nameof(HasCallDetail));

    private async Task LoadCallAsync()
    {
        Person? matched = null;
        if (_callRecordId is { } callRecordId)
        {
            var draft = await _callLog.GetCallNoteDraftAsync(callRecordId);
            if (draft is null)
            {
                Logger.LogWarning("Call {CallRecordId} not found", callRecordId);
                ErrorMessage = AppResources.CallNoteNotFound;
                CanSave = false;
                return;
            }

            matched = draft.Person ?? await _callLog.FindPersonAsync(draft.Call.ContactName);
            IsManual = false;
            Headline = string.Format(
                AppResources.CallNotificationTitleFormat,
                CallerNames.Resolve(matched?.Name, draft.Call.ContactName, draft.Call.PhoneNumber));
            CallDetail = draft.Call.IsManual
                ? null
                : CallPresentation.FormatDetail(draft.Call.TimestampUtc, draft.Call.DurationSeconds, _timeProvider);
            CallGlyph = CallPresentation.GetGlyph(draft.Call.Direction);
            ExistingNote = draft.ExistingNote is null ? null : string.Format(AppResources.CallNoteExistingFormat, draft.ExistingNote);
        }
        else
        {
            IsManual = true;
            Headline = AppResources.CallNoteManualHeadline;
            CallGlyph = Icons.Call;
            DirectionGroup = new ChoiceGroupViewModel(
                AppResources.CallNoteDirectionTitle,
                _direction,
                new[]
                {
                    new Choice(AppResources.CallNoteDirectionIncoming, CallDirection.Incoming, CallPresentation.GetGlyph(CallDirection.Incoming)),
                    new Choice(AppResources.CallNoteDirectionOutgoing, CallDirection.Outgoing, CallPresentation.GetGlyph(CallDirection.Outgoing))
                },
                value => _direction = (CallDirection)value);
        }

        await LoadPeopleAsync(matched);
        CanSave = true;
        _isLoaded = true;
    }

    private async Task LoadPeopleAsync(Person? matched)
    {
        // The primary user is the one on the phone, so only the other people are offered.
        var people = (await _people.GetPeopleAsync()).Where(p => !p.IsPrimaryUser).ToList();
        _selectedPersonId = matched?.Id ?? Guid.Empty;

        var choices = people
            .Select(p => new Choice(p.Name, p.Id))
            .Append(new Choice(AppResources.CallNoteOtherPerson, Guid.Empty))
            .ToArray();
        PersonGroup = new ChoiceGroupViewModel(AppResources.CallNotePersonTitle, _selectedPersonId, choices, value =>
        {
            _selectedPersonId = (Guid)value;
            UpdateContactNameVisibility();
        });
        UpdateContactNameVisibility();
    }

    private void UpdateContactNameVisibility() => ShowContactName = IsManual && _selectedPersonId == Guid.Empty;

    private async Task ListenAsync()
    {
        if (!await Voice.RequestPermissionsAsync())
        {
            StatusMessage = AppResources.VoiceMicrophoneDenied;
            return;
        }

        StatusMessage = AppResources.VoiceListening;
        var status = await Voice.ListenAsync(NoteText, text => NoteText = text);
        StatusMessage = status switch
        {
            VoiceInputStatus.Recognized => AppResources.CallNoteVoiceRecognized,
            VoiceInputStatus.NotRecognized => AppResources.VoiceNotRecognized,
            _ => AppResources.CallNoteQuestion
        };
    }
}
