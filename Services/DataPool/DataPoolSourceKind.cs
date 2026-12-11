namespace Erinnerfant.Services.DataPool;

/// <summary>
/// The kinds of everyday data the <see cref="IDataPoolService"/> collects.
/// </summary>
public enum DataPoolSourceKind
{
    /// <summary>Logged events ("Ereignisse"): typed or spoken entries, checked list entries and call notes.</summary>
    Event,

    /// <summary>Appointments ("Termine") of the app and the device calendar.</summary>
    Appointment,

    /// <summary>Visits of places ("Orte") and trips with the vehicle.</summary>
    Place,

    /// <summary>Phone calls ("Anrufe").</summary>
    Call,

    /// <summary>
    /// Social contacts ("Kontakte"): they name the people of calls and are queried as summaries with
    /// <see cref="IDataPoolService.GetContactsAsync"/>; they never form timeline entries of their own.
    /// </summary>
    Contact
}
