#!/usr/bin/env python3
"""Generates the deep alert tone of the proactive cards (issue #24).

Hearing loss usually affects high frequencies first, so the tone is low (D4, 294 Hz) with two softer overtones that
keep it audible on small phone speakers. Two pulses, near full scale, short fades against clicks.

Usage: python3 tools/generate-card-alert-tone.py  (writes Platforms/Android/Resources/raw/card_alert.wav)
"""
import math
import os
import struct
import wave

SAMPLE_RATE = 22050
FUNDAMENTAL_HZ = 294.0
OVERTONES = ((1, 1.0), (2, 0.5), (3, 0.25))
PULSE_SECONDS = 0.45
GAP_SECONDS = 0.15
PULSES = 2
FADE_SECONDS = 0.02
PEAK = 0.9


def pulse():
    count = int(PULSE_SECONDS * SAMPLE_RATE)
    fade = int(FADE_SECONDS * SAMPLE_RATE)
    norm = sum(weight for _, weight in OVERTONES)
    for i in range(count):
        t = i / SAMPLE_RATE
        value = sum(weight * math.sin(2 * math.pi * FUNDAMENTAL_HZ * n * t) for n, weight in OVERTONES) / norm
        envelope = min(1.0, i / fade, (count - 1 - i) / fade)
        yield value * envelope * PEAK


def samples():
    for index in range(PULSES):
        yield from pulse()
        if index < PULSES - 1:
            yield from (0.0 for _ in range(int(GAP_SECONDS * SAMPLE_RATE)))


def main():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    path = os.path.join(root, "Platforms", "Android", "Resources", "raw", "card_alert.wav")
    frames = b"".join(struct.pack("<h", int(round(s * 32767))) for s in samples())
    with wave.open(path, "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(SAMPLE_RATE)
        out.writeframes(frames)
    print(f"Wrote {path} ({len(frames)} bytes of audio)")


if __name__ == "__main__":
    main()
