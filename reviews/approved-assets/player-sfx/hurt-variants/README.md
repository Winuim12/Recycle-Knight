# Task 4.2 — Character hurt variants

[Listen to both clips](review.wav) in order, male then female.

| Asset | Duration | Sound |
| --- | --- | --- |
| [hurt-male.wav](hurt-male.wav) | 178 ms | Impact with a short, low-pitched grunt |
| [hurt-female.wav](hurt-female.wav) | 186 ms | Impact with a short, higher-pitched gasp |

The two clips layer locally synthesized, nonverbal reactions over the [approved impact sound](../hurt.wav). Both are mono 16-bit PCM WAV at 44.1 kHz, with a peak of −8.5 dBFS and silent endpoints.

Both approved clips are integrated in `Assets/Game/Content/Resources/Audio/Player/`. The existing nonfatal HP-loss event chooses the clip for the active student. The comparison reel stays here for reference.
