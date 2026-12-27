# Servisačka: offline voice

Original Czech DropIt dialogue, generated on 2026-12-16 with the ElevenLabs
Eleven v4 model using Elara from the Infinity voice catalogue. Commercial use
of these generated recordings was confirmed for the project's paid plan.
The optional player uses these five local imports only. No custom voice clone,
runtime synthesis, key, account identifier, or download.

| Cue | Exact spoken line | Timing | Duration |
| --- | --- | --- | ---: |
| `guide_intro` | Jsem servisačka. Vyber díl a řeknu ti, co dělá. | First actual map visit, once per game process; dismissing or navigating cuts the line | 4.08 s |
| `service_ready` | Jakmile tě výztuha zastaví, stiskni é. | Aiming at the braced route; stop at the live countdown | 3.28 s |
| `service_break` | Třes se, betone! | Only after a real accepted release in klapka practice | 1.92 s |
| `raz_ready` | Seber závaží. Až ho máš, stiskni é. | Aiming on the Ráz route; stop when the pickup is really ready | 3.84 s |
| `impulse_ready` | Proleť kroužkem. Až se ukáže šipka, stiskni ji. | Preflight on the risky Boční impuls route; stop when the loan is ready | 3.92 s |

No `service_now` recording: the existing countdown, bright control and E prompt
remain silent and take priority. Hover, keyboard focus and the map's selected
skill descriptions are text-only. `-campaignWorkshopGuideVoice` also requires
`-campaignWorkshopGuide`. Exit, focus loss and global mute/pause prevent stacked
or resuming speech. Missing clips fail silently with the text unchanged. A
line's duration doesn't gate a control or delay a practice.

On disk: signed 16-bit little-endian PCM WAV, 48,000 Hz, mono. Exact checksums,
frame counts and preserved Unity import GUIDs are in `check_assets.py`; clip
peaks range from −2.09 to −2.00 dBFS. The five resource names, importer settings
and cue/skill behavior are unchanged.
