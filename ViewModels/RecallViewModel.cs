using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Recall;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model asking the due recall questions one at a time and recording the self-assessment.
/// </summary>
public partial class RecallViewModel : ViewModelBase
{
    private readonly IRecallService _recallService;
    private readonly INavigationService _navigation;
    private readonly Queue<RecallItem> _pending = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCurrent))]
    [NotifyCanExecuteChangedFor(nameof(RateCommand))]
    private RecallItem? current;

    [ObservableProperty]
    private string question = AppResources.RecallQuestion;

    [ObservableProperty]
    private string hint = string.Empty;

    [ObservableProperty]
    private string remainingText = string.Empty;

    [ObservableProperty]
    private bool showAnswer;

    /// <summary>
    /// Initializes a new instance of the <see cref="RecallViewModel"/> class.
    /// </summary>
    public RecallViewModel(
        IRecallService recallService,
        INavigationService navigation,
        ILogger<RecallViewModel> logger)
        : base(logger)
    {
        _recallService = recallService;
        _navigation = navigation;
    }

    /// <summary>Gets a value indicating whether a question is currently shown.</summary>
    public bool HasCurrent => Current is not null;

    /// <summary>Loads all due recall items.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        _pending.Clear();
        foreach (var item in await _recallService.GetDueItemsAsync())
        {
            _pending.Enqueue(item);
        }

        ShowNext(finishedText: AppResources.RecallNothingDue, finishedHint: AppResources.RecallNothingDueHint);
    });

    [RelayCommand]
    private void RevealAnswer() => ShowAnswer = true;

    /// <summary>Records the self-assessment for the current question and moves on.</summary>
    [RelayCommand(CanExecute = nameof(HasCurrent))]
    private Task RateAsync(RecallResult result) => RunSafeAsync(async () =>
    {
        if (Current is null)
        {
            return;
        }

        await _recallService.RecordResultAsync(Current.Task, result);
        ShowNext(finishedText: AppResources.RecallAllDone, finishedHint: string.Empty);
    });

    [RelayCommand]
    private Task BackToMainAsync() => _navigation.GoToAsync(Routes.Main);

    private void ShowNext(string finishedText, string finishedHint)
    {
        ShowAnswer = false;

        if (!_pending.TryDequeue(out var next))
        {
            Current = null;
            Question = finishedText;
            Hint = finishedHint;
            RemainingText = string.Empty;
            return;
        }

        Current = next;
        Question = next.Event.Date.Date == DateTime.Today.AddDays(-1)
            ? AppResources.RecallQuestion
            : string.Format(AppResources.RecallQuestionForDate, next.Event.Date);
        Hint = AppResources.RecallHint;
        RemainingText = _pending.Count > 0 ? string.Format(AppResources.RecallRemaining, _pending.Count) : string.Empty;
    }
}
