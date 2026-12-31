# UX cohesion findings: Rigging and HomePort

OwnWaters should feel like one product. HomePort is the most mature app, so this review takes it as the reference and
asks where Rigging feels like a different product. SHIP comes in only where it shows a pattern the whole suite uses.

**What was compared**

| Repo | Branch | Commit |
| --- | --- | --- |
| HomePort | `origin/main` | `5313f3ec` |
| Rigging | `origin/main` | `73bad8b` |
| SHIP (spot checks only) | `origin/main` | `5be74b15` |

**Method.** Code and docs only, no live run. I read the layouts, pages, components, CSS and JS of both web apps,
HomePort's `docs/development.md` (its UI rules), `docs/docking.md`, `docs/branding/tokens.md` (suite contract C15)
and Rigging's `README.md` and `docs/configuration.md`. Nothing was rendered, so contrast and spacing claims come from
the CSS values, not from screenshots. Paths below are relative to each repo's root. "HP" means HomePort, "RG" means
Rigging.

**Impact** is about the person using the suite: **High** means they notice they left one app for another, or they hit
a step Josh's rules forbid (a setting only in Compose, a terminal step, a missing one-click path). **Medium** is a
visible inconsistency or a rough screen. **Low** is polish.

## Summary

| # | Area | Finding | Impact | Apps |
| --- | --- | --- | --- | --- |
| I1 | Interaction | Adding a host and docking Rigging need Compose settings and a restart | High | RG (HP too) |
| I2 | Interaction | Rigging has no Dock pairing page, so docking it is a manual config step | High | RG |
| I3 | First run | Rigging's first admin is made in a terminal; HomePort has a first-run page | High | RG |
| L1 | Navigation | No search or Ctrl+K in Rigging, docked or not | High | RG |
| L7 | Dock | Docked Rigging shows its own side menu next to HomePort's by default | High | RG |
| C1 | Components | Rigging saves per card, with no unsaved-changes bar or leave warning | High | RG |
| C2 | Components | Rigging's status words are free text; HomePort has exactly four | High | RG |
| W1 | Words | The same action is "Wire it with Rigging" in HomePort and "Rig" in Rigging | High | HP, RG |
| W2 | Words | The gate modes have two sets of names, and Rigging has no "some paths" mode | High | HP, RG |
| V1 | Visual | MudBlazor buttons and fields are 12px in Rigging, 8px in HomePort | Medium | RG |
| V2 | Visual | Every filled button in Rigging gets the brand gradient | Medium | RG |
| V3 | Visual | Rigging's card and section titles use off-token sizes | Medium | RG |
| V6 | Visual | Three kinds of status dot; an offline host is red | Medium | RG |
| L2 | Navigation | Header: theme and account menus are built differently | Medium | RG |
| L3 | Navigation | Back links instead of breadcrumbs; the Settings drawer swap | Medium | RG |
| L4 | Layout | Rigging content runs full width; HomePort caps forms at 720px | Medium | RG |
| L5 | Layout | No "Learn more" or "Read the guide" in Rigging's page header | Medium | RG |
| L6 | Mobile | Rigging's drawer collapses below 960px, HomePort's below 600px | Medium | RG |
| L8 | Dock | Docked links that open a new tab don't say so | Medium | RG |
| C3 | Components | Destructive actions are always red; confirm dialogs have no red button | Medium | RG |
| C4 | Keyboard | Escape doesn't close Rigging's dialogs | Medium | RG |
| C5 | Components | Toast wording and colour differ ("Saved." in green) | Medium | RG |
| C6 | Accessibility | Rigging's alerts keep MudBlazor's low-contrast text | Medium | RG |
| I4 | Interaction | Step-up ("confirm it's you") is ad hoc and needs a second click | Medium | RG |
| I5 | Interaction | Rig can stop on "Approve in HomePort" in another tab | Medium | HP, RG |
| I6 | Errors | Messages send people to the terminal where the UI could do it | Medium | RG |
| W3 | Words | "App" means a tab in HomePort and a compose project in Rigging | Medium | HP, RG |
| W4 | Words | Local account, sign-in labels and buttons are named differently | Medium | HP, RG |
| S1 | Sign-in | Rigging's sign-in page has several filled buttons and no folded password form | Medium | RG |
| S2 | Sign-in | No theme switch or password reveal on Rigging's sign-in pages | Medium | RG |
| V4 | Visual | Selected-item tint is 14% instead of the agreed 12% / 18% | Low | RG |
| V5 | Visual | Rigging cites tokens version 1; `tokens.md` names only HomePort and SHIP | Low | HP, RG |
| C7 | Accessibility | Links in text aren't underlined in Rigging | Low | RG |
| C8 | Components | Empty states repeat the header action, or sit under table headings | Low | RG |
| C9 | Components | Loading: bars and chatty text, no skeletons | Low | RG |
| C10 | Components | Times shown in UTC, relative times without the full time on hover | Low | RG |
| C11 | Code | Duplicate CSS classes with different values | Low | RG |
| I7 | Keyboard | No skip link or focus target for the main content | Low | RG |
| W5 | Words | Remove and Delete are used for the same kind of action | Low | RG |
| W6 | Words | Settings groups and names don't match HomePort's | Low | RG |
| W7 | Words | "Follow the system", "System" and "Auto" for one choice | Low | HP, RG |
| S3 | Sign-in | Rigging requires an authenticator for every admin without saying why | Low | RG |

