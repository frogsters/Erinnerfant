namespace Erinnerfant.Services.Ai;

/// <summary>
/// Result of an <see cref="IAiService"/> call. AI calls never throw; callers check <see cref="Status"/>
/// and fall back to the regular, AI-free behavior unless it is <see cref="AiServiceStatus.Success"/>.
/// </summary>
/// <typeparam name="T">Type of the result value.</typeparam>
public sealed class AiResult<T>
{
    private AiResult(AiServiceStatus status, T? value, string? errorMessage)
    {
        Status = status;
        Value = value;
        ErrorMessage = errorMessage;
    }

    /// <summary>Gets the outcome of the call.</summary>
    public AiServiceStatus Status { get; }

    /// <summary>Gets the result value; only set when <see cref="IsSuccess"/> is <c>true</c>.</summary>
    public T? Value { get; }

    /// <summary>Gets a localized description of why the call did not succeed, or <c>null</c> on success.</summary>
    public string? ErrorMessage { get; }

    /// <summary>Gets a value indicating whether the call succeeded.</summary>
    public bool IsSuccess => Status == AiServiceStatus.Success;

    /// <summary>Creates a successful result.</summary>
    public static AiResult<T> Success(T value) => new(AiServiceStatus.Success, value, null);

    /// <summary>Creates an unsuccessful result.</summary>
    /// <param name="status">Any status except <see cref="AiServiceStatus.Success"/>.</param>
    /// <param name="errorMessage">Localized description of the reason.</param>
    /// <exception cref="ArgumentException"><paramref name="status"/> is <see cref="AiServiceStatus.Success"/>.</exception>
    public static AiResult<T> Failure(AiServiceStatus status, string errorMessage)
    {
        if (status == AiServiceStatus.Success)
        {
            throw new ArgumentException("A failure needs a status other than Success.", nameof(status));
        }

        return new AiResult<T>(status, default, errorMessage);
    }
}
