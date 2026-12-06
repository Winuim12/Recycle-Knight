"""Render the original Recycle Knight review loop with Python and NumPy."""

from pathlib import Path
import wave

import numpy as np


RATE = 44_100
BPM = 100
BEAT = 60.0 / BPM
BAR_COUNT = 32
FRAME_COUNT = round(BAR_COUNT * 4 * BEAT * RATE)
TWO_PI = 2 * np.pi
PITCHES = {"C": 0, "C#": 1, "D": 2, "E": 4, "F#": 6, "G": 7, "A": 9, "B": 11}

# One voicing per bar. The closing A suspension picks up into the first D chord.
CHORDS = (
    ("D2", "A2", "A3 D4 F#4 A4"), ("B2", "F#3", "A3 D4 F#4 B4"),
    ("G2", "D3", "B3 D4 F#4 G4"), ("A2", "E3", "A3 D4 E4 A4"),
    ("D2", "A2", "A3 D4 F#4 A4"), ("B2", "F#3", "A3 D4 F#4 B4"),
    ("E2", "B2", "G3 B3 D4 E4"), ("A2", "E3", "A3 C#4 E4 G4"),
    ("G2", "D3", "G3 B3 D4 F#4"), ("F#2", "A2", "A3 D4 F#4 A4"),
    ("E2", "B2", "G3 B3 D4 E4"), ("A2", "E3", "A3 C#4 E4 G4"),
    ("B2", "F#3", "A3 D4 F#4 B4"), ("G2", "D3", "G3 B3 D4 G4"),
    ("F#2", "A2", "A3 D4 F#4 A4"), ("A2", "E3", "A3 D4 E4 A4"),
    ("B2", "F#3", "B3 D4 F#4 A4"), ("G2", "D3", "G3 B3 D4 F#4"),
    ("D2", "A2", "A3 D4 F#4 A4"), ("C#3", "E3", "A3 C#4 E4 A4"),
    ("E2", "B2", "G3 B3 D4 E4"), ("D3", "F#3", "B3 D4 F#4 A4"),
    ("G2", "D3", "G3 B3 D4 G4"), ("A2", "E3", "A3 C#4 E4 A4"),
    ("D2", "A2", "A3 D4 F#4 A4"), ("B2", "F#3", "A3 D4 F#4 B4"),
    ("G2", "D3", "B3 D4 F#4 G4"), ("A2", "E3", "A3 C#4 E4 G4"),
    ("F#2", "A2", "A3 D4 F#4 A4"), ("E2", "B2", "G3 B3 D4 E4"),
    ("G2", "D3", "G3 B3 D4 F#4"), ("A2", "E3", "A3 D4 E4 A4"),
)

