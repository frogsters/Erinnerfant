using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Resources.Strings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Base class for view models providing busy state and consistent error handling.
/// </summary>
public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? errorMessage;

    [ObservableProperty]
    private bool isBusy;

    /// <summary>
    /// Initializes a new instance of the <see cref="ViewModelBase"/> class.
    /// </summary>
    protected ViewModelBase(ILogger logger)
    {
        Logger = logger;
    }

    /// <summary>Gets a value indicating whether a user-facing error message is shown.</summary>
    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    /// <summary>Gets the logger of the concrete view model.</summary>
    protected ILogger Logger { get; }

    /// <summary>
    /// Runs <paramref name="action"/> while setting <see cref="IsBusy"/>; unexpected exceptions are
    /// logged and surfaced as a generic, user-friendly <see cref="ErrorMessage"/>.
    /// </summary>
    /// <param name="action">The operation to execute.</param>
    /// <param name="operation">Operation name for logging; defaults to the calling member.</param>
    protected async Task RunSafeAsync(Func<Task> action, [CallerMemberName] string operation = "")
    {
        ErrorMessage = null;
        IsBusy = true;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "{Operation} failed", operation);
            ErrorMessage = AppResources.ErrorGeneric;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
