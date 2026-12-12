using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>A profile-building question of the "Durchgerüttelt" (issue #35).</summary>
/// <param name="Id">The stable identifier, e.g. <c>P001</c>.</param>
/// <param name="QuestionText">The German question.</param>
/// <param name="Category">The category.</param>
/// <param name="ProfileField">The profile field the answer builds.</param>
/// <param name="RepetitionIntervalDays">After how many days the question is due again.</param>
public sealed record ProfileQuestion(string Id, string QuestionText, ProfileQuestionCategory Category, string ProfileField, int RepetitionIntervalDays);

/// <summary>
/// The 100 profile-building questions of the "Durchgerüttelt" (issue #35) in eight categories. Only the main user answers
/// them; repeated answers are compared silently for the profile stability.
/// </summary>
public static class ProfileQuestionCatalog
{
    private static readonly ProfileQuestion[] AllQuestions = Build(
        (ProfileQuestionCategory.BasicData, 60,
        [
            ("firstName", "Wie ist dein Vorname?"), ("lastName", "Wie ist dein Nachname?"), ("birthName", "Wie war dein Geburtsname?"),
            ("birthDate", "An welchem Tag hast du Geburtstag?"), ("birthYear", "In welchem Jahr bist du geboren?"),
            ("birthPlace", "In welchem Ort bist du geboren?"), ("maritalStatus", "Bist du verheiratet?"),
            ("nickname", "Wie haben dich deine Freunde früher genannt?"), ("weddingDay", "Wann war dein Hochzeitstag?"),
            ("zodiac", "Welches Sternzeichen bist du?"), ("homeCountry", "In welchem Land bist du aufgewachsen?"),
            ("religion", "Gehst du gern in die Kirche?")
        ]),
        (ProfileQuestionCategory.Living, 45,
        [
            ("street", "In welcher Straße wohnst du?"), ("town", "In welchem Ort wohnst du?"), ("floor", "In welchem Stock wohnst du?"),
            ("homeType", "Wohnst du in einem Haus oder in einer Wohnung?"), ("formerTown", "Wo hast du früher gewohnt?"),
            ("childhoodHome", "Wo hast du als Kind gewohnt?"), ("yearsHere", "Wie lange wohnst du schon hier?"),
            ("garden", "Hast du einen Garten oder Balkon?"), ("neighbour", "Wie heißt deine Nachbarin oder dein Nachbar?"),
            ("livesWith", "Mit wem wohnst du zusammen?"), ("favouriteRoom", "Welches Zimmer magst du am liebsten?"),
            ("pet", "Hast du ein Haustier?")
        ]),
        (ProfileQuestionCategory.Family, 45,
        [
            ("children", "Wie viele Kinder hast du?"), ("childNames", "Wie heißen deine Kinder?"), ("grandchildren", "Wie viele Enkel hast du?"),
            ("grandchildNames", "Wie heißt eines deiner Enkelkinder?"), ("partner", "Wie heißt dein Partner oder deine Partnerin?"),
            ("siblings", "Wie viele Geschwister hast du?"), ("siblingNames", "Wie heißt eines deiner Geschwister?"),
            ("mother", "Wie hieß deine Mutter?"), ("father", "Wie hieß dein Vater?"),
            ("closestPerson", "Wen rufst du am häufigsten an?"), ("familyVisits", "Wer aus der Familie besucht dich oft?"),
            ("greatGrandchildren", "Hast du Urenkel?"), ("godchild", "Hast du ein Patenkind?")
        ]),
        (ProfileQuestionCategory.DailyLife, 21,
        [
            ("wakeUpTime", "Um wie viel Uhr stehst du meistens auf?"), ("bedTime", "Um wie viel Uhr gehst du meistens schlafen?"),
            ("favouriteFood", "Was ist dein Lieblingsessen?"), ("breakfast", "Was isst du gern zum Frühstück?"),
            ("hobby", "Was ist dein liebstes Hobby?"), ("weeklyAppointment", "Welchen Termin hast du jede Woche?"),
            ("walk", "Gehst du gern spazieren?"), ("lunchTime", "Um wie viel Uhr isst du zu Mittag?"),
            ("shopping", "Wo kaufst du meistens ein?"), ("tvShow", "Welche Sendung schaust du gern im Fernsehen?"),
            ("afternoon", "Was machst du gern am Nachmittag?"), ("sunday", "Was machst du gern am Sonntag?"),
            ("nap", "Machst du gern einen Mittagsschlaf?")
        ]),
        (ProfileQuestionCategory.Health, 30,
        [
            ("medication", "Welche Medikamente nimmst du regelmäßig?"), ("medicationTime", "Wann nimmst du deine Tabletten?"),
            ("allergy", "Hast du eine Allergie?"), ("familyDoctor", "Wie heißt deine Hausärztin oder dein Hausarzt?"),
            ("doctorTown", "In welchem Ort ist deine Hausarztpraxis?"), ("glasses", "Trägst du eine Brille?"),
            ("hearingAid", "Trägst du ein Hörgerät?"), ("dentist", "Wie heißt deine Zahnärztin oder dein Zahnarzt?"),
            ("pharmacy", "In welche Apotheke gehst du?"), ("walkingAid", "Benutzt du einen Gehstock oder Rollator?"),
            ("drinking", "Wie viele Gläser trinkst du am Tag?"), ("exercise", "Machst du gern Gymnastik?")
        ]),
        (ProfileQuestionCategory.Biography, 60,
        [
            ("school", "In welche Schule bist du gegangen?"), ("schoolTown", "In welchem Ort bist du zur Schule gegangen?"),
            ("job", "Welchen Beruf hast du gelernt?"), ("workplace", "Wo hast du gearbeitet?"),
            ("firstJob", "Was war deine erste Arbeitsstelle?"), ("travel", "Wohin bist du am liebsten gereist?"),
            ("firstTrip", "Wohin ging deine erste große Reise?"), ("lifeStation", "In welcher Stadt hast du am längsten gelebt?"),
            ("retirement", "In welchem Jahr bist du in Pension gegangen?"), ("favouriteTeacher", "Wie hieß deine liebste Lehrerin oder dein liebster Lehrer?"),
            ("firstCar", "Was war dein erstes Auto?"), ("militaryOrService", "Was hast du nach der Schule gemacht?"),
            ("proudMoment", "Worauf bist du in deinem Leben besonders stolz?")
        ]),
        (ProfileQuestionCategory.Preferences, 30,
        [
            ("music", "Welche Musik hörst du am liebsten?"), ("singer", "Wer ist deine Lieblingssängerin oder dein Lieblingssänger?"),
            ("film", "Was ist dein Lieblingsfilm?"), ("actor", "Wer ist deine Lieblingsschauspielerin oder dein Lieblingsschauspieler?"),
            ("flower", "Was ist deine Lieblingsblume?"), ("animal", "Was ist dein Lieblingstier?"),
            ("colour", "Was ist deine Lieblingsfarbe?"), ("season", "Was ist deine liebste Jahreszeit?"),
            ("cake", "Was ist dein liebster Kuchen?"), ("song", "Welches Lied singst du gern?"),
            ("book", "Was ist dein Lieblingsbuch?"), ("place", "Was ist dein Lieblingsort?")
        ]),
        (ProfileQuestionCategory.Habits, 30,
        [
            ("earlyRiser", "Bist du eher Frühaufsteher oder Langschläfer?"), ("coffeeOrTea", "Trinkst du lieber Kaffee oder Tee?"),
            ("newsSource", "Liest du lieber Zeitung oder hörst du Radio?"), ("newspaper", "Welche Zeitung liest du?"),
            ("radioStation", "Welchen Radiosender hörst du?"), ("sugar", "Nimmst du Zucker in den Kaffee oder Tee?"),
            ("sweetOrSavoury", "Isst du lieber süß oder herzhaft?"), ("bathOrShower", "Badest du lieber oder duschst du?"),
            ("crossword", "Löst du gern Kreuzworträtsel?"), ("cards", "Spielst du gern Karten?"),
            ("windowOpen", "Schläfst du mit offenem Fenster?"), ("eveningRoutine", "Was machst du jeden Abend vor dem Schlafen?"),
            ("phoneCalls", "Telefonierst du lieber am Vormittag oder am Abend?")
        ]));

    /// <summary>Gets all questions in catalog order.</summary>
    public static IReadOnlyList<ProfileQuestion> All => AllQuestions;

    /// <summary>Gets a question by its identifier, or <c>null</c>.</summary>
    public static ProfileQuestion? Find(string id) => AllQuestions.FirstOrDefault(q => q.Id == id);

    private static ProfileQuestion[] Build(params (ProfileQuestionCategory Category, int Interval, (string Field, string Text)[] Questions)[] groups)
    {
        var number = 0;
        return groups
            .SelectMany(g => g.Questions.Select(q => new ProfileQuestion($"P{++number:000}", q.Text, g.Category, q.Field, g.Interval)))
            .ToArray();
    }
}