What is already consistent, so nobody re-does it: the palette, status colours, font (self-hosted Inter), page title
size and 64px header in `src/Rigging.Web/Components/Layout/RiggingTheme.cs:19-96` match `docs/branding/tokens.md`
exactly; both apps build their menus from page attributes (RG `Components/Layout/Nav.cs`, HP `AdminNav`); both have
one `EmptyState` component with the same shape (RG `Components/Layout/EmptyState.razor`, HP
`Components/Layout/EmptyState.razor`); snackbars sit bottom centre for 4 seconds in both (RG `WebSetup.cs:26-30`,
HP `Components/UiSetup.cs:27-34`); the logos share the gradient and construction (RG `docs/branding/README.md`).

## 1. Visual language

### V1. MudBlazor buttons and fields are 12px in Rigging (Medium)

- Tokens 1.1 says to set 8px on `.mud-button` and outlined fields, because MudBlazor otherwise uses its 12px card
  radius: HP `docs/branding/tokens.md:250-252`. HomePort does it: HP `src/HomePort.Web/wwwroot/app.css:2122-2126`.
- Rigging sets `DefaultBorderRadius = "12px"` (RG `src/Rigging.Web/Components/Layout/RiggingTheme.cs:85`) and has no
  override in `src/Rigging.Web/wwwroot/app.css`. Its own plain-HTML sign-in fields and buttons are 8px
  (`app.css:155`, `app.css:176`), so Rigging doesn't even match itself between sign-in and admin.
- **Consistent:** copy HomePort's rule into Rigging's `app.css`.

### V2. The brand gradient is on every filled button (Medium)

- HomePort keeps the gradient for the page's one primary action (header action, the unsaved bar's Save, a dialog's
  confirm); every other filled button is flat brand blue: HP `src/HomePort.Web/wwwroot/app.css:2090-2106`, rule in HP
  `docs/development.md:734`.
- Rigging puts the gradient on every filled primary button: RG `src/Rigging.Web/wwwroot/app.css:1279-1282`. Rigging
  pages also often have more than one filled button: the app page has a filled **Open** in its header and a filled
  **Start** in its actions panel (RG `Components/Pages/AppDetail.razor:52-60`, `:103-106`); the rig run has a filled
  **Approve in HomePort** per step and then a filled **Open the app's page** (RG `Wiring/WirePanel.razor:65`, `:86`).
  The page reads louder than any HomePort page.
- **Consistent:** one gradient button per page or step; others flat blue, outlined or text, as in HomePort.

### V3. Card and section titles use off-token sizes (Medium)

- Agreed: card title 1.125rem / 600, section title 1.25rem / 600 (HP `docs/branding/tokens.md:199-200`).
- Rigging: `.rg-panel-title` 1.0625rem (RG `wwwroot/app.css:709`, which is SHIP's old value that the tokens retired),
  `.rg-section-title` 1.05rem / 650 (`app.css:504-505`), `.rg-subtitle` .9375rem (`app.css:716`). The overview's stat
  numbers are 1.75rem (`app.css:868`), bigger than the page title.
- **Consistent:** use the theme's `h6` (1.125rem) for panel titles and `h5` (1.25rem) for section titles, which
  `RiggingTheme.cs:93-94` already defines.

### V4. Selected-item tint (Low)

- Agreed: `rgba(37, 99, 235, .12)` light, `rgba(96, 165, 250, .18)` dark (HP `docs/branding/tokens.md:53`, `:72`).
- Rigging: 14% of primary for both the selected menu item and selected segments (RG `wwwroot/app.css:1285`,
  `:1133`). A small shift, but it is the thing the eye compares when moving between docked apps.

### V5. Token version and the tokens file's wording (Low)

- Rigging's CSS and theme cite "version 1" (RG `wwwroot/app.css:1-2`, `Components/Layout/RiggingTheme.cs:9`); the
  file is at 1.1 (HP `docs/branding/tokens.md:3`).
- Suite contract C15 already covers all three apps: HomePort owns the file, SHIP keeps an identical copy and Rigging
  links to HomePort's. But the file itself still says it is shared by "HomePort and SHIP" (`tokens.md:5-7`).
- **Consistent:** `tokens.md` names Rigging and its link arrangement, and Rigging's comments cite 1.1.

### V6. Status dots and pills (Medium)

- Rigging has three dot styles: `.rg-status-dot` (red unless "on", RG `wwwroot/app.css:1011-1021`), `.rg-dot` (grey
  unless "on", `app.css:1407-1418`) and the pill's dot (`app.css:922-934`). On the overview an offline host gets a red
  dot (RG `Components/Pages/Home.razor:129`). The tokens say red is for blocking errors only and something that may
  fix itself is amber (HP `docs/branding/tokens.md:134`); an agent that dropped its connection usually comes back.
- Rigging's warn and bad pills recolour the border and text but have no tint (`app.css:931-934`), while HomePort's
  status badge uses the shared tints.
- **Consistent:** one status component (see C2) with one dot, the tinted look, and amber for "offline, may recover".

## 2. Layout and navigation

### L1. No search or Ctrl+K (High)

- HomePort's header has a search pill with `Ctrl K` (HP `src/HomePort.Web/Components/Layout/HomePortHeader.razor:52-55`)
  that reaches tabs, admin pages and sub-pages (HP `docs/development.md:432-435`). SHIP has its own palette
  (SHIP `src/Ship.Portal/Components/Layout/CommandPalette.razor`).
- Rigging's header has none (RG `Components/Layout/MainLayout.razor:21-59`). When docked, Rigging's Dock script
  offers only `theme`, `navigate` and `sections` (RG `wwwroot/js/dock.js:7`), so the "one Ctrl+K" HomePort promises
  for docked apps (HP `docs/docking.md:88-90`) doesn't work inside Rigging, and Rigging's apps, hosts and DNS names
  can't be found from HomePort's search.
- Rigging is also the app with the most things to find (apps, containers, hosts, records, routes).
- **Consistent:** a Ctrl+K palette in Rigging with HomePort's look, plus the Dock `search` capability so docked
  Ctrl+K opens HomePort's search with Rigging's results under "Rigging · Apps".

### L2. Header menus are built differently (Medium)

- HomePort: theme is a System / Light / Dark group inside the account menu (HP `Components/Layout/HomePortHeader.razor:130-141`);
  the account entry is "Account" (`:79`); the account button is the avatar.
- Rigging: a separate theme icon menu labelled "Light or dark" with "Follow the system" (RG
  `Components/Layout/MainLayout.razor:33-38`); the account button shows the avatar and the full name as text
  (`:41-44`); the menu says "Your account", "Sign out", "Sign out everywhere" (`:47-56`).
- **Consistent:** same order and words as HomePort's menu, theme inside it, avatar-only button. "Sign out
  everywhere" fits better on the account's sessions page, as in HomePort.

### L3. Back links, no breadcrumbs, and the Settings drawer swap (Medium)

- HomePort sub-pages get a breadcrumb "group › parent › page" (HP `Components/Admin/AdminPageShell.razor:9-21`, rule
  at HP `docs/development.md:723`). Leaving admin is "← Portal" in the header's leading slot (HP
  `Components/Layout/AdminLayout.razor:31-34`). Groups in the drawer fold (`AdminLayout.razor:44-75`).
