using Erinnerfant.Services.Kiosk;

namespace Erinnerfant.Tests;

internal sealed class FakeKioskPlatform : IKioskPlatform
{
    public bool IsSupported { get; set; } = true;

    public KioskLockState LockState { get; set; }

    public bool IsHomeLauncherEnabled { get; set; }

    public bool IsDefaultHomeApp { get; set; }

    /// <summary>Gets or sets whether the user confirms the pinning request.</summary>
    public bool ConfirmsPinning { get; set; } = true;

    public Exception? Failure { get; set; }

    public int StartCalls { get; private set; }

    public int StopCalls { get; private set; }

    public int LauncherChanges { get; private set; }

    public int HomeSettingsOpened { get; private set; }

    public void StartLockTask()
    {
        StartCalls++;
        ThrowIfFailing();
        if (ConfirmsPinning)
        {
            LockState = KioskLockState.Pinned;
        }
    }

    public void StopLockTask()
    {
        StopCalls++;
        ThrowIfFailing();
        LockState = KioskLockState.Inactive;
    }

    public void SetHomeLauncherEnabled(bool enabled)
    {
        LauncherChanges++;
        ThrowIfFailing();
        IsHomeLauncherEnabled = enabled;
    }

    public void OpenHomeSettings()
    {
        ThrowIfFailing();
        HomeSettingsOpened++;
    }

    private void ThrowIfFailing()
    {
        if (Failure is not null)
        {
            throw Failure;
        }
    }
}

internal sealed class FakeKioskService : IKioskService
{
    public bool IsSupported { get; set; } = true;

    public KioskLockState LockState { get; set; }

    public bool IsActive => LockState != KioskLockState.Inactive;

    public bool IsDefaultHomeApp { get; set; }

    public bool Succeeds { get; set; } = true;

    public int StartCalls { get; private set; }

    public int StopCalls { get; private set; }

    public int HomeSettingsOpened { get; private set; }

    public bool StartRequested { get; private set; }

    public void OnAppResumed()
    {
    }

    public void RequestStartOnNextResume() => StartRequested = true;

    public bool TryStart()
    {
        StartCalls++;
        if (Succeeds)
        {
            LockState = KioskLockState.Pinned;
        }

        return Succeeds;
    }

    public bool TryStop()
    {
        StopCalls++;
        if (Succeeds)
        {
            LockState = KioskLockState.Inactive;
        }

        return Succeeds;
    }

    public void PrepareForExternalApp()
    {
    }

    public bool TryOpenHomeSettings()
    {
        HomeSettingsOpened++;
        return Succeeds;
    }
}
