using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.News;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Row model for a pre-configured or custom news source in <see cref="NewsSettingsViewModel"/> (issue #120).
/// </summary>
public sealed partial class NewsSourceItemViewModel : ObservableObject
{
    private readonly Action<string, bool> _onToggled;
    private readonly Action<string>? _onRemove;
    private bool _suppressToggleCallback;

    [ObservableProperty]
    private bool isEnabled;

    /// <summary>
    /// Initializes a new instance of the <see cref="NewsSourceItemViewModel"/> class.
    /// </summary>
    public NewsSourceItemViewModel(
        NewsSource source,
        string subtitle,
        Action<string, bool> onToggled,
        Action<string>? onRemove = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        Id = source.Id;
        Name = source.Name;
        FeedUrl = source.FeedUrl;
        Subtitle = subtitle;
        CanRemove = !source.IsPreconfigured && onRemove is not null;
        _onToggled = onToggled;
        _onRemove = onRemove;
        _suppressToggleCallback = true;
        IsEnabled = source.IsEnabled;
        _suppressToggleCallback = false;
    }

    /// <summary>Gets the stable source identifier.</summary>
    public string Id { get; }

    /// <summary>Gets the display name of the source.</summary>
    public string Name { get; }

    /// <summary>Gets the feed URL.</summary>
    public string FeedUrl { get; }

    /// <summary>Gets the terms hint (for pre-configured sources) or URL (for custom feeds).</summary>
    public string Subtitle { get; }

    /// <summary>Gets a value indicating whether the delete action is available.</summary>
    public bool CanRemove { get; }

    partial void OnIsEnabledChanged(bool value)
    {
        if (_suppressToggleCallback)
        {
            return;
        }

        _onToggled(Id, value);
    }

    /// <summary>Removes this custom feed.</summary>
    [RelayCommand]
    private void Remove() => _onRemove?.Invoke(Id);
}

/// <summary>
/// Admin view model for configuring DACH pre-configured news sources (all off by default) and custom RSS/Atom feeds
/// (issue #120).
/// </summary>
public partial class NewsSettingsViewModel : AdminViewModelBase
{
    private readonly INewsSettingsService _newsSettings;

    [ObservableProperty]
    private string newFeedName = string.Empty;

    [ObservableProperty]
    private string newFeedUrl = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidationError))]
    private string? validationError;

    [ObservableProperty]
    private bool hasCustomFeeds;

    /// <summary>
    /// Initializes a new instance of the <see cref="NewsSettingsViewModel"/> class.
    /// </summary>
    public NewsSettingsViewModel(
        IAdminSessionService adminSession,
        INewsSettingsService newsSettings,
        ILogger<NewsSettingsViewModel> logger)
        : base(adminSession, logger)
    {
        _newsSettings = newsSettings;
    }

    /// <summary>Gets the pre-configured Austrian news sources (derStandard.at first, ORF.at second).</summary>
    public ObservableCollection<NewsSourceItemViewModel> AustriaSources { get; } = new();

    /// <summary>Gets the pre-configured German news sources.</summary>
    public ObservableCollection<NewsSourceItemViewModel> GermanySources { get; } = new();

    /// <summary>Gets the pre-configured Swiss news sources.</summary>
    public ObservableCollection<NewsSourceItemViewModel> SwitzerlandSources { get; } = new();

    /// <summary>Gets the user-added custom RSS/Atom feeds.</summary>
    public ObservableCollection<NewsSourceItemViewModel> CustomFeeds { get; } = new();

    /// <summary>Gets a value indicating whether a custom-feed input validation error is visible.</summary>
    public bool HasValidationError => !string.IsNullOrEmpty(ValidationError);

    /// <summary>Gets a value indicating whether no custom feeds have been added yet.</summary>
    public bool ShowsNoCustomFeeds => !HasCustomFeeds;

    partial void OnHasCustomFeedsChanged(bool value) => OnPropertyChanged(nameof(ShowsNoCustomFeeds));

    /// <summary>Loads all pre-configured and custom sources.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(() =>
    {
        RebuildLists();
        return Task.CompletedTask;
    });

    /// <summary>Validates and adds a new custom RSS/Atom feed.</summary>
    [RelayCommand]
    private Task AddCustomFeedAsync() => RunAdminAsync(() =>
    {
        ValidationError = null;
        var trimmedName = NewFeedName?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(trimmedName))
        {
            ValidationError = AppResources.NewsCustomFeedNameRequired;
            return Task.CompletedTask;
        }

        if (!NewsFeedUrlValidator.TryNormalizeHttpUri(NewFeedUrl, out _))
        {
            ValidationError = AppResources.NewsCustomFeedUrlInvalid;
            return Task.CompletedTask;
        }

        _newsSettings.AddCustomFeed(trimmedName, NewFeedUrl);
        NewFeedName = string.Empty;
        NewFeedUrl = string.Empty;
        RebuildLists();
        return Task.CompletedTask;
    });

    private void OnSourceToggled(string sourceId, bool isEnabled)
    {
        if (!IsActionAllowed)
        {
            Logger.LogWarning("Toggle news source '{SourceId}' refused: admin tier is locked", sourceId);
            return;
        }

        _newsSettings.SetSourceEnabled(sourceId, isEnabled);
    }

    private void OnRemoveCustomFeed(string sourceId)
    {
        if (!IsActionAllowed)
        {
            Logger.LogWarning("Remove custom news feed '{SourceId}' refused: admin tier is locked", sourceId);
            return;
        }

        if (_newsSettings.RemoveCustomFeed(sourceId))
        {
            RebuildLists();
        }
    }

    private void RebuildLists()
    {
        AustriaSources.Clear();
        GermanySources.Clear();
        SwitzerlandSources.Clear();
        CustomFeeds.Clear();

        foreach (var source in _newsSettings.GetAllSources())
        {
            var subtitle = ResolveSubtitle(source);
            var item = new NewsSourceItemViewModel(
                source,
                subtitle,
                OnSourceToggled,
                source.IsPreconfigured ? null : OnRemoveCustomFeed);

            switch (source.Country)
            {
                case NewsCountry.Austria:
                    AustriaSources.Add(item);
                    break;
                case NewsCountry.Germany:
                    GermanySources.Add(item);
                    break;
                case NewsCountry.Switzerland:
                    SwitzerlandSources.Add(item);
                    break;
                default:
                    CustomFeeds.Add(item);
                    break;
            }
        }

        HasCustomFeeds = CustomFeeds.Count > 0;
    }

    private static string ResolveSubtitle(NewsSource source)
    {
        if (!source.IsPreconfigured)
        {
            return source.FeedUrl;
        }

        return source.TermsHintKey switch
        {
            "NewsTermsDerStandard" => AppResources.NewsTermsDerStandard,
            "NewsTermsNonCommercial" => AppResources.NewsTermsNonCommercial,
            _ => source.FeedUrl
        };
    }
}