- Rigging uses a back link above the title (RG `Components/Parts/PageHeader.razor:4-7`), written three ways: an icon
  plus "Apps" (RG `Components/Pages/AppDetail.razor:47`), an icon plus "Hosts" via `PageHeader` (RG
  `Components/Pages/HostDetail.razor:42`) and a typed "← Back to the app" (RG `Wiring/WirePanel.razor:16`). The rig
  page builds its own title instead of using `PageHeader` (`WirePanel.razor:17-20`).
- Opening Settings replaces the whole drawer with a second menu and puts a "← Overview" pill in front of the logo
  (RG `Components/Layout/MainLayout.razor:24-27`, `:62-94`), so the brand moves sideways on that click.
- **Consistent:** `PageHeader` everywhere, breadcrumbs on sub-pages (Apps › Immich › Rig), the way out in the same
  slot HomePort uses, and the logo never moves.

### L4. Content width (Medium)

- HomePort: `MaxWidth.Large` and a 720px content column on settings pages, `Wide` only for lists and tables (HP
  `Components/Layout/AdminLayout.razor:78`, HP `docs/development.md:730-731`).
- Rigging: `MaxWidth.False` (RG `Components/Layout/MainLayout.razor:109`); the 720px cap exists (`.rg-settings`, RG
  `wwwroot/app.css:592-594`) but only some panels use it. On a wide monitor Rigging's forms stretch edge to edge.
- **Consistent:** HomePort's rule: forms at most 720px, lists and tables wide.

### L5. Page header anatomy (Medium)

- HomePort's page header has a one-line description, an optional "Read the guide" link and a folded "Learn more" for
  the longer story (HP `Components/Admin/AdminPageShell.razor:29-46`, rule at HP `docs/development.md:720`).
- Rigging's `PageHeader` has a subtitle only (RG `Components/Parts/PageHeader.razor`). Long help is inline paragraphs:
  the add-host flow has four blocks of explanation and shell commands in the page (RG
  `Components/Pages/Hosts.razor:43-44`, `:74-76`, `:111-121`).
- **Consistent:** the same header with "Learn more" and "Read the guide" (to Rigging's docs).

### L6. Narrow widths (Medium)

- HomePort's admin drawer stays from 600px up (HP `Components/Layout/AdminLayout.razor:40`, `Breakpoint.Sm`).
- Rigging uses MudBlazor's default breakpoint and hides the menu button only from 960px (RG `wwwroot/app.css:269-273`,
  `Components/Layout/MainLayout.razor:60`). On a tablet Rigging is a hamburger app, HomePort is not.
- Rigging's tables turn into cards under 700px (`app.css:1080-1110`), HomePort's lists change under 600px (HP
  `docs/development.md:581`). Pick one phone breakpoint for the suite.

### L7. Docked Rigging shows two menus by default (High)

- HomePort's docking guide says a docked app's sections sit in HomePort's top bar (HP `docs/docking.md:75-76`).
- Rigging keeps its own side menu when docked unless an admin turns on "Show navigation in HomePort's top bar"
  (RG `wwwroot/js/dock.js:29-30` "Off by default", `Components/Setup/DockedCard.razor:8-11`). Inside HomePort's frame
  that means HomePort's sidebar and Rigging's sidebar side by side, the clearest "two apps" moment in the suite.
- The switch saves at once and reloads the page (`DockedCard.razor:41`), unlike any other setting.
- **Consistent:** sections in HomePort's bar by default when docked; the setting, if kept, is for people who want the
  old look.

### L8. Docked links that open a new tab (Medium)

- In Rigging, Users, Sign-in and API tokens never load in a frame, so docked they open a new tab
  (RG `Components/Layout/Nav.cs:61-62`, `Components/Layout/MainLayout.razor:83`). Nothing in the menu says so.
- HomePort marks such links "(opens in a new window)" for screen readers (HP `Components/Admin/AdminPageShell.razor:35`).
- **Consistent:** an "opens in new window" icon and hidden text on those entries, matching HomePort.

## 3. Components

### C1. Save model (High)

