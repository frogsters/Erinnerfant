#!/usr/bin/env python3
"""Synthesizes the sad elephant of the demo area (issue #73), a slow and soft descending trumpet.

Two calm notes, each gliding down (about 300 to 250 Hz, then 250 to 165 Hz), with the warm harmonics of the start
tone, a slow, slightly deeper vibrato and a peak of -6 dBFS, so it sounds sorrowful and gentle instead of alarming.

Usage: python3 tools/generate_elephant_sad.py Platforms/Android/Resources/raw/elephant_sad.wav
"""
import sys
import wave

import numpy as np

RATE = 44100
DURATION = 1.7
PEAK = 10 ** (-6 / 20)


def smoothstep(x):
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3 - 2 * x)


def note(t, start, length, high, low):
    local = t - start
    f0 = high - (high - low) * smoothstep(local / length)
    envelope = smoothstep(local / 0.08) * (1 - smoothstep((local - length * 0.6) / (length * 0.4)))
    envelope = np.where((local >= 0) & (local <= length), envelope, 0.0)
    return f0, envelope


def main(path):
    t = np.arange(int(RATE * DURATION)) / RATE
    first_f0, first_env = note(t, 0.0, 0.6, 300, 250)
    second_f0, second_env = note(t, 0.62, 1.05, 250, 165)
    f0 = np.where(t < 0.61, first_f0, second_f0)
    f0 *= 1 + 0.02 * np.sin(2 * np.pi * 4.0 * t)
    phase = 2 * np.pi * np.cumsum(f0) / RATE

    signal = np.zeros_like(t)
    for k in range(1, 10):
        freq = k * f0
        warm = 1.0 / k ** 1.1
        formant = 0.6 * np.exp(-(((freq - 1400) / 600) ** 2))
        audible = np.where(freq < 4500, 1.0, 0.0)
        signal += (warm + formant) * audible * np.sin(k * phase)

    signal = np.tanh(1.1 * signal / np.max(np.abs(signal)))
    signal *= np.maximum(first_env, second_env * 0.9)

    signal *= PEAK / np.max(np.abs(signal))
    pcm = (signal * 32767).astype("<i2")
    with wave.open(path, "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(pcm.tobytes())


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "elephant_sad.wav")
