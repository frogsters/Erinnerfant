namespace Erinnerfant.Services.Threading.Maui;

/// <summary>
/// <see cref="IUiDispatcher"/> on the MAUI <see cref="MainThread"/>.
/// </summary>
public sealed class MainThreadUiDispatcher : IUiDispatcher
{
    /// <inheritdoc />
    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        MainThread.BeginInvokeOnMainThread(action);
    }
}
