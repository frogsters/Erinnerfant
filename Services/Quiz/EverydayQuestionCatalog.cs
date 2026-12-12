namespace Erinnerfant.Services.Quiz;

/// <summary>An everyday question of the "Durchgerüttelt" (issue #35); answered in every round but never logged or scored.</summary>
/// <param name="Id">The stable identifier, e.g. <c>E001</c>.</param>
/// <param name="Topic">The topic: weather, daily routine or general knowledge.</param>
/// <param name="Text">The German question.</param>
/// <param name="Options">The answer buttons; for yes/no questions "Ja" and "Nein".</param>
/// <param name="CorrectIndex">The right option, or <c>null</c> when every answer is fine.</param>
public sealed record EverydayQuestion(string Id, EverydayTopic Topic, string Text, IReadOnlyList<string> Options, int? CorrectIndex)
{
    /// <summary>Gets a value indicating whether the question is answered with yes or no.</summary>
    public bool IsYesNo => Options.Count == 2 && Options[0] == EverydayQuestionCatalog.Yes && Options[1] == EverydayQuestionCatalog.No;
}

/// <summary>The topic of an <see cref="EverydayQuestion"/>.</summary>
public enum EverydayTopic
{
    /// <summary>Weather and seasons.</summary>
    Weather,

    /// <summary>The daily routine.</summary>
    DailyRoutine,

    /// <summary>Gentle general knowledge.</summary>
    GeneralKnowledge
}

/// <summary>
/// The 300 everyday questions of the "Durchgerüttelt" (issue #35): weather, daily routine and gentle general knowledge.
/// They fill the intermediate questions of every round, may repeat and are never logged or counted in the score.
/// </summary>
public static class EverydayQuestionCatalog
{
    /// <summary>The yes option.</summary>
    public const string Yes = "Ja";

    /// <summary>The no option.</summary>
    public const string No = "Nein";

    /// <summary>The number of questions.</summary>
    public const int Count = 300;

    private static readonly EverydayQuestion[] AllQuestions = Build();

    /// <summary>Gets all questions.</summary>
    public static IReadOnlyList<EverydayQuestion> All => AllQuestions;

    /// <summary>Gets a question by its identifier, or <c>null</c>.</summary>
    public static EverydayQuestion? Find(string id) => AllQuestions.FirstOrDefault(q => q.Id == id);

