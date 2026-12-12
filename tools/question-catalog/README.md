# Question catalog sources

Provenance of `Resources/Raw/questions/question-catalog.json` ([#44](https://github.com/frogsters/Erinnerfant/issues/44)), fetched on 12 December 2026:

- `wikidata-queries.json`: the SPARQL queries run against `https://query.wikidata.org/sparql` (CC0 1.0).
- `opentdb-selection.json`: every adapted Open Trivia Database question with category, original English text and German version (CC BY-SA 4.0).

Licenses and attribution: [docs/QUESTION_CATALOG_LICENSES.md](../../docs/QUESTION_CATALOG_LICENSES.md). New questions are appended in the free number range of their prefix (`reservedSlots` in the catalog); existing IDs are never renumbered.
