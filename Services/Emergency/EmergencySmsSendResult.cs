namespace Erinnerfant.Services.Emergency;

/// <summary>Result of sending a location text message (issue #51).</summary>
/// <param name="Status">What happened to the message.</param>
/// <param name="ErrorCode">The error code reported by the mobile network, if any.</param>
public sealed record EmergencySmsSendResult(EmergencySmsSendStatus Status, int? ErrorCode = null)
{
    /// <summary>Android's <c>SmsManager.RESULT_ERROR_RADIO_OFF</c>.</summary>
    public const int RadioOffErrorCode = 2;

    /// <summary>Android's <c>SmsManager.RESULT_ERROR_NO_SERVICE</c>.</summary>
    public const int NoServiceErrorCode = 4;

    /// <summary>Gets a value indicating whether the message left the app, confirmed or not.</summary>
    public bool IsHandedOver => Status is EmergencySmsSendStatus.Sent or EmergencySmsSendStatus.HandedToSystem;

    /// <summary>Maps an error code of the mobile network to a result.</summary>
    /// <param name="errorCode">The result code of the sent confirmation, other than OK.</param>
    public static EmergencySmsSendResult FromNetworkError(int errorCode) => errorCode is RadioOffErrorCode or NoServiceErrorCode
        ? new EmergencySmsSendResult(EmergencySmsSendStatus.NoService, errorCode)
        : new EmergencySmsSendResult(EmergencySmsSendStatus.Failed, errorCode);
}