    private static EverydayQuestion[] Build()
    {
        var items = new List<(EverydayTopic Topic, string Text, string[] Options, int? Correct)>();
        void Fact(EverydayTopic topic, string text, bool yes) => items.Add((topic, text, [Yes, No], yes ? 0 : 1));
        void Opinion(EverydayTopic topic, string text) => items.Add((topic, text, [Yes, No], null));
        void Choice(EverydayTopic topic, string text, params string[] options) => items.Add((topic, text, options, 0));

        foreach (var (text, yes) in new[]
        {
            ("Ist es im Winter meistens kälter als im Sommer?", true), ("Fällt Schnee meistens im August?", false),
            ("Braucht man bei Regen einen Schirm?", true), ("Scheint nachts die Sonne?", false),
            ("Kann es im Frühling regnen?", true), ("Ist Nebel gut zum Autofahren?", false),
            ("Wird es im Herbst früher dunkel?", true), ("Ist Eis im Sommer schnell geschmolzen?", true),
            ("Kommt nach einem Gewitter oft frische Luft?", true), ("Trägt man im Hochsommer einen dicken Mantel?", false),
            ("Gibt es im Winter Glatteis?", true), ("Ist der Himmel bei schönem Wetter blau?", true),
            ("Sind Wolken aus Watte?", false), ("Kann man einen Regenbogen nach dem Regen sehen?", true),
            ("Blühen im Frühling die Blumen?", true), ("Fallen im Herbst die Blätter von den Bäumen?", true),
            ("Ist Hagel warm?", false), ("Hilft eine Sonnenbrille bei starker Sonne?", true),
            ("Ist der Juli ein Wintermonat?", false), ("Braucht man im Winter Handschuhe?", true)
        })
        {
            Fact(EverydayTopic.Weather, text, yes);
        }

        foreach (var text in new[]
        {
            "Magst du Sonnenschein?", "Magst du das Geräusch von Regen?", "Gehst du gern bei Schnee spazieren?",
            "Ist dir heute warm genug?", "Hast du heute schon aus dem Fenster geschaut?", "Magst du den Frühling?",
            "Magst du warme Sommerabende?", "Magst du buntes Herbstlaub?", "Trinkst du an kalten Tagen gern etwas Warmes?",
            "Sitzt du gern in der Sonne?"
        })
        {
            Opinion(EverydayTopic.Weather, text);
        }

        foreach (var (season, next, a, b) in new[]
        {
            ("Frühling", "Sommer", "Winter", "Herbst"), ("Sommer", "Herbst", "Frühling", "Winter"),
            ("Herbst", "Winter", "Sommer", "Frühling"), ("Winter", "Frühling", "Herbst", "Sommer")
        })
        {
            Choice(EverydayTopic.Weather, $"Welche Jahreszeit kommt nach dem {season}?", next, a, b);
        }

        foreach (var (month, season, a) in new[]
        {
            ("Januar", "Winter", "Sommer"), ("April", "Frühling", "Herbst"), ("Juli", "Sommer", "Winter"),
            ("Oktober", "Herbst", "Frühling"), ("Dezember", "Winter", "Sommer"), ("Mai", "Frühling", "Winter")
        })
        {
            Choice(EverydayTopic.Weather, $"In welcher Jahreszeit liegt der {month}?", season, a);
        }

        foreach (var text in new[]
        {
            "Hast du heute schon gefrühstückt?", "Hast du heute schon etwas getrunken?", "Hast du heute schon mit jemandem gesprochen?",
            "Warst du heute schon draußen?", "Hast du gut geschlafen?", "Freust du dich auf das Mittagessen?",
            "Hast du heute schon gelacht?", "Hast du heute etwas vor?", "Hörst du gern Musik beim Kochen?",
            "Machst du heute noch einen Spaziergang?", "Hast du heute schon Zeitung gelesen?", "Hast du heute schon telefoniert?",
            "Trinkst du gern ein Glas Wasser am Morgen?", "Magst du ein gemütliches Abendessen?", "Machst du gern eine kleine Pause?",
            "Hast du heute schon deine Blumen gegossen?", "Schaust du am Abend gern fern?", "Liest du gern vor dem Einschlafen?",
            "Magst du frisches Brot?", "Isst du gern Obst?", "Hast du heute schon die Fenster geöffnet?",
            "Freust du dich auf Besuch?", "Hast du heute schon Kaffee oder Tee getrunken?", "Räumst du gern auf?",
            "Kochst du gern?", "Backst du gern Kuchen?", "Gehst du gern einkaufen?", "Sitzt du gern auf dem Balkon?",
            "Hörst du gern Radio?", "Telefonierst du gern mit der Familie?", "Schreibst du gern Briefe oder Karten?",
            "Machst du gern Rätsel?", "Hast du heute schon Gymnastik gemacht?", "Gehst du heute früh schlafen?",
            "Magst du einen ruhigen Vormittag?", "Hast du heute schon dein Lieblingslied gehört?", "Magst du Blumen auf dem Tisch?",
            "Trinkst du gern Saft?", "Isst du gern Suppe?", "Machst du gern einen Mittagsschlaf?"
        })
        {
            Opinion(EverydayTopic.DailyRoutine, text);
        }

        foreach (var (text, yes) in new[]
        {
            ("Frühstückt man meistens am Morgen?", true), ("Putzt man sich die Zähne mit einer Gabel?", false),
            ("Schläft man meistens in der Nacht?", true), ("Isst man Suppe mit dem Löffel?", true),
            ("Kocht man Wasser im Kühlschrank?", false), ("Wäscht man sich die Hände mit Seife?", true),
            ("Trägt man Schuhe an den Händen?", false), ("Öffnet man eine Tür mit dem Schlüssel?", true),
            ("Geht man zum Einkaufen in den Supermarkt?", true), ("Trinkt man Kaffee aus einer Tasse?", true),
            ("Legt man Milch in den Backofen, damit sie kalt bleibt?", false), ("Schneidet man Brot mit einem Messer?", true),
            ("Gießt man Blumen mit Wasser?", true), ("Liest man die Uhrzeit auf der Uhr ab?", true),
            ("Zieht man im Bett einen Mantel an?", false), ("Kämmt man sich die Haare mit einem Kamm?", true)
        })
        {
            Fact(EverydayTopic.DailyRoutine, text, yes);
        }

        foreach (var (meal, time, a, b) in new[]
        {
            ("das Frühstück", "Morgen", "Abend", "Mittag"), ("das Mittagessen", "Mittag", "Morgen", "Nacht"),
            ("das Abendessen", "Abend", "Morgen", "Vormittag")
        })
        {
            Choice(EverydayTopic.DailyRoutine, $"Wann isst man {meal}?", $"Am {time}", $"Am {a}", $"Am {b}");
        }

        foreach (var (thing, tool, a, b) in new[]
        {
            ("die Zähne", "Zahnbürste", "Kamm", "Löffel"), ("Suppe", "Löffel", "Gabel", "Messer"),
            ("die Haare", "Kamm", "Zahnbürste", "Schere"), ("Kaffee", "Tasse", "Teller", "Schüssel"),
            ("einen Brief", "Stift", "Löffel", "Kamm"), ("die Tür", "Schlüssel", "Teller", "Stift")
        })
        {
            Choice(EverydayTopic.DailyRoutine, $"Was braucht man für {thing}?", tool, a, b);
        }

        foreach (var (animal, sound, a, b) in new[]
        {
            ("Kuh", "Muh", "Wau", "Miau"), ("Hund", "Wau", "Muh", "Mäh"), ("Katze", "Miau", "Kikeriki", "Wau"),
            ("Hahn", "Kikeriki", "Muh", "Quak"), ("Schaf", "Mäh", "Miau", "Kikeriki"), ("Frosch", "Quak", "Wau", "Muh"),
            ("Ente", "Quak", "Mäh", "Wau"), ("Esel", "I-Ah", "Miau", "Quak"), ("Biene", "Summ", "Muh", "Mäh"),
            ("Eule", "Uhu", "Wau", "Muh")
        })
        {
            Choice(EverydayTopic.GeneralKnowledge, $"Was sagt die {animal}?", sound, a, b);
        }

        foreach (var (thing, colour, a, b) in new[]
        {
            ("eine reife Banane", "Gelb", "Blau", "Lila"), ("eine Tomate", "Rot", "Blau", "Weiß"), ("Gras", "Grün", "Rot", "Lila"),
            ("Schnee", "Weiß", "Grün", "Rot"), ("der Himmel an einem schönen Tag", "Blau", "Braun", "Grün"),
            ("eine Gurke", "Grün", "Gelb", "Blau"), ("eine Karotte", "Orange", "Blau", "Lila"), ("Milch", "Weiß", "Grün", "Rot"),
            ("Schokolade", "Braun", "Blau", "Grün"), ("eine Zitrone", "Gelb", "Lila", "Braun"), ("Kohle", "Schwarz", "Gelb", "Weiß"),
            ("eine Erdbeere", "Rot", "Blau", "Grün"), ("ein Feuerwehrauto", "Rot", "Grün", "Lila"), ("eine Pflaume", "Lila", "Gelb", "Weiß"),
            ("Kaffee", "Braun", "Grün", "Blau"), ("eine Orange", "Orange", "Blau", "Weiß"), ("ein Salatblatt", "Grün", "Rot", "Blau"),
            ("der Mond in der Nacht", "Weiß", "Grün", "Rot"), ("Honig", "Gelb", "Blau", "Grün"), ("ein Briefkasten in Österreich", "Gelb", "Lila", "Grün")
        })
        {
            Choice(EverydayTopic.GeneralKnowledge, $"Welche Farbe hat {thing}?", colour, a, b);
        }

        foreach (var (word, opposite, a) in new[]
        {
            ("heiß", "kalt", "laut"), ("groß", "klein", "nass"), ("hell", "dunkel", "schnell"), ("alt", "jung", "rund"),
            ("laut", "leise", "warm"), ("schnell", "langsam", "hell"), ("nass", "trocken", "groß"), ("oben", "unten", "links"),
            ("Tag", "Nacht", "Mittag"), ("voll", "leer", "dick"), ("hart", "weich", "spät"), ("früh", "spät", "hoch"),
            ("lang", "kurz", "leise"), ("schwer", "leicht", "jung"), ("dick", "dünn", "kalt"), ("süß", "sauer", "groß"),
            ("offen", "geschlossen", "nass"), ("innen", "außen", "oben"), ("links", "rechts", "vorne"), ("viel", "wenig", "alt"),
            ("Anfang", "Ende", "Mitte"), ("Sommer", "Winter", "Herbst"), ("lachen", "weinen", "laufen"), ("kommen", "gehen", "essen"),
            ("Frage", "Antwort", "Satz"), ("hoch", "tief", "breit"), ("warm", "kühl", "laut"), ("sauber", "schmutzig", "rund"),
            ("billig", "teuer", "hell"), ("gesund", "krank", "schnell")
        })
        {
            Choice(EverydayTopic.GeneralKnowledge, $"Was ist das Gegenteil von „{word}“?", opposite, a);
        }

        string[] days = ["Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag", "Sonntag"];
        for (var i = 0; i < days.Length; i++)
        {
            Choice(EverydayTopic.GeneralKnowledge, $"Welcher Tag kommt nach {days[i]}?", days[(i + 1) % 7], days[(i + 3) % 7]);
            Choice(EverydayTopic.GeneralKnowledge, $"Welcher Tag kommt vor {days[i]}?", days[(i + 6) % 7], days[(i + 2) % 7]);
        }

        string[] months = ["Januar", "Februar", "März", "April", "Mai", "Juni", "Juli", "August", "September", "Oktober", "November", "Dezember"];
        for (var i = 0; i < months.Length; i++)
        {
            Choice(EverydayTopic.GeneralKnowledge, $"Welcher Monat kommt nach dem {months[i]}?", months[(i + 1) % 12], months[(i + 5) % 12]);
        }

        for (var a = 1; a <= 6; a++)
        {
            for (var b = 1; b <= 5; b++)
            {
                Choice(EverydayTopic.GeneralKnowledge, $"Wie viel ist {a} plus {b}?", (a + b).ToString(System.Globalization.CultureInfo.InvariantCulture), (a + b + 2).ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        foreach (var (thing, group, yes) in new[]
        {
            ("ein Apfel", "ein Obst", true), ("eine Birne", "ein Obst", true), ("eine Kartoffel", "ein Obst", false),
            ("eine Kirsche", "ein Obst", true), ("ein Kohl", "ein Gemüse", true), ("eine Karotte", "ein Gemüse", true),
            ("eine Banane", "ein Gemüse", false), ("ein Hund", "ein Tier", true), ("ein Tisch", "ein Tier", false),
            ("ein Pferd", "ein Tier", true), ("eine Rose", "eine Blume", true), ("eine Tulpe", "eine Blume", true),
            ("ein Löffel", "eine Blume", false), ("eine Eiche", "ein Baum", true), ("eine Tanne", "ein Baum", true),
            ("ein Stuhl", "ein Möbelstück", true), ("ein Schrank", "ein Möbelstück", true), ("eine Gabel", "ein Möbelstück", false),
            ("ein Adler", "ein Vogel", true), ("eine Amsel", "ein Vogel", true), ("eine Katze", "ein Vogel", false),
            ("ein Karpfen", "ein Fisch", true), ("eine Forelle", "ein Fisch", true), ("eine Kuh", "ein Fisch", false),
            ("Wien", "eine Stadt", true), ("Graz", "eine Stadt", true), ("die Donau", "ein Fluss", true),
            ("der Rhein", "ein Fluss", true), ("ein Fahrrad", "ein Fahrzeug", true), ("ein Bus", "ein Fahrzeug", true),
            ("ein Kissen", "ein Fahrzeug", false), ("eine Geige", "ein Musikinstrument", true), ("ein Klavier", "ein Musikinstrument", true),
            ("ein Topf", "ein Musikinstrument", false), ("Milch", "ein Getränk", true), ("Tee", "ein Getränk", true),
            ("ein Ziegelstein", "ein Getränk", false), ("ein Hemd", "ein Kleidungsstück", true), ("eine Hose", "ein Kleidungsstück", true),
            ("ein Teller", "ein Kleidungsstück", false),
            ("eine Mütze", "ein Kleidungsstück", true), ("ein Schal", "ein Kleidungsstück", true), ("eine Pfanne", "ein Küchengerät", true),
            ("ein Kochlöffel", "ein Küchengerät", true), ("ein Sofa", "ein Küchengerät", false), ("ein Igel", "ein Tier", true),
            ("ein Eichhörnchen", "ein Tier", true), ("eine Lampe", "ein Tier", false), ("eine Nelke", "eine Blume", true),
            ("ein Veilchen", "eine Blume", true), ("eine Birke", "ein Baum", true), ("eine Linde", "ein Baum", true)
        })
        {
            Fact(EverydayTopic.GeneralKnowledge, $"Ist {thing} {group}?", yes);
        }

        foreach (var (text, right, a, b) in new[]
        {
            ("Wie viele Tage hat eine Woche?", "7", "5", "10"), ("Wie viele Monate hat ein Jahr?", "12", "10", "6"),
            ("Wie viele Beine hat ein Hund?", "4", "2", "6"), ("Wie viele Beine hat ein Vogel?", "2", "4", "6"),
            ("Wie viele Stunden hat ein Tag?", "24", "12", "20"), ("Wie viele Minuten hat eine Stunde?", "60", "100", "30"),
            ("Wie viele Finger hat eine Hand?", "5", "4", "6"), ("Wie viele Räder hat ein Fahrrad?", "2", "3", "4"),
            ("Wie viele Jahreszeiten gibt es?", "4", "3", "6"), ("Wie viele Augen hat ein Mensch?", "2", "1", "3"),
            ("Was legt ein Huhn?", "Eier", "Steine", "Nüsse"), ("Woraus macht man Butter?", "Aus Milch", "Aus Mehl", "Aus Äpfeln"),
            ("Woraus backt man Brot?", "Aus Mehl", "Aus Zucker", "Aus Milch"), ("Wo wohnen Bienen?", "Im Bienenstock", "Im Teich", "Im Keller"),
            ("Was wächst an einem Apfelbaum?", "Äpfel", "Birnen", "Nüsse"), ("Womit schreibt man an die Tafel?", "Mit Kreide", "Mit Butter", "Mit Wasser"),
            ("Was trinkt ein Baby?", "Milch", "Kaffee", "Wein"), ("Was macht man mit einem Regenschirm?", "Sich vor Regen schützen", "Kochen", "Lesen"),
            ("Wo kauft man Medikamente?", "In der Apotheke", "Beim Bäcker", "Im Schuhgeschäft"), ("Wo kauft man Brot?", "Beim Bäcker", "In der Apotheke", "Beim Friseur"),
            ("Wer bringt die Post?", "Der Briefträger", "Der Bäcker", "Der Koch"), ("Wer schneidet die Haare?", "Der Friseur", "Der Gärtner", "Der Arzt"),
            ("Wer hilft bei Zahnschmerzen?", "Der Zahnarzt", "Der Bäcker", "Der Maler"), ("Was zeigt die Uhrzeit?", "Die Uhr", "Der Teller", "Der Schrank"),
            ("Womit telefoniert man?", "Mit dem Telefon", "Mit dem Löffel", "Mit dem Kamm"), ("Was braucht eine Pflanze zum Wachsen?", "Wasser", "Salz", "Zucker"),
            ("Was leuchtet am Nachthimmel?", "Die Sterne", "Die Wolken", "Die Bäume"), ("Wie heißt die Hauptstadt von Österreich?", "Wien", "Graz", "Linz"),
            ("Wie heißt die Hauptstadt von Deutschland?", "Berlin", "München", "Hamburg"), ("Wann feiert man Weihnachten?", "Im Dezember", "Im Juli", "Im März")
        })
        {
            Choice(EverydayTopic.GeneralKnowledge, text, right, a, b);
        }

        if (items.Count < Count)
        {
            throw new InvalidOperationException($"The everyday catalog has only {items.Count} questions.");
        }

        return items.Take(Count)
            .Select((q, i) => new EverydayQuestion($"E{i + 1:000}", q.Topic, q.Text, q.Options, q.Correct))
            .ToArray();
    }
}
