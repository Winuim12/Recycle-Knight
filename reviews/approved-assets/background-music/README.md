# Task 4.3 — Campus Trail

[Listen to the full track](campus-trail.wav) · [Listen across the loop seam](loop-seam.wav)

*Campus Trail* is an original instrumental for Recycle Knight's shared background music. It has a warm retro-adventure sound with a bell-like melody, plucked chords, a soft bass and light percussion. The 32-bar arrangement moves through four eight-bar phrases at 100 BPM.

| File | Purpose |
| --- | --- |
| [campus-trail.wav](campus-trail.wav) | Full 76.8-second, 44.1 kHz stereo 16-bit PCM loop |
| [loop-seam.wav](loop-seam.wav) | The last bar followed by the first, with the join at 2.4 seconds |
| [render-bgm.py](render-bgm.py) | Editable score and deterministic synthesizer |

Loop from frame 0 through frame 3,386,879 and wrap to frame 0. The final phrase leads into the opening chord, and the note tails and stereo delays wrap across the boundary. The PCM verification confirmed continuous sample steps and slopes at the seam. FFmpeg measured −15.8 LUFS integrated and −5.0 dBFS true peak.

All sounds are synthesized by the renderer. To recreate the WAVs, run `python render-bgm.py` from this folder with NumPy installed. Repeated renders in the current environment produced the same SHA-256.

**Status** Approved and imported as `Assets/Game/Content/Resources/Audio/Music/campus-trail.wav`. Unity plays the full WAV through the existing persistent music source, preserving the original sample rate and stereo channels. The seam excerpt is for review.