# Each phrase lists note, onset and length in quarter-note beats.
MELODY = (
    (("F#5", .5, .65), ("E5", 1.5, .32), ("D5", 2, 1.15), ("A4", 3.5, .25)),
    (("B4", 0, .85), ("D5", 1, .45), ("F#5", 1.75, 1.4), ("E5", 3.5, .25)),
    (("D5", 0, .75), ("B4", 1.0, .45), ("A4", 2, .4), ("B4", 2.75, .85)),
    (("E5", .5, 1.25), ("C#5", 2.5, .6), ("E5", 3.5, .25)),
    (("F#5", .5, .65), ("A5", 1.5, .65), ("F#5", 2.5, 1.1)),
    (("E5", 0, .4), ("D5", .75, .65), ("B4", 1.75, 1), ("D5", 3.25, .35)),
    (("G5", 0, .8), ("F#5", 1.25, .45), ("E5", 2, .65), ("D5", 3, .55)),
    (("C#5", 0, .8), ("E5", 1.5, .45), ("A4", 2.25, 1.1)),
    (("D5", 0, .65), ("G5", 1, .55), ("F#5", 2.25, .85), ("D5", 3.5, .28)),
    (("A5", .5, 1.25), ("F#5", 2, .65), ("E5", 3, .55)),
    (("G5", 0, .7), ("B5", 1, .4), ("A5", 1.75, .45), ("G5", 2.5, 1.1)),
    (("E5", 0, .8), ("C#5", 1.25, .48), ("E5", 2, .72), ("F#5", 3.5, .3)),
    (("A5", 0, .8), ("F#5", 1.25, .55), ("D5", 2.25, 1.05)),
    (("G5", 0, .7), ("D5", 1.25, .65), ("B4", 2.5, 1.15)),
    (("A4", 0, .52), ("D5", .75, .52), ("F#5", 1.5, .75), ("E5", 3, .6)),
    (("E5", 0, 1.4), ("D5", 2, .6), ("C#5", 3, .65)),
    (("B4", 0, 1.55), ("F#5", 2, .5), ("E5", 3, .65)),
    (("D5", .5, .75), ("B4", 2, 1.45)),
    (("A4", .5, .55), ("D5", 1.75, 1.55)),
    (("E5", 0, 1.25), ("C#5", 2, .7), ("B4", 3.25, .4)),
    (("G4", 0, .9), ("B4", 1.5, .5), ("E5", 2.5, 1.35)),
    (("F#5", 0, 1.3), ("D5", 2, .6), ("A4", 3, .55)),
    (("B4", .5, .45), ("D5", 1.25, .55), ("G5", 2.5, 1.1)),
    (("E5", 0, .75), ("C#5", 1.25, .5), ("A4", 2, 1.2)),
    (("F#5", .5, .65), ("E5", 1.5, .32), ("D5", 2, .9), ("A4", 3.25, .5)),
    (("B4", 0, .85), ("D5", 1, .45), ("F#5", 1.75, 1.05), ("A5", 3.25, .5)),
    (("G5", 0, .75), ("F#5", 1, .5), ("D5", 2, .8), ("B4", 3.25, .5)),
    (("C#5", 0, .8), ("E5", 1.5, .55), ("A5", 2.5, 1.1)),
    (("F#5", 0, .75), ("A5", 1.25, .48), ("F#5", 2.0, .42), ("D5", 2.75, .85)),
    (("E5", 0, .7), ("D5", 1, .5), ("B4", 2.25, 1.25)),
    (("G5", 0, .75), ("F#5", 1.25, .46), ("D5", 2.25, 1.2)),
    (("E5", 0, .75), ("D5", 1.5, .8), ("A4", 3.5, .28)),
)

ANSWER = {
    3: ("D4", "E4"), 7: ("E4", "G4"), 9: ("F#4", "A4"), 13: ("B3", "D4"),
    15: ("A3", "E4"), 17: ("G4", "D4"), 18: ("F#4", "A4"), 20: ("G4", "B4"),
    23: ("E4", "A4"), 25: ("D4", "F#4"), 29: ("G4", "E4"), 31: ("E4", "C#4"),
}


def frequency(note):
    midi = 12 * (int(note[-1]) + 1) + PITCHES[note[:-1]]
    return 440 * 2 ** ((midi - 69) / 12)


def tone(note, beats, voice):
    gate = BEAT * beats
    attack, tail = {
        "lead": (.017, .27), "pluck": (.009, .17), "bass": (.025, .17), "pad": (.23, .46),
    }[voice]
    t = np.arange(round((gate + tail) * RATE)) / RATE
    phase = TWO_PI * frequency(note) * t
    if voice == "lead":
        phase += .035 * np.sin(TWO_PI * 4.6 * t)
        signal = .81 * np.sin(phase) + .20 * np.sin(phase * 2.003) * np.exp(-4 * t)
        signal += .070 * np.sin(phase * 3.013) * np.exp(-9 * t)
        signal *= np.exp(-1.15 * t)
    elif voice == "pluck":
        signal = .72 * np.sin(phase) + .25 * np.sin(2 * phase) * np.exp(-10 * t)
        signal += .10 * np.sin(3 * phase) * np.exp(-15 * t)
        signal *= np.exp(-4.9 * t)
    elif voice == "bass":
        signal = (.88 * np.sin(phase) + .19 * np.sin(2 * phase) + .06 * np.sin(3 * phase)) * np.exp(-.65 * t)
    else:
        signal = .64 * np.sin(phase) + .25 * np.sin(phase * 1.0018) + .09 * np.sin(2 * phase)
        signal *= .92 + .08 * np.cos(TWO_PI * .26 * t)
    distance_to_end = (gate + tail - t) / tail
    envelope = np.sin(np.pi / 2 * np.clip(t / attack, 0, 1)) ** 2
    envelope *= np.sin(np.pi / 2 * np.clip(distance_to_end, 0, 1)) ** 2
    return signal * envelope


