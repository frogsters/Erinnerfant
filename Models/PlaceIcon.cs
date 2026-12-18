namespace Erinnerfant.Models;

/// <summary>Optional symbol of a <see cref="Place"/>.</summary>
/// <remarks>Stored as an integer: new members are appended only.</remarks>
public enum PlaceIcon
{
    /// <summary>Generic location pin.</summary>
    None = 0,

    /// <summary>The senior's home.</summary>
    Home = 1,

    /// <summary>Home of a family member, e.g. the daughter's flat.</summary>
    Family = 2,

    /// <summary>Doctor or hospital.</summary>
    Doctor = 3,

    /// <summary>Pharmacy.</summary>
    Pharmacy = 4,

    /// <summary>Shop or market.</summary>
    Shop = 5,

    /// <summary>Church.</summary>
    Church = 6,

    /// <summary>Park or garden.</summary>
    Park = 7,

    /// <summary>Car.</summary>
    Car = 8,

    /// <summary>School, e.g. of a grandchild.</summary>
    School = 9,

    /// <summary>Home of a friend.</summary>
    Friends = 10
}
