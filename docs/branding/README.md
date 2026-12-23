# OwnWaters brand brief

Decided 2026-12-22. The mark is drawn (`ownwaters-mark.svg` and its PNGs); the other lockups below are still to draw.

## Name

- **OwnWaters** in the wordmark, in prose and in repo names (`OwnWaters`, `OwnWaters-Dock`), like HomePort, SHIP
  and Rigging. Lowercase `ownwaters` only where a name must be lowercase (container images, package ids, domains).
- Each app is "part of OwnWaters": HomePort, SHIP, Rigging. The protocol is "the Dock protocol" (repo `OwnWaters-Dock`).
- Don't write "Own Waters", "OWNWATERS" or "Ownwaters".

## Words

| Use | Text |
|---|---|
| Headline tagline | **Your apps. Your hardware. Your cloud.** |
| Subline | One sign-in. One front door. Open source. |
| Family line | HomePort &#124; SHIP &#124; Rigging (bold, with light blue bars between) |
| App footer and About page | "Part of OwnWaters" linking to the OwnWaters repo |
| Licence | Stated in the README badge and footer (Apache-2.0), not in the tagline |

Sentence case everywhere, as in the apps' UIs.

## The mark

A **circle** with a big, puffy **white cloud resting on calm water**. The circle is new to the family; the apps use a house (HomePort), a shield (SHIP) and a rounded
square (Rigging).

- **Circle:** radius 30, nearly filling the 64x64 frame, with the family gradient at 135 degrees from `#2563eb` (top
  left) to `#0d9488` (bottom right).
- **Cloud:** a large top lobe in the centre, a smaller left lobe and a matching right lobe (three circles), over a body
  whose base is nearly flat. The bottom corners are the rounded undersides of the side lobes, and the base rises in a
  gentle arch in the middle, following the crest of the water below. The cloud spans about 70% of the circle's width
  and fills most of the upper two thirds.
- **Gap:** a thin, gently wavy band of the background gradient between the cloud and the water.
- **Water:** one filled white band, wide and low: long, gentle undulations (three crests, two troughs), slightly
  thicker in the middle than near the ends, with softly rounded ends. It spans about the same width as the cloud.
- Pure `#ffffff` symbol, no outlines, shadows or texture. No 16 px variant is needed: at 16 px the cloud, the gap and
  the water still read as three bands.

**No right-half shade, on purpose.** HomePort, SHIP and Rigging shade the right half of their container with `#0f172a`
at 14%. OwnWaters isn't an app; it's the umbrella over them, so its mark is meant to look a little different from the
app marks. It shares their colours and white symbol but keeps a single, unshaded gradient.

The gradient keeps the family's `#0d9488` teal end, so the umbrella still sits with the app marks.

## Lockups

| File | Contents |
|---|---|
| `ownwaters-mark.svg`, `ownwaters-mark-512.png`, `ownwaters-mark-128.png` | The mark alone (done) |
| `ownwaters-logo-light.png` | 1200x800 preview of the light lockup: mark, wordmark (Sora Bold), headline tagline (Inter Medium), and the family line "HomePort \| SHIP \| Rigging" in Sora Bold below (done, approved; preview only) |
| `ownwaters-logo-light.svg`, `-dark.svg` | Mark, wordmark, headline tagline, text as outlines (next, from the approved preview) |
| `ownwaters-family-light.svg`, `-dark.svg` | The logo plus the family line with the three app marks |
| `social-preview.svg`, `.png` | 1280x640, dark background `#0b1220` to `#0f172a`, accent `#5eead4` |
| `preview-sheet.png` | The OwnWaters mark at 16, 32, 64 and 128 px on light (`#ffffff`) and dark (`#0b1220`), next to HomePort, SHIP and Rigging (done) |

## Type and colour

- Wordmark and family line: **Sora Bold**; tagline: **Inter Medium** (both SIL OFL), text converted to outlines.
- Wordmark and family line `#0f172a` on light, `#f8fafc` on dark (separators `#93c5fd`);
  tagline `#475569` on light, `#94a3b8` on dark.
- App colours, corners and type inside the apps stay in the shared design tokens (HomePort's
  [`docs/branding/tokens.md`](https://github.com/joshlove007/HomePort/blob/main/docs/branding/tokens.md) for now).

## Rules

- Clear space of at least a quarter of the mark's width.
- Don't recolour, stretch, rotate or add effects. Never on a busy photo.
- Never use another project's logo next to ours as if affiliated (Organizr, Cosmos, Arcane and so on).
- Trademark search before 1.0 (only preliminary web checks so far).

## Re-rendering the PNGs

```sh
docker run --rm -v "$PWD:/w" -w /w alpine sh -c "apk add --no-cache rsvg-convert >/dev/null && \
  rsvg-convert -w 512 -h 512 ownwaters-mark.svg -o ownwaters-mark-512.png && \
  rsvg-convert -w 128 -h 128 ownwaters-mark.svg -o ownwaters-mark-128.png"
```
