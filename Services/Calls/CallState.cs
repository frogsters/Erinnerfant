namespace Erinnerfant.Services.Calls;

/// <summary>The phone state Android reports with <c>ACTION_PHONE_STATE_CHANGED</c> (<c>READ_PHONE_STATE</c>).</summary>
public enum CallState
{
    /// <summary>No call is ringing or active.</summary>
    Idle,

    /// <summary>An incoming call is ringing.</summary>
    Ringing,

    /// <summary>A call is dialing or active.</summary>
    OffHook
}
