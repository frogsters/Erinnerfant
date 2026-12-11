#!/usr/bin/env bash
# Installs an APK on the connected device or emulator, cold-starts it and fails if the app
# crashes or is not running after the wait time. Usage: tools/android-smoke-test.sh <apk> [wait-seconds]
set -euo pipefail

apk="${1:?usage: $0 <apk> [wait-seconds]}"
wait_seconds="${2:-20}"
package="at.erinnerfant.app"

adb wait-for-device
adb install -r "$apk" > /dev/null
adb shell am force-stop "$package"
adb logcat -c
adb shell monkey -p "$package" -c android.intent.category.LAUNCHER 1 > /dev/null 2>&1
sleep "$wait_seconds"

crash="$(adb logcat -d -b crash | grep -A 12 "FATAL EXCEPTION" || true)"
if [[ -n "$crash" ]] || ! adb shell pidof "$package" > /dev/null; then
    echo "FAILED: $package crashed or is not running" >&2
    [[ -n "$crash" ]] && echo "$crash" >&2
    exit 1
fi

echo "OK: $package started and is still running after ${wait_seconds}s"
