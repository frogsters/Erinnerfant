namespace Erinnerfant.Models.Quiz;

/// <summary>Category of a profile-building question of the "Durchgerüttelt" (issue #35); stored as a number.</summary>
public enum ProfileQuestionCategory
{
    /// <summary>Name, birth name, date and place of birth, marital status.</summary>
    BasicData = 0,

    /// <summary>Address and former homes.</summary>
    Living = 1,

    /// <summary>Children, grandchildren, partner, siblings.</summary>
    Family = 2,

    /// <summary>Getting up, bedtime, favourite food, hobbies, appointments.</summary>
    DailyLife = 3,

    /// <summary>Medication, allergies, doctors.</summary>
    Health = 4,

    /// <summary>School, job, stations of life, travels.</summary>
    Biography = 5,

    /// <summary>Music, film, flower, animal.</summary>
    Preferences = 6,

    /// <summary>Early riser or late sleeper, coffee or tea, newspaper or radio.</summary>
    Habits = 7
}
