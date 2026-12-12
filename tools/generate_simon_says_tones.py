"""Generates the four pad tones of "Klangfolge" (issue #46) in Resources/Raw/games/sounds/.

Warm marimba-like tones of a calm C major chord (C4, E4, G4, C5): a soft attack, the fundamental with a quiet octave and
the typical fourth partial of a marimba bar, and an exponential decay, 44.1 kHz mono, 0.65 s, encoded as Ogg Vorbis.
"""
import math
import struct
import subprocess
import tempfile
import wave
from pathlib import Path

RATE = 44100
DURATION = 0.65
TONES = {"c4": 261.63, "e4": 329.63, "g4": 392.00, "c5": 523.25}
TARGET = Path(__file__).resolve().parent.parent / "Resources" / "Raw" / "games" / "sounds"


def sample(frequency: float, t: float) -> float:
    attack = min(1.0, t / 0.008)
    release = min(1.0, (DURATION - t) / 0.05)
    body = math.exp(-t * 5.5) * (math.sin(2 * math.pi * frequency * t) + 0.18 * math.sin(4 * math.pi * frequency * t))
    bar = 0.12 * math.exp(-t * 18) * math.sin(2 * math.pi * frequency * 3.93 * t)
    return attack * release * (body + bar)


for name, frequency in TONES.items():
    frames = b"".join(struct.pack("<h", int(max(-1.0, min(1.0, 0.7 * sample(frequency, i / RATE))) * 32767)) for i in range(int(RATE * DURATION)))
    with tempfile.TemporaryDirectory() as tmp:
        wav = Path(tmp) / f"{name}.wav"
        with wave.open(str(wav), "wb") as out:
            out.setnchannels(1)
            out.setsampwidth(2)
            out.setframerate(RATE)
            out.writeframes(frames)
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", str(wav), "-c:a", "libvorbis", "-q:a", "5", str(TARGET / f"simon_{name}.ogg")], check=True)
