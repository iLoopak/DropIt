# Servisačka: offline voice

Original Czech lines written for DropIt. Generated on 2026-12-16 using the
ElevenLabs Eleven v4 model and its default Laura voice, on a paid monthly plan
confirmed by the project owner. No custom voice clone. The optional player
uses only these exact five local imports; there is no runtime service, key,
account identifier, or voice download.

| Cue | Exact spoken line | Timing | Duration |
| --- | --- | --- | ---: |
| `guide_intro` | Jsem servisačka. Vyber díl a řeknu ti, co dělá. | First actual map visit, once per game process | 4.00 s |
| `service_ready` | Jakmile tě výztuha zastaví, stiskni é. | Aiming at the braced route; stop at the live countdown | 3.28 s |
| `service_break` | Třes se, betone! | Only after a real accepted release in klapka practice | 1.84 s |
| `raz_ready` | Seber závaží. Až ho máš, stiskni é. | Aiming on the Ráz route; stop when the pickup is really ready | 3.84 s |
| `impulse_ready` | Proleť kroužkem. Až se ukáže šipka, stiskni ji. | Preflight on the risky Boční impuls route; stop when the loan is ready | 4.00 s |

No `service_now` recording: the existing countdown, bright control and E prompt
remain silent and take priority. Hover, keyboard focus and the map's selected
skill descriptions are text-only. `-campaignWorkshopGuideVoice` also requires
`-campaignWorkshopGuide`. Exit, focus loss and global mute/pause prevent stacked
or resuming speech. Missing clips fail silently with the text unchanged.

On disk: signed 16-bit little-endian PCM WAV, 48,000 Hz, mono. Exact checksums
and frame counts are in `check_assets.py`; peak range is −3.64 to −2.00 dBFS.
At the source level, the audio gate never adds voice to a timed prompt.