- HomePort has one save model: a sticky "Unsaved changes · Discard · Save" bar, no Save per card, and a warning when
  leaving with changes (HP `docs/development.md:664-695`, HP `Components/Admin/UnsavedChangesBar.razor`). SHIP has the
  same idea (SHIP `src/Ship.Portal/Components/Settings/SettingsPanelView.razor`).
- Rigging has a Save button per card in 11 files, for example RG `Components/Setup/PublicAddressCard.razor:27`,
  `Components/SignInAdmin/LdapPage.razor`, `Components/SignInAdmin/SignInSettingsPage.razor`; some switches save
  instantly and reload (RG `Components/Setup/DockedCard.razor:9`, `:41`); and nothing warns on leaving (no
  `NavigationLock` anywhere in Rigging).
- A person who learned HomePort's settings will edit a Rigging card, scroll on, and lose the change.
- **Consistent:** port `UnsavedChangesBar` and `FormSnapshot` from HomePort.

### C2. Status vocabulary (High)

- HomePort: exactly four words, **Off**, **Needs setup**, **OK**, **Problem**, one colour each (HP
  `Components/Admin/StatusBadge.razor:1-3`, rule at HP `docs/development.md:738-744`). A page may name a state more
  exactly but keeps the colour.
- Rigging's `Pill` takes any text and tone (RG `Components/Parts/Pill.razor`). In use: Online, Offline, Connected,
  Healthy, Unhealthy, Running, Stopped, OK, Missing, Wrong address, Not checked, Problem, Expired, Not set up, Needs
  setup, Ready, "Checking DNS against it", "12 days left" (for example RG `Components/Pages/Home.razor:178-185`,
  `Components/Setup/PublicAddressCard.razor:11`). Some "good" states have no colour on the text, only the dot
  (`wwwroot/app.css:930`).
- **Consistent:** the same four states as the base, with HomePort's `Label` idea for exact words. Container states
  (Running, Stopped) can stay as a separate, documented set, but connections and checks should use the four.

### C3. Destructive actions and confirmations (Medium)

- HomePort: a grey icon or a kebab "Delete" that turns red only on hover or focus, and a confirm dialog whose filled
  red button is the one red thing (HP `docs/development.md:498-501`, HP `wwwroot/css/admin-lists.css:220-229`).
- Rigging: red text buttons, always red, sometimes as the page's only header action ("Remove host", RG
  `Components/Pages/HostDetail.razor:44`; "Remove", RG `Components/Setup/ConnectionsPanel.razor:100`; "Delete", RG
  `Components/SignInAdmin/SignInSettingsPage.razor:61`). Confirmations are MudBlazor's plain message box with
  ordinary buttons (RG `Components/Pages/AppDetail.razor:787`, `Components/Pages/Containers.razor:327`,
  `Components/Pages/ReverseProxy.razor:242`, `Wiring/WirePanel.razor:605`, `:630`, and more).
- **Consistent:** port HomePort's `ConfirmAsync` and the danger icon style.

### C4. Escape and focus in dialogs (Medium)

- HomePort closes every admin dialog with Escape and returns focus to the button that opened a form (HP
  `Components/Layout/AdminLayout.razor:19`, HP `docs/development.md:490-495`).
- Rigging's `<MudDialogProvider />` has no `CloseOnEscapeKey` (RG `Components/Layout/MainLayout.razor:17`), and
  there's no focus helper.
- **Consistent:** the same provider settings and focus helper.

### C5. Toasts (Medium)

- HomePort: success is short, names the thing, has no trailing period and is a neutral toast ("Token copied",
  `Severity.Normal`, HP `Components/Admin/ApiTokensPage.razor:386`; rule at HP `docs/development.md:698-700`). It also
  shows a close icon and at most three (HP `Components/UiSetup.cs:31-34`).
- Rigging: green "Saved." and "Copied." (RG `Components/Pages/HostDetail.razor:499`,
  `Components/SignInAdmin/AccountPage.razor:325`, `Components/Tokens/ApiTokensSection.razor:120`,
  `Components/Pages/Hosts.razor:385`); no close icon or limit (RG `WebSetup.cs:26-30`).
- **Consistent:** "Sign-in settings saved", "Command copied", neutral, HomePort's snackbar settings.

### C6. Alert contrast (Medium)

- HomePort rewrites MudBlazor alert text to reach 5:1 on the tint, because MudBlazor's own is 2.7:1 to 3.6:1 (HP
  `docs/development.md:767-772`).
- Rigging has 71 `MudAlert`s and no `.mud-alert` rule in `wwwroot/app.css`, so its warnings and errors keep the low
  contrast. Rigging leans on alerts more than HomePort for page-level messages (for example the whole step-up prompt
  is inside an info alert, RG `Components/Pages/HostDetail.razor:143-172`).
- **Consistent:** copy HomePort's alert CSS.

### C7. Links in text (Low)

- HomePort underlines links in text always (HP `docs/development.md:765-766`). Rigging colours them only (RG
  `wwwroot/app.css:1056-1058`), which fails WCAG 1.4.1 for blue on grey text.

### C8. Empty states (Low)

- HomePort: leave the empty state's action out when the same button is in the header; never show column headings
  over nothing (HP `docs/development.md:522-525`, `:583-584`).
- Rigging's Hosts page shows **Add host** both in the header and in the empty state (RG
  `Components/Pages/Hosts.razor:25`, `:137-143`); the app's Ports tab says "No published ports." and then draws the
  table headings anyway (RG `Components/Pages/AppDetail.razor:242-246`).

### C9. Loading (Low)

