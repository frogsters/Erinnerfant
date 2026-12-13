using System.Runtime.CompilerServices;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Base class for view models of admin-tier pages; every action checks the admin session again as a
/// second line of defense behind the route guard.
/// </summary>
public abstract class AdminViewModelBase : ViewModelBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AdminViewModelBase"/> class.
    /// </summary>
    protected AdminViewModelBase(IAdminSessionService adminSession, ILogger logger)
        : base(logger)
    {
        AdminSession = adminSession;
    }

    /// <summary>Gets the admin session the actions are checked against.</summary>
    protected IAdminSessionService AdminSession { get; }

    /// <summary>Gets a value indicating whether actions may run: while the admin tier is unlocked, unless a page allows more.</summary>
    protected virtual bool IsActionAllowed => AdminSession.IsAdminUnlocked;

    /// <summary>Runs <paramref name="action"/> like <see cref="ViewModelBase.RunSafeAsync"/>, but only while the admin tier is unlocked.</summary>
    /// <param name="action">The operation to execute.</param>
    /// <param name="operation">Operation name for logging; defaults to the calling member.</param>
    protected Task RunAdminAsync(Func<Task> action, [CallerMemberName] string operation = "")
    {
        if (!IsActionAllowed)
        {
            Logger.LogWarning("{Operation} refused: admin tier is locked", operation);
            return Task.CompletedTask;
        }

        return RunSafeAsync(action, operation);
    }
}
