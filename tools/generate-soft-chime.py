"""Generates Platforms/Android/Resources/raw/soft_chime.wav, the soft chime of the gentle impulses (issue #37).

Two calm bell tones (E5, then B5 after 180 ms) with a short attack and a long exponential decay, 22.05 kHz 16-bit mono, 1.6 s.
"""
import math
import struct
import wave
from pathlib import Path

RATE = 22050
DURATION = 1.6
TONES = ((659.25, 0.0, 0.22), (987.77, 0.18, 0.16))
TARGET = Path(__file__).resolve().parent.parent / "Platforms" / "Android" / "Resources" / "raw" / "soft_chime.wav"


def sample(t: float) -> float:
    value = 0.0
    for frequency, start, amplitude in TONES:
        if t >= start:
            y = t - start
            envelope = min(1.0, y / 0.015) * math.exp(-y * 3.2)
            value += amplitude * envelope * (math.sin(2 * math.pi * frequency * y) + 0.25 * math.sin(4 * math.pi * frequency * y))
    return max(-1.0, min(1.0, value))


frames = b"".join(struct.pack("<h", int(sample(i / RATE) * 32767 * 0.6)) for i in range(int(RATE * DURATION)))
with wave.open(str(TARGET), "wb") as out:
    out.setnchannels(1)
    out.setsampwidth(2)
    out.setframerate(RATE)
    out.writeframes(frames)