- Both use a thin progress bar. Rigging adds a sentence under it that changes per page ("Looking at your hosts…",
  "Asking your hosts…", "Asking Arcane…": RG `Components/Pages/Apps.razor:29-30`,
  `Components/Pages/SettingsOverview.razor:18-19`, `Components/Pages/AppDetail.razor:94`, `:210`). HomePort uses skeletons
  for content that's on its way (31 `MudSkeleton`s in HP `src/`). Not wrong, but the two apps "wait" differently.

### C10. Times (Low)

- HomePort shows times in the viewer's zone with the full date on hover (`LocalTime`, HP `docs/development.md:485-489`).
- Rigging prints a clock time in UTC ("until 14:05 UTC", RG `Components/Pages/Hosts.razor:60`) and relative times as
  plain text without the full time.

### C11. CSS hygiene (Low)

- `.rg-code` is defined twice with different font sizes (RG `wwwroot/app.css:487-496` and `:1395-1400`), and
  `.rg-field-row` twice (`:596` and `:816`). The later one wins silently.

## 4. Interaction patterns

### I1. Settings only in Compose (High)

Josh's rule is one-click features in the UI and no settings hidden in Compose files.

- **Adding a host** stops with "Set `Rigging__PublicUrl` ... in Rigging's environment and restart it" (RG
  `Components/Pages/Hosts.razor:35-38`, `:325`). That is the first thing a new user does.
- **Docking** Rigging needs `Rigging:FrameAncestors` in config and a restart (RG `docs/configuration.md:12`, `:396`).
- **Where break-glass works** is `Rigging:SignIn:LocalNetworks`, config only (RG `docs/configuration.md:13`).
- The agent's compose snippet asks the person to edit `group_add` by hand with a number from a shell command (RG
  `Components/Pages/Hosts.razor:111-121`).
- Rigging's System settings page lists these values read-only and says they "need a restart to change" (RG
  `Components/Pages/SystemPage.razor:43`, `Components/Parts/EffectiveSettings.cs:16-26`), which makes the gap
  visible.
- Suite-wide: HomePort also keeps `PublicUrl`, `TrustedProxyNetworks` and `FrameAncestors` in environment variables
  (HP `docs/development.md:75-90`), and the two apps spell them differently: `FrameAncestors__0..n` (an array) in
  HomePort, a space-separated string in Rigging; `TrustedProxyNetworks` against `TrustedProxies`.
- **Consistent:** public address and frame hosts editable in the UI (with config as the first-start default, the way
  Rigging already treats sign-in providers, RG `docs/configuration.md:16`), and the same names and formats where
  config stays.

### I2. No Dock pairing page (High)

- HomePort docks an app with **Pair with <App>**: the app's own pairing page, then **Finish** (HP
  `docs/docking.md:25-46`). SHIP has one (SHIP `src/Ship.Portal/Components/Pages/ConnectDock.razor`).
- Rigging has no pairing page, so it falls into "ask its admin to add HomePort's address to the hosts it may be
  shown in" (HP `docs/docking.md:49-51`), which for Rigging means I1's config edit and restart.
- **Consistent:** a Rigging pairing page like SHIP's, so docking Rigging is the same clicks as docking SHIP.

### I3. First run (High)

- HomePort: a web page "Finish setting up HomePort" with a setup token, user name, password and a "Make Admin and
  sign in" button (HP `Components/Portal/FirstRunSetup.razor:17-100`).
- Rigging: `docker exec ... admin create <name>`, which prints an enrollment code, then sign in and set up an
  authenticator (RG `README.md:26-27`, `Components/Account/SignInSetup.razor:17-20`). The first screen of Rigging is a
  terminal.
- **Consistent:** HomePort's first-run page, reused, with Rigging's authenticator step after it.

### I4. Step-up, "confirm it's you" (Medium)

- HomePort has one reusable `StepUpField` placed inside the form of the sensitive action: "Two-factor code" or
  "Confirm with <provider>", or a tick when the sign-in already counts (HP `Components/Admin/StepUpField.razor:8-40`,
  used on 9 pages).
- Rigging has it in one place, written inline in an info alert, labelled "Authenticator code", and after
  re-signing in with a provider it says "come back here and click the button again" (RG
  `Components/Pages/HostDetail.razor:143-172`). That's two clicks for one action, and a different look from HomePort's.
- **Consistent:** port `StepUpField`, with the same words, and carry the action through so it runs after the
  confirmation.

### I5. Plans and approvals across apps (Medium)

- Rigging's "one button makes everything" (RG `Wiring/WirePanel.razor:18-20`) can stop on a step with a filled
  **Approve in HomePort** button that opens a new tab (`WirePanel.razor:63-67`), or a "See the plan in HomePort" link
  (`:137`). In HomePort the same thing is the **Plans** page: "Nothing changes until an Admin approves a plan here"
  (HP `Components/Admin/PlansPage.razor:12`).
- So one wait has two names, the person leaves Rigging to finish, and Rigging's run list only learns the result when
  they come back. That is the opposite of one click for the most important Rigging feature.
- **Consistent:** call it a plan in both apps, show it inside the docked frame instead of a new tab when docked, and
  let Rigging's run update by itself. Where the suite's trusted-writes opt-in (C23) applies, Rigging should say on
  the rig page that no approval will be needed.

### I6. Errors that send people to a terminal (Medium)

- "On the host, check it's running with `docker ps -a ...` and read why it stopped with `docker logs ...`" (RG
  `Components/Pages/HostDetail.razor:47-50`); "External sign-in is switched off (`admin sso off`)" (RG
  `Components/Layout/SignInBanners.razor:50`); "an admin gets it with `admin approve`" (RG
  `Components/Account/SignInSetup.razor:19`), although Users has an **Approve** menu item (RG
  `Components/SignInAdmin/UsersPage.razor:44`). The docs still say approval is a CLI step (RG
  `docs/configuration.md:143-144`).
