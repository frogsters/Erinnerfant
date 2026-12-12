namespace Erinnerfant.Services.Diary;

/// <summary>
/// The filter chips of the diary page: everything, or only calls, trips, notes or photos.
/// </summary>
/// <remarks>Values are fixed explicitly: new filters are appended, so query values and stored choices never change meaning.</remarks>
public enum DiaryFilter
{
    /// <summary>Every entry of the day ("Alle"); the default.</summary>
    All = 0,

    /// <summary>Phone calls ("Telefonate").</summary>
    Calls = 1,

    /// <summary>Trips with the vehicle ("Fahrten").</summary>
    Trips = 2,

    /// <summary>Personal notes ("Notizen").</summary>
    Notes = 3,

    /// <summary>The photos of the week up to the shown day ("Fotos").</summary>
    Photos = 4
}
