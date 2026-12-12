# Question catalog: sources and licenses

The question catalog `Resources/Raw/questions/question-catalog.json` ([#44](https://github.com/frogsters/Erinnerfant/issues/44)) holds 1,000 German multiple-choice questions. Every question carries its own `source`, `license` and `sourceReference`, so each part can be passed on, replaced or removed separately. The license terms below were read on the official pages on 12 December 2026.

| Source | Questions | License | Official statement |
| --- | --- | --- | --- |
| [Open Trivia Database](https://opentdb.com/api_config.php) (`opentdb`) | 91 | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) (`CC-BY-SA-4.0`) | "All data provided by the API is available under the Creative Commons Attribution-ShareAlike 4.0 International License." |
| [Wikidata](https://www.wikidata.org/wiki/Wikidata:Licensing) (`wikidata`) | 277 | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (`CC0-1.0`) | "All structured data (i.e. the main, Property, Lexeme, and EntitySchema namespaces) is released into the public domain under Creative Commons Zero." ([Wikidata:Copyright](https://www.wikidata.org/wiki/Wikidata:Copyright)) |
| Erinnerfant editors (`curated`) | 632 | Project content (`Erinnerfant`) | Own questions written for this app. |

## Open Trivia Database (CC BY-SA 4.0)

- The API offers English questions only; there is no German language option. Questions were fetched once from `https://opentdb.com/api.php` (`type=multiple`, URL-encoded, with a session token and at most one request every 5 seconds as the API asks). Only questions from the categories General Knowledge (36) and Science & Nature (55) that suit older people in Austria and Germany were kept.
- Each kept question was translated into natural German, reworded, fact-checked and partly given new wrong answers. These are **adaptations** in the sense of CC BY-SA 4.0.
- **Attribution:** "Fragen nach Vorlagen der Open Trivia Database (opentdb.com), ins Deutsche übertragen, überarbeitet und faktengeprüft für Erinnerfant; lizenziert unter CC BY-SA 4.0." It is stored in the catalog's `sources` and should be shown wherever these questions are passed on or listed in an about page.
- **Changes indicated:** the attribution says they were translated and reworked; `sourceReference` keeps the OpenTDB category and original English text, and `tools/question-catalog/opentdb-selection.json` lists original and German text side by side.
- **ShareAlike:** the adapted OpenTDB questions must stay under CC BY-SA 4.0 (or a compatible license) when passed on, and no technical measures may restrict their reuse. This applies only to these separately marked entries, not to the app code or to the Wikidata and curated questions.

## Wikidata (CC0 1.0)

- Facts were queried with SPARQL from `https://query.wikidata.org/sparql` with German labels: capitals (P36) and continents (P30) of sovereign states, element symbols (P246) and authors (P50) of well-known literary works. The queries are in `tools/question-catalog/wikidata-queries.json`.
- CC0 needs no attribution and has no ShareAlike condition. We still name Wikidata and keep the Q-IDs in `sourceReference` (e.g. `wikidata:Q142 P36 Q90`) so facts can be checked again.
- States with several capitals, several continents or ambiguous labels were left out. Wrong answers are other capitals of the same continent, other elements or other authors.

## Curated questions

Alltag, Biografie (general historical, generational and cultural knowledge) and Familie (kinship terms, customs, celebrations, proverbs, fairy tales) were written by the Erinnerfant editors. None of them asks for personal data of the user.

## Boundary to „Durchgerüttelt“

The 100 profile-building questions (`ProfileQuestionCatalog`) and the 300 everyday questions (`EverydayQuestionCatalog`) of „Durchgerüttelt“ ([#35](https://github.com/frogsters/Erinnerfant/issues/35)) are **not** part of the catalog. `QuestionCatalogTests` checks that no normalized question text overlaps and that no question addresses the user personally.