- HomePort's rule is that errors say what to do next in the UI (HP `docs/development.md:700`).
- **Consistent:** point at the UI first (Users › Approve), keep commands in a "Learn more" for the cases the UI truly
  can't reach (a dead agent on another host).

### I7. Keyboard (Low)

- HomePort's portal starts with a "Skip to content" link and its admin main area is a focus target (HP
  `docs/development.md:572-574`, HP `Components/Layout/AdminLayout.razor:77`). Rigging has neither in
  `Components/Layout/MainLayout.razor`.

## 5. Words

### W1. Wire or rig (High)

- HomePort's tab editor: "Wire it with Rigging", "Rigging: wire an app" (HP `Components/Admin/TabDialog.razor:109-117`).
- Rigging: "Rig <app>", "Manage rigging", "Unrig", "Rig again" (RG `Components/Pages/AppDetail.razor:61-67`,
  `Wiring/WirePanel.razor:17`, `:94`, `:154`, `:332`), and the page answers at both `/wire` and `/rig` (RG
  `Wiring/WirePage.razor:1-2`). Rigging's own branding text says it "wires each app" (RG `docs/branding/README.md:3`).
- **Consistent:** one verb in both apps. "Rig" is the brand word but "Unrig" is odd in plain English; whichever is
  picked, HomePort's button and Rigging's button should say the same thing.

### W2. Gate modes and field labels (High)

HomePort has five access modes (HP `src/HomePort.Web/Gate/Proxy/GateSummary.cs:203-211`). Rigging offers four of them, with different names:

| Mode | HomePort (HP `src/HomePort.Web/Gate/Proxy/GateSummary.cs:204-211`) | Rigging (RG `Wiring/WirePanel.razor:226-229`) |
| --- | --- | --- |
| Sign-in for all | Sign-in everywhere | Everyone signs in |
| LAN skips sign-in | LAN skips sign-in | No sign-in at home, sign-in from outside |
| LAN only | LAN only (no sign-in, refuse others) | Only from home, no sign-in |
| Open | No sign-in, HomePort only routes | Anyone on the internet, no sign-in |
| Some paths | Sign-in on some paths | (not offered) |

Fields too: HomePort's gate editor says Address, Host, Backend URL, Mode, Who can open it (HP
`Components/Admin/GateAppEditor.razor:34-94`); Rigging says Web address, Where the app listens, Sign-in, Which group,
Who gets in (RG `Wiring/WirePanel.razor:185-233`). HomePort's tab editor says "Who sees it". Someone who rigs an app
in Rigging and opens it in HomePort's gate page can't match the words.

- **Consistent:** one glossary covering all five modes. Rigging's mode names are plainer (see "Rigging does this
  better") and could become the suite's; the fifth needs a plain name too, such as "Sign-in only on some paths".

### W3. App, tab and service (Medium)

- HomePort's launcher calls tabs "Apps" ("Apps" button, "Filter apps", HP
  `Components/Layout/HomePortHeader.razor:18`, HP `docs/development.md:565`); its admin calls the same things "Tabs".
- Rigging's "Apps" are compose projects and containers (RG `Components/Pages/Apps.razor`), plus "Install apps" (RG
  `Components/Library/LibraryPage.razor:3`), and it says "Portal tab" and "Tab name in HomePort" (RG
  `Wiring/WirePanel.razor:253`, `:267`).
- **Consistent:** app = the thing that runs; tab = its entry in HomePort. HomePort's launcher can keep "Apps" since
  that is what people open, but the admin and Rigging should use "tab" the same way.

### W4. Local accounts and sign-in words (Medium)

| | HomePort | Rigging |
| --- | --- | --- |
| The account that isn't from a provider | "Sign in with a password", local account (HP `Components/Portal/SignIn.razor:92`) | "local admin account", "break-glass account" (RG `Components/Account/SignIn.razor:27`, `Components/Layout/SignInBanners.razor:44`) |
| User field | "User name or email" (HP `SignIn.razor:119`) | "User name" (RG `SignIn.razor:36`) |
| Submit | "Sign in" (HP `SignIn.razor:134`) | "Continue" (RG `SignIn.razor:48`) |
| Remember | "Remember me" (HP `SignIn.razor:132`) | "Remember me for N days" (RG `SignIn.razor:46`) |
| Second factor | "Two-factor code" (HP `Components/Admin/StepUpField.razor:28`) | "Authenticator code" (RG `Components/Pages/HostDetail.razor:150`) |

Both use "Sign in" and "Sign-in" well and never "log in". "Break-glass" is jargon; "local account" plus one sentence
on when to use it would match HomePort.

### W5. Remove and Delete (Low)

- Rigging's "Remove host" carries a Delete icon (RG `Components/Pages/HostDetail.razor:44`); a sign-in provider is
  "Delete" (RG `Components/SignInAdmin/SignInSettingsPage.razor:61`), a connection "Remove" (RG
  `Components/Setup/ConnectionsPanel.razor:100`). Suggested rule for both apps: Delete when it's gone for good, Remove
  when the thing itself lives on (a host, a connection).

### W6. Settings structure (Low)

- HomePort's admin groups: People, Portal, Sign-in, Access, System, Plugins; Audit log is under System (HP
  `docs/development.md:424-426`).