def percussion(rng, kind):
    length = .18 if kind == "kick" else .105
    t = np.arange(round(length * RATE)) / RATE
    if kind == "kick":
        phase = TWO_PI * (51 * t + .54 * (1 - np.exp(-27 * t)))
        signal = np.sin(phase) * np.exp(-25 * t)
    else:
        noise = rng.uniform(-1, 1, len(t))
        bright = noise - np.convolve(noise, np.ones(28) / 28, mode="same")
        signal = np.convolve(bright, np.ones(7) / 7, mode="same") * np.exp(-32 * t)
    fade = np.minimum(1, t / .009) * np.clip((length - t) / .024, 0, 1)
    return signal * fade


def place(bus, signal, beat, gain, pan=0):
    start = round(beat * BEAT * RATE) % FRAME_COUNT
    channel_weights = np.sqrt([(1 - pan) / 2, (1 + pan) / 2])
    stereo = signal[:, None] * (gain * channel_weights)
    contiguous = min(len(signal), FRAME_COUNT - start)
    bus[start:start + contiguous] += stereo[:contiguous]
    if contiguous < len(signal):
        bus[:len(signal) - contiguous] += stereo[contiguous:]


def compose():
    assert len(CHORDS) == len(MELODY) == BAR_COUNT
    bed = np.zeros((FRAME_COUNT, 2), dtype=np.float64)
    keys = np.zeros_like(bed)
    lead = np.zeros_like(bed)
    rng = np.random.default_rng(4300)
    for bar, (root, fifth, voicing) in enumerate(CHORDS):
        start = bar * 4
        chord = voicing.split()
        in_bridge = 16 <= bar < 24
        has_rhythm = bar >= 4 and bar != 31
        for index, pitch in enumerate(chord[:3]):
            place(bed, tone(pitch, 3.86, "pad"), start + .025 * index,
                  .051 if in_bridge else .042, (-.43, .38, -.14)[index])
        bass = ((0, root, 1.24), (1.5, fifth, .28), (2, root, 1.05), (3.5, fifth, .25))
        if in_bridge or bar in (0, 31):
            bass = ((0, root, 1.7), (2.5, fifth, .72))
        for index, (onset, note, length) in enumerate(bass):
            place(bed, tone(note, length, "bass"), start + onset, .17 if index == 0 else .12)
        pattern = (0, 2, 1, 3, 2, 1, 3, 2) if bar % 4 != 3 else (0, 1, 3, 2, 1, 2, 1, 3)
        for index, voice in enumerate(pattern):
            if in_bridge and index in (1, 5):
                continue
            time = index * .5 + (.026 if index % 2 else 0)
            place(keys, tone(chord[voice], .38, "pluck"), start + time,
                  .090 if index in (0, 4) else .064, -.35 if index % 2 == 0 else .29)
        for index, (note, onset, length) in enumerate(MELODY[bar]):
            place(lead, tone(note, length, "lead"), start + onset,
                  .214 if index == 0 else .185, .11)
        for index, note in enumerate(ANSWER.get(bar, ())):
            place(keys, tone(note, .45, "lead"), start + 1.55 + index * 1.86, .070, -.46)
        if has_rhythm:
            for onset in (0, 2.5) if not in_bridge else (0,):
                place(bed, percussion(rng, "kick"), start + onset, .091)
            for index, onset in enumerate((.5, 1.53, 2.5, 3.53)):
                place(bed, percussion(rng, "brush"), start + onset, .053 if index % 2 else .038,
                      .31 if index % 2 else -.31)

    # Circular delay and note tails cross the loop boundary sample-for-sample.
    eighth = round(BEAT * .5 * RATE)
    mix = bed + keys + lead
    mix += .12 * np.roll(lead[:, ::-1], eighth, axis=0)
    mix += .065 * np.roll(lead, round(eighth * 1.5), axis=0)
    mix += .075 * np.roll(keys[:, ::-1], eighth, axis=0)
    mix -= mix.mean(axis=0)
    mix *= 10 ** (-5 / 20) / np.max(np.abs(mix))
    return np.round(mix * 32767).astype("<i2")


def write_wave(path, pcm):
    with wave.open(str(path), "wb") as file:
        file.setnchannels(2)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(pcm.tobytes())


def main():
    directory = Path(__file__).parent
    song = compose()
    write_wave(directory / "campus-trail.wav", song)
    # Listen to the final four beats immediately followed by the first four.
    excerpt = round(4 * BEAT * RATE)
    write_wave(directory / "loop-seam.wav", np.concatenate((song[-excerpt:], song[:excerpt])))


if __name__ == "__main__":
    main()
