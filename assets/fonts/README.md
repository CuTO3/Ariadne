# Fusion Pixel 12px Mono zh-Hans

Bundled for Ariadne. Copyright (c) 2022, TakWolf.
[Official upstream release 2026.11.10](https://github.com/TakWolf/fusion-pixel-font/releases/tag/2026.11.10)
· [12px monospaced OTF download](https://github.com/TakWolf/fusion-pixel-font/releases/download/2026.11.10/fusion-pixel-font-12px-monospaced-otf-v2026.11.10.zip).

- Official release archive SHA-256: `92aa7958879fb9bbf0f8518184a9641b83dd9543397bdf5d1c53cb6cd75c111a`.
- Original `fusion-pixel-12px-monospaced-zh_hans.otf` SHA-256: `1b71a1e61f71da89455790fc585f88b2aedbae608f1785c8eb6ec104c43ebd7e`.

The bundled ZIP contains the unmodified Simplified Chinese OTF (including Latin),
its SIL Open Font License 1.1 (`OFL.txt`), and all upstream notices under
`LICENSES/` for Ark Pixel, Cubic 11, and Galmuri. Only the other language
variants were omitted. The font is not sold separately. Keep the license and
copyright notices with the font when redistributing it.

On first use the application places this font and its notices under
`var/cache/fonts/fusion-pixel-12px-zh-hans-2026.11.10/` without system installation.

## Ariadne Ember

Noita uses Ariadne Ember, derived from the Fusion Pixel release above under
SIL OFL 1.1. The derivative uses beveled corners and wider spacing.
Run `py -3 ops/build-ember.py` with fontTools installed to regenerate
`AriadneEmber.zip`. Keep the bundled upstream notices with the font.
The loader checks the OTF digest in NoitaTypography.cs before use.

## Other theme faces

The same OFL source and notices are bundled with four more derivatives.
Use `py -3 ops/build-ember.py NAME` with Summit (Celeste), Thorn (Blasphemous),
Mercy (UNDERTALE), or Rune (DELTARUNE). These are Ariadne variants with
individual proportions, spacing, slant and corner treatments.
