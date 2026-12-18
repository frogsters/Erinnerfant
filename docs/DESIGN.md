# Design Guidelines

Design rules for the whole Erinnerfant app, inspired by Samsung One UI ([#133](https://github.com/frogsters/Erinnerfant/issues/133)).
We call this design system the **„One Eli Stil“**.
Erinnerfant is a digital companion for older people. Screens should be calm, readable and easy to tap, and they should
look the same everywhere: the call screen, the start page, contacts, galleries, settings and games.

Status: approved by Martin. The first screen rebuilt under these rules is the call screen with the keypad bottom sheet
and the ongoing-call banner.

## 1. Principles

1. **Reading at the top, operating at the bottom.** One UI puts what you read (title, name, status, content) in the upper
   part of the screen and what you tap in the lower part, within thumb reach. Erinnerfant follows this on every screen.
2. **Large, rounded, calm.** Big rounded cards and buttons, soft surfaces, few colors, generous space between targets.
3. **Pictures before words.** People, apps, photos and settings are shown as images. Long explanations stay behind "?".
4. **One language of shapes.** One icon family, fixed spacing, fixed corner radii, fixed touch sizes, all from resources.
5. **Adaptable.** Text size, contrast and button presentation follow the capability assessment and the settings.
6. **Warm and short.** Texts address the user with "Du", use plain words and stay short.

## 2. Screen zones

Every full page has up to four zones from top to bottom:

| Zone | Content | Notes |
|---|---|---|
| Status banners | Ongoing call, missed calls, tracking, missing permission | Top of the start page, full width, see section 8 |
| Reading area | Page title, person or photo, main information, status text | Upper part, roughly the top 40–55 % |
| Content / list | Cards, tiles, lists | Scrolls between the reading area and the action area |
| Action area | Primary and secondary buttons, navigation | Lower part, anchored to the bottom, never scrolls away |

Rules:

- The primary action of a page (call, confirm, save, next) sits at the bottom.
- Back / cancel sits at the bottom left or as a large button next to the primary action, never only as a small arrow.
- Temporary tools (keypad, picker, action menu) slide up over the lower part as a bottom sheet (section 7). They never
  push the reading area off the screen.
- Dialogs that ask a question put their buttons at the bottom of the dialog, primary on the right.

### Sketch: call screen zones

\`\`\`text
+----------------------------------+
| 09:48                            |  system bar
|                                  |
|          ( photo / avatar )      |  READING AREA (upper part)
|                                  |   - caller photo or placeholder avatar
|        Elisabeth Fabiola         |   - name, large
|           Hablesreiter           |   - number, smaller
|       Du telefonierst · 02:14    |   - state and duration
|                                  |
|                                  |
+----------------------------------+
|                                  |  free space
|   ( Lautspr. ) ( Stumm ) ( ⌗ )   |  ACTION AREA (lower part, thumb reach)
|    Lautsprecher  Stumm  Tasten   |   - round icon buttons + small label
|                                  |
|          ( phone down )          |   - round red hang-up button, centred
|            Auflegen              |
+----------------------------------+
\`\`\`

### Sketch: call screen with keypad bottom sheet

\`\`\`text
+----------------------------------+
|          ( photo )               |  reading area stays visible
|        Elisabeth Fabiola         |
|              12#                 |  typed digits under the name
+----------------------------------+
|  ___________                     |  BOTTOM SHEET, slides up from below
| |  1    2    3  |                |   - compact round keys (min 56 dp)
| |  4    5    6  |                |   - covers only the action area
| |  7    8    9  |                |
| |  *    0    #  |                |
| |  [Schließen]  |                |   - tap "Schließen" or swipe down closes
+----------------------------------+
\`\`\`

### Sketch: start page

\`\`\`text
+----------------------------------+
| Du telefonierst mit Elisabeth    |  STATUS BANNER (green), tap = back to call
| Zurück zum Gespräch          >   |
+----------------------------------+
| Erinnerfant            Eli       |  header / reading area
| Freitag, 18. Dezember            |
| 09:48                            |
+----------------------------------+
| [ Heute ]  [ Termine ]           |  content: large tiles and widgets
| [ Fotos wechseln ]               |
| [ Anna ]  [ Peter ]              |   - people with photo or avatar
| [ Kamera-App-Icon ] ...          |   - apps with their real app icon
+----------------------------------+
|  Start   Telefon   Tagebuch  ... |  bottom navigation
+----------------------------------+
\`\`\`

## 3. Shapes, spacing and touch targets

### Corner radii

| Element | Radius | Resource |
|---|---|---|
| Cards, tiles, widgets, settings groups | 20 dp | existing \`CardCornerRadius\` |
| Buttons (rectangular, labelled) | 20 dp | new \`ButtonCornerRadius\` (today \`PrimaryButton\` uses 8) |
| Round icon buttons (call, hang-up, speaker …) | circle | new \`RoundIconButton\` style |
| Bottom sheets | 28 dp, top corners only | new \`SheetCornerRadius\` |
| Chips, small previews | 12–16 dp | existing styles |

### Spacing

Use only the keys of \`Resources/Themes/Spacing.xaml\`: \`SpacingXS\` 4, \`SpacingS\` 8, \`SpacingSM\` 12, \`SpacingM\` 16,
\`SpacingL\` 24, \`SpacingXL\` 32, plus \`PagePadding\` and \`CardPadding\`. Spacing scales with the text size
(\`SizeScaler\`), touch sizes do not. Gaps between neighbouring tap targets are at least \`SpacingS\` (8 dp).

### Touch targets

| Target | Minimum size |
|---|---|
| Any tappable element | 48 × 48 dp (hard minimum) |
| Standard button | 56 dp high (\`ButtonMinHeight\`) |
| Round icon button | 64 dp diameter; standard mode 72 dp |
| Call answer / hang-up | 80 dp diameter |
| Help button (SOS) | 72 dp high (\`EmergencyButtonMinHeight\`) |
| Keypad key | 56 dp (compact), never below 48 dp |

Controls with text use \`MinimumHeightRequest\`, never a fixed \`HeightRequest\`, so large text can grow.

## 4. Colors

Use only palette tokens from \`Resources/Themes/{Light,Dark}{Normal,High}.xaml\`, always with \`DynamicResource\`.

| Role | Token | Light normal | Dark normal | Light high | Dark high |
|---|---|---|---|---|---|
| Page background | \`PageBackground\` | #F6F7F9 | #0F1318 | #FFFFFF | #000000 |
| Card surface | \`Surface\` | #FFFFFF | #1A2029 | #FFFFFF | #0A0A0A |
| Card outline | \`SurfaceStroke\` | #D3D9E1 | #333D4A | #000000 | #FFFFFF |
| Main text | \`TextPrimary\` | #1A1F26 | #EEF1F5 | #000000 | #FFFFFF |
| Secondary text | \`TextSecondary\` | #4A5565 | #B5BFCC | #262626 | #EBEBEB |
| Accent / selection | \`Primary\`, \`OnPrimary\` | #1D5BBF | #8DB6F5 | #0A3677 | #A9CBFF |
| Selected background | \`FocusBackground\` | #E8EEF8 | #25304A | #DCE6F7 | #1C2A44 |
| Danger / delete / reject | \`Danger\` | #B3261E | #FF8A80 | #8C0000 | #FFB4AB |
| Help button | \`Emergency\`, \`OnEmergency\` | #B3261E | #B3261E | #8C0000 | #8C0000 |
| Call (green) | \`CallButtonColor\` (styles) | #1B7F3B | | | |

Rules:

- New colors (for example a green ongoing-call banner, or dark-mode variants of the call green) go into all four
  palettes, \`ThemeColorKeys\`/\`ThemePalette\` and, if they carry text, \`PaletteContrastRules\`.
- Normal contrast meets WCAG AA, high contrast meets AAA. Color is never the only signal: state is also shown by icon,
  text or outline.
- The call screen follows the app's light/dark theme and contrast palette (never forces dark mode in light theme).

## 5. Typography

Font sizes come from \`Resources/Themes/Sizes.xaml\` and are scaled by the text size tier (\`TextScale\`):

| Tier | Factor | Body (20) | Headline (30) | Button (22) |
|---|---|---|---|---|
| ExtraSmall | 0.75 | 15 | 23 | 17 |
| Small | 0.85 | 17 | 26 | 19 |
| Normal | 1.0 | 20 | 30 | 22 |
| Large | 1.2 | 24 | 36 | 26 |
| ExtraLarge | 1.4 | 28 | 42 | 31 |

Settings pages always use ExtraSmall. Rules:

- One headline per page (\`HeadlineLabel\`, \`SemanticProperties.HeadingLevel\`), supporting text in \`SecondaryLabel\`.
- Names on the call screen and contact pages use at least \`FontSizeHeadline\`.
- Labels under icons use \`FontSizeCaption\`; they may wrap to two lines, never shrink below the tier size.
- Text is never cut off with "…"; wrap instead, or let the container grow.

## 6. Icons and imagery

- **One icon family:** the bundled Material Icons Outlined font (\`Resources/Icons.cs\`, alias \`MaterialIcons\`). New
  glyphs are added there, not as separate images. Exceptions: real app icons, photos, Eli.
- **People:** every person is shown with a photo. Without a photo, show a placeholder avatar: a circle with the initials
  (existing \`DashboardInitialsLabel\` / avatar borders) on a calm colour derived from the name. If no name is known, use a
  neutral person silhouette. This applies to contacts, favourites, the call screen, call history, diary call entries and
  hint cards. See also #121 (contact photos on contact cards).
- **Apps:** external apps are always shown with their real launcher icon, never with a generic symbol or only a name.
- **Galleries and photos:** shown as image tiles (cover photo), never as text-only rows.
- **Settings:** visual choices are illustrated with the pseudo-screenshot preview cards (\`VisualChoiceCard\`,
  \`PreviewPhoneFrame\`, #126/#131). Details and explanations stay behind the "?" (\`InfoHintView\`). Only hints that
  require action (for example a missing permission) stay visible.
- Images of people and photos are round or rounded with \`CardCornerRadius\`; they are never distorted (aspect fill, crop).

## 7. Buttons

### Presentation modes

The button presentation is one setting, \`ButtonPresentation\`, with three modes:

| Mode | Look | Typical use |
|---|---|---|
| \`IconWithLabel\` (default) | Icon with a small label below | Most users |
| \`LargeIconWithLabel\` | Larger icon with a label below or beside it | Weak eyesight, low phone experience |
| \`TextOnly\` | Label only, large | Users who do not recognise icons, or very large text |

- The setup assistant sets the mode from the capability assessment (`CapabilityProfile`): **Sehen** and **Erfahrung mit
  dem Handy** decide it — both independent → `IconWithLabel`; either needs some support (or phone experience needs strong
  support while seeing does not) → `LargeIconWithLabel`; seeing needs strong support → `TextOnly`.
- The caregiver can change it later in the settings (Darstellung), shown as preview cards.
- The mode applies to all buttons of the app, not only the phone.

### Standard actions stay icon-only

Universal actions may stay icon-only in every mode. They always use the same icon, the same colour and the same place,
and always have a \`SemanticProperties.Description\`:

| Action | Icon | Colour / shape |
|---|---|---|
| Bestätigen / OK | check mark (\`Icons.Check\`) | \`Primary\`, circle or pill |
| Abbrechen / Zurück | left arrow / close | \`Surface\` with outline |
| Löschen | bin (\`Icons.Delete\`) | \`Danger\` |
| Anrufen / Annehmen | phone (\`Icons.Call\`) | green (\`CallButtonColor\`), circle |
| Auflegen / Ablehnen | phone down | red (\`Danger\` / \`Emergency\`), circle |
| Lautsprecher | speaker | toggle: on = \`Primary\` filled |
| Stumm | microphone off | toggle: on = \`Primary\` filled |

Whether the label is also shown below these round buttons follows the presentation mode, except for answer and hang-up,
which always show a short label under the round icon.

### Large text: wrapping and stacking

Buttons need much space with large fonts. Button groups follow these rules:

- Up to 3 buttons per row at Normal or smaller, if every label fits on at most two lines.
- At Large, or when a label does not fit: 2 per row.
- At ExtraLarge, or for text-only buttons with long labels: 1 per row, full width, stacked.
- Rows never scroll horizontally. Buttons in one row have the same height.
- Icon-only standard actions may stay side by side (up to 3) in every tier, because they have no text.

## 8. Keypads, pickers and sheets

- Keypads (dialpad in a call, PIN) and pickers slide up as bottom sheets anchored at the bottom, like the existing
  action menu sheet (\`ActionMenuSheetView\`, \`ActionMenuSheetBorder\`).
- The sheet covers only the action area. The reading area (name, number, photo, typed digits) stays visible.
- Keys are compact and round (56 dp), arranged 3 × 4, with \`SpacingS\` gaps.
- A sheet closes with a visible "Schließen" button, a swipe down, or the back gesture. Closing never ends a call.
- The phone page dialpad may stay inline, but it must leave the number display readable at ExtraLarge.

## 9. Status banners

Banners sit at the very top of the start page, full width, like the existing missed-call bar (\`MissedCallsBar\`,
\`DashboardTaskBar\`, #116).

| Banner | Colour | Text (Du) | Tap |
|---|---|---|---|
| Ongoing call | green (call green) with white text / icon | "Du telefonierst mit Elisabeth · Zurück zum Gespräch" | Opens the call screen |
| Missed calls | \`Primary\` with \`OnPrimary\` | "Du hast einen verpassten Anruf" / "Du hast 3 verpasste Anrufe" | Opens the call list |
| Action needed (permission, not default phone app) | \`Surface\` with \`Danger\` outline and icon | Short statement + what to do | Opens the fix |

Rules:

- Minimum height 56 dp, icon on the left, text, chevron on the right; the whole banner is the tap target.
- Order from top: ongoing call, action needed, missed calls.
- The ongoing-call banner is visible on every page of the app while a call runs, also when the app is pinned. Tapping the
  phone tile or the Telefon tab during a call also returns to the call.
- The banner disappears as soon as the call ends. It shows the running duration if space allows.
- Banners have a \`SemanticProperties.Description\` and are announced when they appear.

## 10. Tone of voice

- Address the user with "Du"; warm, on eye level, short sentences, no diminutives.
- Eli may speak where it fits ("Schön, dass du da bist!").
- Plain words instead of technical terms: "App fixieren", "Startbildschirm", "Nachrichtenquelle", "Betreuer". The jargon
  guard of #131 (\`Issue131SettingsTests.ResxValues_UsePlainTermsInsteadOfJargon\`) checks this for all texts.
- Button labels are one or two words ("Anrufen", "Auflegen", "Speichern").
- All UI texts live in \`AppResources.resx\`.

## 11. Implementation guidance

Everything is built from reusable styles, control templates and resources. Pages do not hard-code sizes, colours or
radii.

New resources and controls to introduce:

| Name | Kind | Purpose |
|---|---|---|
| \`ButtonPresentation\` | enum in \`Models\` (\`IconWithLabel\`, \`LargeIconWithLabel\`, \`TextOnly\`), stored in \`AppSettings\` | Button presentation mode |
| \`ButtonPresentation\` | setting on \`CapabilityProfileMapper\` | Derived from Vision and PhoneExperience |
| \`ActionButton\` | control (\`Controls/ActionButton\`) | Icon, label, presentation mode, size; switches its template by mode |
| \`StandardActionButton\` | control or style based on \`ActionButton\` | Icon-only standard actions with fixed icon/colour and description |
| \`RoundIconButton\` | style | Circular icon buttons, 64/72/80 dp |
| \`CallActionButton\`, \`HangUpActionButton\` | styles | Green call, red hang-up |
| \`ButtonCornerRadius\`, \`SheetCornerRadius\` | doubles in \`Styles.xaml\` | 20 dp, 28 dp |
| \`AvatarView\` | control | Photo or initials / silhouette placeholder, used everywhere a person appears |
| \`BottomSheetView\` | control (generalised \`ActionMenuSheetView\`) | Keypads, pickers, menus |
| \`StatusBannerView\` | control | Ongoing call, missed calls, action needed |
| \`OngoingCallBanner\` colour keys | palette tokens | Green banner in all four palettes |

The call screen (\`Platforms/Android/Services/Phone/InCallActivity.cs\`) is built with native Android views. It must read
the same palette, sizes and presentation mode (as it already reads the palette today), so it looks like the MAUI pages.

XAML rules:

- Never set \`BindingContext\` and \`IsVisible\` on the same element inside a grid; the visibility binding would resolve
  against the new context (cause of the overlapping phone page, #119). Put the visibility on a wrapper.
- No \`FlexLayout\`. Use \`Grid\`, \`UniformColumnGrid\` or \`VerticalStackLayout\`; wrapping button rows are a grid whose
  columns are chosen by tier.
- Palette colours, font sizes and spacing keys always with \`DynamicResource\`; touch sizes with \`StaticResource\`.
- Icon-only buttons and tappable cards always have a \`SemanticProperties.Description\`.

## 12. Rollout

Order:

1. Call screen, including the keypad bottom sheet and the ongoing-call banner (own issue).
2. Start page (banners, tiles with people photos, app icons).
3. Contacts (photos / avatars, call buttons).
4. Galleries (image tiles, viewer buttons).
5. Settings (preview cards, button presentation setting).
6. Games (footer buttons, headers).

Checklist per screen:

- [ ] Reading area at the top, actions at the bottom within thumb reach
- [ ] All sizes, colours, radii and spacings from resources
- [ ] Corner radii and touch targets as in section 3
- [ ] Buttons use \`ActionButton\` / standard actions and follow \`ButtonPresentation\`
- [ ] Wrapping 3 → 2 → 1 checked at Large and ExtraLarge
- [ ] People with photo or avatar, apps with app icon, galleries with images
- [ ] Keypads / pickers as bottom sheet, main information stays visible
- [ ] Icon-only buttons have accessibility descriptions, headings are marked
- [ ] Light, dark, high contrast checked
- [ ] Texts in Du, plain words, short; jargon guard green
- [ ] No \`FlexLayout\`; no \`BindingContext\` + \`IsVisible\` on the same grid child

## 13. Games – „One Eli Stil“

We call our One UI-inspired design system the **„One Eli Stil“**: the calm, rounded One UI layout of this document,
with Eli the elephant as the warm companion of the app. Games get one shared frame in this style
([#136](https://github.com/frogsters/Erinnerfant/issues/136)). The frame is presentation only; game rules, scoring,
levels, saving open games and read-aloud stay as they are.

Status: approved by Martin ([#136](https://github.com/frogsters/Erinnerfant/issues/136)), with the decisions recorded in 13.9.

### 13.1 Shared game frame (`GameScaffoldView`)

Every game page is built from the same control, `Controls/GameScaffoldView`. A game puts its own board into the game
area and tells the scaffold what to show in the header, footer and overlays.

```text
+----------------------------------+
| (←)  Finde Hugo     (Stufe 2) (?) |  HEADER, fixed height
+----------------------------------+
|                                  |
|                                  |
|          GAME AREA               |  flexible, remaining space
|       (board / cards /           |
|        question / canvas)        |
|                                  |
|                                  |
+----------------------------------+
|        [ Karten umdrehen ]       |  FOOTER, optional, only if needed
+----------------------------------+
```

The scaffold hides the Shell navigation bar on game pages and draws its own header, so the header looks the same on
every game and in every state. It has three zones and one overlay layer:

| Zone | Height | Content |
|---|---|---|
| Header | fixed | Back, game title, optional status pill, "?" |
| Game area | flexible (`*` row) | The game itself, plus short notices (error, hint) at its top |
| Footer | fixed when shown, otherwise no space | At most two game actions |
| Overlay layer | covers the page | Start / player and level, help, pause, result |

### 13.2 Header

- **Fixed height:** 64 dp at ExtraSmall to Normal, 72 dp at Large, 80 dp at ExtraLarge. The height depends only on the
  text size, never on the game or the state (briefing, playing, result). The status pill and the title stay on one line.
- **Layout, left to right:**
  1. **Back** – round icon button with the left arrow, 48 dp touch target. It opens the pause overlay while a round is
     running (see 13.5) and leaves at once on the briefing or result.
  2. **Game title** – `FontSizeBody`, bold, heading. It keeps the game's own name, e.g. **„Finde Hugo“**. It stays on one
     line at the tier size and is never cut off with "…"; if space is tight, the status pill is shortened first.
  3. **Status pill** (optional) – a compact rounded chip with one short value: level or round ("Stufe 2", "Runde 3/5"),
     progress ("Frage 2 von 4") or time where the game has a clock. It is hidden when the game has nothing to show.
  4. **"?" help** – round icon button, opens the help overlay with the game's briefing text and "Vorlesen".
- The **player** ("Wer spielt?") is no longer a chip in the header. The player can be changed from the pause overlay
  and from the start overlay.
- The header uses `Surface` with a thin `SurfaceStroke` line below, in all four palettes.

### 13.3 Game area

- Uses all space between header and footer. Boards, card tables and canvases scale to fit; they keep their aspect ratio
  and are never distorted.
- **No scrolling while playing** wherever the game allows it. Only content that is long by nature may scroll inside the
  game area: the sound review of "Durchgerüttelt" and long result lists. Header and footer never scroll away.
- Safe margins: `GamePagePadding` on the sides, at least `SpacingS` above and below.
- Short instructions that belong to the task (e.g. "Finde den roten Kreis") sit at the top of the game area as a
  `PromptLabel`, not in the header. Longer explanations stay behind "?".
- Font sizes follow the text size tier. Game pieces (cards, pads, colour buttons) keep at least 48 dp and grow with the
  available space, not with the font.
- The decorative game backgrounds stay as they are; they follow the existing rules for simple view and high contrast.

### 13.4 Footer

- Shown **only** when the game needs an action during play that is not part of the board itself. Otherwise the footer
  takes no space and the game area uses it.
- At most **two** actions. The main action is on the right.
- Actions follow `ButtonPresentation` (`ActionButton`). Universal actions may stay icon-only with a description.
- Height at least 56 dp (`ButtonMinHeight`), plus safe area at the bottom.
- "Später weiter" and "Beenden" always live in the pause overlay. They are also footer buttons unless
  "Handy-Erfahrung" is at the most experienced level (see 13.9).
- Progress that is shown in the footer today (Stroop, Simon, reaction, drawing, recall quiz) moves into the status pill.

| Footer shown for | Actions |
|---|---|
| Bilder-Puzzle | "Später weiter" is moved to pause; "Drehen" (icon, only on levels with rotation) stays as the one footer action |
| Finde Hugo | "Karten umdrehen" (only on levels with manual flip) |
| Durchgerüttelt | "Weiter" while memorising; "Antworten" / "Überspringen" while answering |
| Malstunde | "Nochmal zeichnen", "Fertig" |
| Erinnerungs-Quiz | "Weiter" after an answer |
| Startampel, Klangfolge, Blitzschnell | none |

### 13.5 Overlays and bottom sheets

Overlays cover the page or slide up from the bottom (`BottomSheetView`, 28 dp top corners). They never push the game
area around. Each has a visible way to close; the back gesture closes the top overlay first.

| Overlay | When | Content | Actions |
|---|---|---|---|
| Start: "Wer spielt?" | Before a round, when the player is not chosen yet | Existing `PlayerPickerView`: main user with photo or guest, level choice with the recommended level preselected (#56) | Choose player |
| Start: briefing | After the player is chosen, before the round | Game name, two or three sentences, automatic read-aloud if enabled (#125) | "Vorlesen", "Los geht's" |
| Help "?" | Any time | The briefing text of the current level | "Vorlesen", "Schließen" |
| Pause | Back button or leaving the page during a round | "Pause" with Eli | "Weiterspielen", "Später weiter" (only games that save open games), "Spieler wechseln", "Beenden" |
| Result: "Geschafft!" | Round finished | Eli, praise, points, personal best, guest note; game-specific review (solved picture, face-up cards, sound samples) stays in the game area behind the sheet or above it | "Nächste Stufe" / "Nächste Runde" (if available), "Nochmal", "Zurück zu den Spielen" |

Rules:

- The leave questions stay as they are today: saved games ask "Spiel wirklich verlassen?" (`GameLeaveConfirmation`),
  short rounds say that they are not saved. They appear inside the pause overlay instead of a system dialog.
- The result overlay does not hide a result that is part of the game (e.g. the solved picture); the game area keeps it
  visible above the sheet where possible.
- Texts are short, in Du, and praise without pressure ("Gut gemacht!").

### 13.6 How the existing games map into the frame

All eight games already share the layout of #36: `GameHeaderView` in the Shell title bar (game name, player chip),
a status card at the top of the content, the board in the middle, a footer and the `PlayerPickerView` overlay.
Today there is no "?" button; the briefing is a card in the game area.

| Game (page) | Header pill | Game area | Footer | Overlays / quirks |
|---|---|---|---|---|
| Bilder-Puzzle (`ImagePuzzlePage`) | Level, "3 von 9", time ("Noch m:ss" on timed levels, otherwise "Zeit m:ss") | Reference picture (helper levels) on top, puzzle board | "Drehen" only on levels with rotation | Briefing → start overlay; result with solved picture → "Geschafft!"; "Später weiter" saves the open game; low time turns red |
| Finde Hugo (`FindHugoPage`) | Level, elapsed search time | Status prompt ("Merke dir …" with countdown on timed preview), card table, scattered on higher levels | "Karten umdrehen" on manual-flip levels | Keeps its name; cards stay face up above the result; "Später weiter" saves the open game |
| Durchgerüttelt (`DiceQuizPage`) | Level, memorising countdown "noch n s", question progress | Items to remember (dice, colours, animal sounds), questions with answer chips, typed or spoken answer | "Weiter" (memorising), "Antworten" / "Überspringen" (answering) | Uses `FlexLayout` twice today – replace with `UniformColumnGrid`; microphone stays; result may scroll (sound review); "Später weiter" saves the open game |
| Startampel (`StroopPage`) | Level, progress (from footer) | Prompt, starting gantry lights, colour word, four colour buttons | none | Colour buttons are part of the game and keep their colours and names; short round, not saved |
| Klangfolge (`SimonSaysPage`) | Level, progress (from footer) | Prompt with speaker while listening, four pads | none | Needs no reading; pads keep colour, shape and tone; short round, not saved |
| Blitzschnell (`ReactionTestPage`) | Level, progress (from footer) | Prompt, dark reaction board with red target | none | Reaction timing is part of the game; board stays high contrast; short round, not saved |
| Malstunde (`DrawingPage`) | Level, elements drawn (from footer) | Prompt, square drawing canvas | "Nochmal zeichnen", "Fertig" | Result keeps the drawing over the template; short round, not saved |
| Erinnerungs-Quiz (`RecallQuizPage`) | Progress (from footer) | Instruction with read-aloud, question, two to four answer buttons | "Weiter" after an answer | Reached from the games menu and from the morning review; result: "Fertig", "Nochmal" |

Not part of the game frame: the games menu (`GamesPage`) and the morning review (`MorningRoutinePage`), which leads to
the Erinnerungs-Quiz.

### 13.7 Accessibility and senior ergonomics

- Touch targets at least 48 dp; header buttons 48 dp, footer buttons at least 56 dp.
- Header buttons and icon-only actions have a `SemanticProperties.Description`; the title is a heading.
- Light, dark and high contrast palettes; colour is never the only signal (Stroop and Simon pads also carry names or
  shapes).
- No new timers or countdowns. Existing clocks stay only where they belong to the game (timed puzzle levels, Hugo
  preview, Durchgerüttelt memorising, reaction test) and are shown calmly in the status pill.
- No pressure: leaving never loses a saved game; results praise, never scold.
- Warm Du-tone, plain words, short labels; Eli appears in the pause and result overlays.
- Screen readers announce overlay titles when an overlay opens.

### 13.8 MAUI XAML constraints

- Never set `BindingContext` and `IsVisible` on the same element inside a grid; put the visibility on a wrapper.
- No `FlexLayout`. Use `Grid`, `UniformColumnGrid` or `VerticalStackLayout`. The two `FlexLayout`s in
  `DiceQuizPage.xaml` are replaced during its migration.
- Overlay visibility lives on the overlay itself or on a wrapper, not on an element with its own `BindingContext`
  (the existing `PlayerPickerOverlay` sets `BindingContext`; its visibility stays inside the control).
- Sizes, colours, radii and spacings come from resources with `DynamicResource` / `StaticResource`.

### 13.9 Decisions

Martin approved the games spec with these decisions:

1. **Player chip:** the player chip is removed from the header. "Spieler wechseln" is offered in the pause overlay and
   in the start overlay ("Wer spielt?").
2. **"Später weiter" / "Beenden":** both always live in the pause overlay, which is opened by the back arrow in the
   header and by the Android back button; the pause stays available for everyone. Whether they are **also** shown as
   buttons in the game footer depends on the capability assessment area **Handy-Erfahrung**:
   - most experienced level (`PhoneExperience = Independent`): only in the pause overlay;
   - the other two levels (`SomeSupport`, `StrongSupport`) and installations without a saved assessment: also in the
     footer, following `ButtonPresentation`.

   The rule lives in one place, `IGameExitPlacementPolicy` (`Services/Quiz`), and the scaffold reads it.

### 13.10 Implementation notes (issue #136)

- `Controls/GameScaffoldView` draws the header, the game area (`GameContent`), the optional footer (`FooterContent`)
  and the help and pause overlays. Its state is `GameScaffoldViewModel` (`vm.Scaffold`); the eight game view models
  connect to it in `ViewModels/GameScaffoldClients.cs` through `IGameScaffoldClient`.
- The status pill joins level, progress and time with " · ". The time of timed puzzle levels is shown there; the low-time
  warning stays in red above the board.
- The footer collapses when it has neither visible game actions nor exit actions. "Karten umdrehen" (Finde Hugo) moved
  into the footer. The two `FlexLayout`s of Durchgerüttelt are replaced by `Controls/WrapLayout`.
- Deviations from 13.5, kept small on purpose:
  - The start briefing and the result are still cards in the game area (read aloud as before), not overlays. They appear
    before a round or after it, so nothing of the running game is covered.
  - The earlier leave questions ("Spiel wirklich verlassen?" / "Runde wirklich verlassen?") are replaced by the pause
    overlay, whose text says whether the game stays saved. "Beenden" still asks for the optional reason as before.
  - In Durchgerüttelt "Weiter", "Antworten" and "Überspringen" stay inside their cards instead of moving to the footer.
  - Back on the first "Wer spielt?" (which cannot be cancelled) leaves the game, as before.
- **Binding context inside controls (issue #137):** a control that hosts content given from outside (`GameScaffoldView`
  game area, footer and background; `BottomSheetView` content) must put that content into a `Grid` or another normal
  container. Never use a `ContentPresenter` for this: it is made for control templates and does not pass the
  `BindingContext` on, so bound texts, `BindableLayout` chips, `IsVisible` conditions and commands stop working.

### 13.11 Picture riddle in `GameScaffoldView` (issues #138, #142)

- The picture riddle reuses `RecallQuizPage` inside `GameScaffoldView` (header title **„Bilderrätsel“** via
  `GameScaffoldViewModel.GameTitle`, progress in the status pill, pause via Back).
- `PictureChoice` prompts show a framed photo (`PromptPhotoCard`) above 2–4 text chips. `PictureMatch` prompts show
  2–4 tappable photo cards in a two-column `UniformColumnGrid`.
- Below the options sits the neutral secondary button **„Kenne ich nicht“**: tapping it excludes the photo from future
  riddles (`PhotoViewRecord.IsExcludedFromRiddle`) without counting as an error. Caregivers can re-enable excluded
  photos per photo card in `GalleryEditPage`.
