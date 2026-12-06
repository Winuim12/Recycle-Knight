# Task 4.2 — Player sound effects

[Listen to the review reel](review.wav). The sequence is four footsteps, swing, pickup, hurt and defeat.

The current game synthesizes its cues through `GameFeedback`. Hurt and defeat share the same falling tone, swing and pickup use the same rising pitch family, and player movement has no footstep cue. The proposed clips give those actions separate sound shapes.

| Asset | Duration | Intended trigger | Sound design |
| --- | --- | --- | --- |
| [step-a.wav](step-a.wav) | 100 ms | First alternating footstep | Soft heel impact with low filtered texture |
| [step-b.wav](step-b.wav) | 100 ms | Second alternating footstep | Slightly higher sole impact with a different texture |
| [swing.wav](swing.wav) | 135 ms | A committed player attack | Short air sweep with a muted snap |
| [pickup.wav](pickup.wav) | 205 ms | A trash item successfully enters the bag | Three soft rising notes |
| [hurt.wav](hurt.wav) | 160 ms | Actual HP loss without defeat | Low impact and quick falling pitch |
| [defeat.wav](defeat.wav) | 350 ms | The player reaches zero HP | Four descending notes with a soft low tail |
| [review.wav](review.wav) | 2.958 s | Review only | Sequence of the six original clips |

All files are original, non-looping 44.1 kHz mono 16-bit PCM WAV. They were synthesized locally in Python from seeded filtered noise and triangle-like oscillators with level envelopes. The file check verified format, duration, nonzero signal, zeroed start/end samples and peak headroom.

The six approved files are integrated in `Assets/Game/Content/Resources/Audio/Player/` as mono PCM, decompressed on load at 44.1 kHz. The reel remains a review artifact. The game keeps its synthesized cues for other events and plays these clips through the player action and footstep sources. See the tracker for Unity verification.

[Male and female hurt variants](hurt-variants/README.md) are available for asset review.
