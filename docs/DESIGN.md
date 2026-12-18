# Design Guidelines

Design rules for the whole Erinnerfant app, inspired by Samsung One UI ([#133](https://github.com/frogsters/Erinnerfant/issues/133)).
Erinnerfant is a digital companion for older people. Screens should be calm, readable and easy to tap, and they should
look the same everywhere: the call screen, the start page, contacts, galleries, settings and games.

Status: proposal for Martin's approval. No screen has been rebuilt yet. The first screen to follow these rules is the
call screen with the ongoing-call banner.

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
- The call screen may use a darker, calm background in every theme, as phone apps do, as long as contrast holds.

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

- The setup assistant sets the mode from the capability assessment (\`CapabilityProfile\`): **Sehen** and **Erfahrung mit
  dem Handy** decide it. Proposal: both independent → \`IconWithLabel\`; one of them needs some support →
  \`LargeIconWithLabel\`; seeing needs strong support → \`TextOnly\`.
- The caregiver can change it later in the settings (Darstellung), shown as preview cards.
- The mode applies to all buttons of the app, not only the phone.
- Proposed mapping is an open decision for Martin (section 12).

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
which may always show a short label.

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

Open decisions for Martin:

- Mapping of the capability assessment to the three button modes (proposal in section 7).
- Whether answer and hang-up always show a short label under the round icon.
- Whether the call screen uses a dark background in the light theme.