- Rigging's Settings groups: (none), Connections, Access, System (RG `Components/Layout/Nav.cs:34-42`). Audit log is
  under Access (RG `Components/Pages/Audit.razor:3`); "Expiring" is a report listed as a setting (RG
  `Components/Pages/SettingsExpiring.razor:2`); "System settings" is read-only (RG `Components/Pages/SystemPage.razor:13`);
  the main menu says "Reverse proxy" and Settings says "Reverse proxies" (RG `Components/Pages/ReverseProxy.razor:2`,
  `Components/Pages/SettingsProxies.razor:2`); HomePort is "Portals" (RG `Components/Pages/SettingsPortals.razor:2`).
  Rigging also has two setup checklists, "Get started" on the overview and "Finish setting up" in Settings (RG
  `Components/Pages/Home.razor:36`, `Components/Pages/SettingsOverview.razor:28`).
- **Consistent:** the same group names where the meaning is the same (Sign-in, Access, System), Audit log under
  System, one checklist.

### W7. The theme choice (Low)

- Rigging: "Follow the system" (RG `Components/Layout/MainLayout.razor:35`). HomePort: "System" in the account menu
  (HP `Components/Layout/HomePortHeader.razor:141`) but "Light · Dark · Auto" on its sign-in page (HP
  `docs/development.md:536-537`). Tokens say "System / Light / Dark" (HP `docs/branding/tokens.md:210`). Use that
  everywhere, HomePort's sign-in page included.

## 6. First run and sign-in

First run is I3 above. The sign-in pages:

### S1. One filled action per step (Medium)

- HomePort: each sign-in step has exactly one filled action, the rest outlined or links; in the "provider first"
  layout the password form folds under "Sign in with a password" (HP `docs/development.md:536-540`, HP
  `Components/Portal/SignIn.razor:90-94`, `:134`, `:142`).
- Rigging: every provider button and the **Continue** button are filled gradient buttons (RG
  `Components/Account/SignIn.razor:48`, `:118`), and the password form is always open under the providers
  (`:21-49`). With Entra and SHIP both set up, the page shows three identical loud buttons.
- **Consistent:** HomePort's structure: first provider filled, others outlined, password form folded.

### S2. Theme switch, password reveal, background (Medium)

- HomePort's sign-in layout has a theme row under the card, a show-password button and a quiet brand gradient when no
  photo is set (HP `Components/Layout/SignInLayout.razor:5-22`, HP `Components/Portal/SignIn.razor:125`).
- Rigging's has none of these (RG `Components/Layout/SignInLayout.razor:6-14`). Rigging's sign-in, recovery, setup and
  code pages could reuse HomePort's `SignInChrome` wholesale.

### S3. The authenticator requirement (Low)

- Every Rigging admin must use an authenticator (RG `Components/Account/SignInSetup.razor:17-19`); in HomePort two-factor
  is optional and step-up covers sensitive actions. A stricter rule for the backend makes sense, but the page should
  say why in one line, so it doesn't read as a different product's policy.

## Rigging does this better

These are worth taking into HomePort (and SHIP).

1. **A live preview of the result.** The rig form has "What a visitor goes through" next to the fields, updating as
   you choose (RG `Wiring/WirePanel.razor:299-330`). HomePort's gate editor could show the same chain.
2. **A run you can watch.** Rigging shows each step with its own state and message while it works, with a screen-reader
   state on each (RG `Wiring/WirePanel.razor:41-70`). HomePort's longer jobs (imports, backups) could use it.
3. **Plain gate words.** "Only from home, no sign-in" beats "LAN only (no sign-in, refuse others)", and "Where the app
   listens" beats "Backend URL" (RG `Wiring/WirePanel.razor:226-229`, `:285`).
4. **Filters you can link to.** The Apps page's segments show a count each and keep the choice in the address (RG
   `Components/Pages/Apps.razor:63-70`).
5. **Tables that become cards on a phone**, with each cell labelled (RG `wwwroot/app.css:1080-1110`).
6. **Where each setting comes from.** Rigging's System settings page lists every bootstrap value, its default and what
   it does (RG `Components/Pages/SystemPage.razor`, `Components/Parts/EffectiveSettings.cs:16-26`). I found no
   HomePort page like it.
7. **Confirmations that say what you'd lose.** Redeploy checks what the containers keep outside their volumes and
   says so before asking (RG `Components/Pages/AppDetail.razor:774-787`).
8. **An overview that answers "is anything wrong?"** Stat tiles, a "Needs attention" list and "Nothing needs you"
   when all is well (RG `Components/Pages/Home.razor:60-117`).

## Suggestions

The plan in one line: Rigging adopts HomePort's patterns by copying HomePort's components wholesale, the way the
suite already reuses code, and HomePort takes a few of Rigging's better ideas in return. Each item names its owner
and the findings it closes. "Port" means copy the HomePort component and adjust names, not redesign it.

### Decisions for Josh

These change what people see in more than one app, so Josh picks. Suite's recommendation comes first.

