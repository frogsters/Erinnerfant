"""Generates the gentle signal tone of "Blitzschnell" (issue #47) in Resources/Raw/games/sounds/reaction_go.ogg.

A short, soft two-partial bell tone on A5 with a quick attack and an exponential decay, quiet enough not to startle,
44.1 kHz mono, 0.35 s, encoded as Ogg Vorbis.
"""
import math
import struct
import subprocess
import tempfile
import wave
from pathlib import Path

RATE = 44100
DURATION = 0.35
FREQUENCY = 880.0
TARGET = Path(__file__).resolve().parent.parent / "Resources" / "Raw" / "games" / "sounds" / "reaction_go.ogg"


def sample(t: float) -> float:
    attack = min(1.0, t / 0.006)
    release = min(1.0, (DURATION - t) / 0.04)
    body = math.exp(-t * 9.0) * (math.sin(2 * math.pi * FREQUENCY * t) + 0.2 * math.sin(4 * math.pi * FREQUENCY * t))
    return attack * release * body


frames = b"".join(struct.pack("<h", int(max(-1.0, min(1.0, 0.5 * sample(i / RATE))) * 32767)) for i in range(int(RATE * DURATION)))
with tempfile.TemporaryDirectory() as tmp:
    wav = Path(tmp) / "reaction_go.wav"
    with wave.open(str(wav), "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(frames)
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", str(wav), "-c:a", "libvorbis", "-q:a", "5", str(TARGET)], check=True)
