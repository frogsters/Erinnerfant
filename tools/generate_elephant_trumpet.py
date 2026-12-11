#!/usr/bin/env python3
"""Synthesizes the Erinnerfant start tone, a short and friendly elephant trumpet (issue #33).

Designed for older ears with mild hearing loss: a strong, warm fundamental gliding from about 240 Hz up to
about 360 Hz, blended with clear harmonics emphasized around 1.0-2.4 kHz (the formant of the trumpet), a smooth
fade-in and fade-out and a peak of -4 dBFS, so it is unmistakable without being harsh or startling.

Usage: python3 tools/generate_elephant_trumpet.py Platforms/Android/Resources/raw/elephant_trumpet.wav
"""
import sys
import wave

import numpy as np

RATE = 44100
DURATION = 1.0
PEAK = 10 ** (-4 / 20)


def smoothstep(x):
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3 - 2 * x)


def main(path):
    t = np.arange(int(RATE * DURATION)) / RATE

    # Pitch: a quick rise into the call, a light vibrato and a gentle drop at the end.
    f0 = 240 + 120 * smoothstep(t / 0.35) - 25 * smoothstep((t - 0.7) / 0.3)
    f0 *= 1 + 0.012 * np.sin(2 * np.pi * 5.5 * t)
    phase = 2 * np.pi * np.cumsum(f0) / RATE

    signal = np.zeros_like(t)
    for k in range(1, 12):
        freq = k * f0
        warm = 1.0 / k ** 0.9
        formant = 0.85 * np.exp(-(((freq - 1700) / 650) ** 2))
        audible = np.where(freq < 5000, 1.0, 0.0)
        signal += (warm + formant) * audible * np.sin(k * phase)

    # A touch of brassy saturation, then the envelope.
    signal = np.tanh(1.4 * signal / np.max(np.abs(signal)))
    attack = smoothstep(t / 0.09)
    release = 1 - smoothstep((t - 0.68) / 0.32)
    swell = 0.85 + 0.15 * smoothstep(t / 0.3)
    signal *= attack * release * swell

    signal *= PEAK / np.max(np.abs(signal))
    pcm = (signal * 32767).astype("<i2")
    with wave.open(path, "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(pcm.tobytes())


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "elephant_trumpet.wav")
