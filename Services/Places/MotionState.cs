namespace Erinnerfant.Services.Places;

/// <summary>How the senior is moving according to the recent positions, see <see cref="MotionClassifier"/>.</summary>
public enum MotionState
{
    /// <summary>Too few positions to tell.</summary>
    Unknown,

    /// <summary>Standing still.</summary>
    Stationary,

    /// <summary>Moving at walking pace or on a winding route.</summary>
    Walking,

    /// <summary>Sustained vehicle speed on a straight route.</summary>
    Driving
}