**Decided 2026-12-30:** D1 Rig / Unrig (Josh kept Rigging's verb, so HomePort changes instead), D2 and D4 as
recommended, D3 copy now. The words are in the [glossary](glossary.md).

| # | Decision | Recommendation | Alternative |
| --- | --- | --- | --- |
| D1 | One verb for what Rigging does to an app (W1) | **Wire / Unwire**, with Rigging as the product name. It's plain English, contract C7 already says "Wire this app" and "Unwire", and HomePort's button already says "Wire it with Rigging" | Rig / Unrig everywhere, HomePort included |
| D2 | Names for the five access modes (W2) | **Rigging's plain names** suite-wide: "Everyone signs in", "No sign-in at home, sign-in from outside", "Only from home, no sign-in", "Anyone on the internet, no sign-in", plus "Sign-in only on some paths" for HomePort's fifth mode. HomePort's gate page changes its labels | Keep HomePort's names and change Rigging's |
| D3 | How the shared UI travels (all Port items) | **Copy now, share later.** Rigging copies HomePort's components into its repo today; a shared `OwnWaters.UI` package comes once the components settle, so no app waits on a package | A shared package first |
| D4 | Status words (C2) | **HomePort's four** (Off, Needs setup, OK, Problem) for connections and checks in every app, plus one documented set for container states (Running, Stopped, Restarting) | Free text per app, as now |

### Wave 1: the "two apps" moments (High)

Rigging owns all of these unless said otherwise.

1. **Settings in the UI, Compose as the floor** (I1). Josh decided this for Rigging on 2026-12-30. Public address,
   frame hosts and break-glass networks become one-click settings; config stays the first-start default. Use
   HomePort's names and formats where a value stays in config (`TrustedProxyNetworks`, `FrameAncestors` as a list).
   HomePort does the same for its own `PublicUrl`, `TrustedProxyNetworks` and `FrameAncestors`.
2. **A Dock pairing page** (I2), ported from SHIP's `ConnectDock.razor`, so docking Rigging is the same clicks as
   docking SHIP. This is Rigging #7, unblocked by item 1.
3. **A first-run page** (I3), ported from HomePort's `FirstRunSetup.razor`, with Rigging's authenticator step after it
   and one line saying why Rigging requires it (S3).
4. **Sections in HomePort's bar by default when docked** (L7). The setting stays for people who want Rigging's own menu.
5. **Search** (L1): the Dock `search` capability first, so HomePort's Ctrl+K finds Rigging's apps, hosts and records
   while docked; then a Ctrl+K palette in standalone Rigging with HomePort's look.
6. **The save model** (C1): port `UnsavedChangesBar` and `FormSnapshot`, and add a leave warning.
7. **Status words** (C2, D4): one status component, ported from HomePort's `StatusBadge` with its `Label` idea, for
   connections and checks; container states as their own documented set.
8. **The words** (W1, W2, W3, W4, D1, D2): one glossary, added below once Josh picks D1 and D2. Rigging and HomePort
   change their labels in the same week so they never disagree for long. Rigging drops one of its two routes,
   `/wire` or `/rig`, and redirects the other.

### Wave 2: visible inconsistencies (Medium)

9. **A shared-look pass in Rigging's CSS** (V1, V2, V3, V6, C6, C7): 8px buttons and fields, one gradient button per
   page, the theme's title sizes, one status dot with amber for "offline, may recover", and HomePort's alert contrast
   and link underline rules. This is mostly copying rules from HomePort's `app.css`.
10. **Page shell** (L3, L4, L5): `PageHeader` everywhere with breadcrumbs, "Learn more" and "Read the guide"; forms
    at most 720px wide; the logo never moves; Settings keeps the same drawer.
11. **Header menu** (L2, W7): theme inside the account menu, avatar-only button, HomePort's order and words. "System /
    Light / Dark" in every app, HomePort's sign-in page included.
12. **Dialogs, confirmations and toasts** (C3, C4, C5): port `ConfirmAsync`, the danger icon style, the dialog
    provider settings with Escape and the focus helper, and HomePort's snackbar settings and wording.
13. **Step-up** (I4): port `StepUpField` with the same words, and run the action after the confirmation instead of
    asking for a second click.
14. **Plans** (I5): call it a plan in both apps. When Rigging is docked, its approval opens HomePort's Plans page in
    HomePort, not in a new tab, and Rigging's run updates by itself. Rigging says on the wire page when C23's trusted
    writes mean no approval is needed. HomePort and Rigging share this one.
15. **Sign-in pages** (S1, S2): reuse HomePort's `SignInChrome` wholesale: one filled action, the password form folded
    under "Sign in with a password", the theme row and the password reveal.
16. **Errors point at the UI** (I6): Users › Approve before `admin approve`, and commands only in "Learn more" for
    what the UI can't reach. Fix `docs/configuration.md` to match.
17. **Narrow widths** (L6): one suite phone breakpoint at 600px, and HomePort's drawer breakpoint in Rigging.
18. **New-window links when docked** (L8): the same icon and hidden text as HomePort.

### Wave 3: polish (Low)

19. V4 selected tint, C8 empty states, C9 loading, C10 times with `LocalTime`, C11 duplicate CSS, I7 skip link, W5
    Remove and Delete, W6 settings groups (Sign-in, Access, System, with Audit log under System and one setup
    checklist).
20. **Tokens file** (V5): keep C15 as agreed (HomePort owns `tokens.md`, SHIP keeps a copy, Rigging links to
    HomePort's). HomePort updates the file's opening lines to name Rigging and its link, and Rigging's comments cite
    1.1.

### What HomePort takes from Rigging

21. Plain gate words (D2), and "Where the app listens" for "Backend URL".
22. A live "What a visitor goes through" preview in the gate editor.
23. A run you can watch, step by step, for imports and backups.
24. Filters with counts that stay in the address, and tables that become labelled cards on a phone.
25. A read-only "Where each setting comes from" page under System.
26. Confirmations that say what you'd lose.
27. An overview answer to "is anything wrong?" for the portal admin.

### How this gets done

- Suite sends each app chat its items once this file merges. Each item becomes that app's PR, with the suite's
  adversarial review rounds, then a deploy so Josh can see it live.
- Wave 1 goes before Rigging adds new screens. A new Rigging screen uses the ported components from the start.
- The glossary from D1 and D2 lands in `docs/glossary.md` in this repo, and HomePort's and Rigging's UI rules link to it.
- After Wave 2, a second review against a live run (rendered pages, contrast, docked view, phone widths) checks what
  this code-only pass couldn't.
