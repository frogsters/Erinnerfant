using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Emergency;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The red help button of the start page: a tap starts a short undo countdown; unless it is cancelled, the
/// position then goes to all admin contacts and a calm confirmation tells the senior that help was requested.
/// </summary>
public partial class EmergencyHelpViewModel : ViewModelBase
{
    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(1);

    private readonly IEmergencyHelpService _help;
    private readonly TimeProvider _timeProvider;
    private CancellationTokenSource? _countdown;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle), nameof(IsCountingDown), nameof(IsSending), nameof(HasConfirmation))]
    private EmergencyHelpState state;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountdownText))]
    private int remainingSeconds;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasConfirmation))]
    private string? confirmationText;

    [ObservableProperty]
    private bool isSent;

    /// <summary>
    /// Initializes a new instance of the <see cref="EmergencyHelpViewModel"/> class.
    /// </summary>
    public EmergencyHelpViewModel(IEmergencyHelpService help, TimeProvider timeProvider, ILogger<EmergencyHelpViewModel> logger)
        : base(logger)
    {
        _help = help;
        _timeProvider = timeProvider;
    }

    /// <summary>Gets a value indicating whether the help button is shown.</summary>
    public bool IsIdle => State is EmergencyHelpState.Idle or EmergencyHelpState.Done;

    /// <summary>Gets a value indicating whether the undo countdown runs.</summary>
    public bool IsCountingDown => State == EmergencyHelpState.Countdown;

    /// <summary>Gets a value indicating whether the request is being sent.</summary>
    public bool IsSending => State == EmergencyHelpState.Sending;

    /// <summary>Gets a value indicating whether a confirmation or cancellation note is shown.</summary>
    public bool HasConfirmation => IsIdle && !string.IsNullOrEmpty(ConfirmationText);

    /// <summary>Gets the countdown text, e.g. "Hilferuf wird in 5 Sekunden gesendet.".</summary>
    public string CountdownText => EmergencyHelpPresentation.GetCountdownText(RemainingSeconds);

    /// <summary>Sends help requests again that were kept offline. Never throws.</summary>
    public Task RetryQueuedAsync() => _help.RetryQueuedAsync();

    /// <summary>
    /// Starts the undo countdown and sends the help request when it ends. Taps during a running request are ignored.
    /// </summary>
    [RelayCommand]
    private async Task RequestHelpAsync()
    {
        if (State is EmergencyHelpState.Countdown or EmergencyHelpState.Sending)
        {
            return;
        }

        using var countdown = new CancellationTokenSource();
        _countdown = countdown;
        ConfirmationText = null;
        IsSent = false;
        State = EmergencyHelpState.Countdown;
        Logger.LogInformation("Help button pressed, undo window {UndoWindow}", _help.UndoWindow);
        try
        {
            await CountDownAsync(countdown.Token);
        }
        catch (OperationCanceledException)
        {
            Logger.LogInformation("Help request cancelled during the undo window");
            ConfirmationText = AppResources.EmergencyCancelled;
            State = EmergencyHelpState.Idle;
            return;
        }
        finally
        {
            _countdown = null;
        }

        State = EmergencyHelpState.Sending;
        await RunSafeAsync(async () =>
        {
            var result = await _help.SendHelpAsync();
            IsSent = result.Dispatch.Status == EmergencyAlertStatus.Sent;
            ConfirmationText = EmergencyHelpPresentation.GetConfirmation(result);
        });

        ConfirmationText ??= AppResources.EmergencyFailed;
        State = EmergencyHelpState.Done;
    }

    /// <summary>Cancels the help request while the undo countdown runs; nothing is sent.</summary>
    [RelayCommand]
    private void Cancel() => _countdown?.Cancel();

    /// <summary>Hides the confirmation again.</summary>
    [RelayCommand]
    private void Dismiss()
    {
        ConfirmationText = null;
        IsSent = false;
        State = EmergencyHelpState.Idle;
    }

    /// <summary>Counts the undo window down in whole seconds against the clock, so timer delays never extend it.</summary>
    private async Task CountDownAsync(CancellationToken cancellationToken)
    {
        var deadline = _timeProvider.GetUtcNow() + _help.UndoWindow;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var remaining = deadline - _timeProvider.GetUtcNow();
            if (remaining <= TimeSpan.Zero)
            {
                RemainingSeconds = 0;
                return;
            }

            RemainingSeconds = (int)Math.Ceiling(remaining.TotalSeconds);
            var step = remaining - TimeSpan.FromSeconds(RemainingSeconds - 1);
            await Task.Delay(step > TimeSpan.Zero && step <= Tick ? step : Tick, _timeProvider, cancellationToken);
        }
    }
}
