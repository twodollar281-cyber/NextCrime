# Android startup crash evidence

This procedure is designed for the NextCrime Android package
`com.twodollar281.nextcrime`. It does not require a PC; Termux with Python and
Android platform-tools can run the collection and analysis commands.

## 1. Capture crash evidence immediately after reproducing the crash

Connect the phone to Termux with ADB (or run the command from an ADB-enabled
computer), reproduce the crash once, then run:

```sh
python tools/android/nc_device_evidence.py collect --output ~/nextcrime-evidence
```

The tool saves:
- `crash-logcat.txt`: Android crash buffer
- `native-crash-dropbox.txt`: native crash DropBox entries
- `exit-info.txt`: Android ApplicationExitInfo for the package
- `device-build.txt`: device properties
- `collection.json`: collection metadata and command return codes

Do not clear logcat before collecting. If ADB is unavailable, capture the
following separately and preserve the complete output:

```sh
adb logcat -b crash -d -v threadtime
adb shell dumpsys dropbox --print data_app_native_crash
adb shell dumpsys activity exit-info com.twodollar281.nextcrime
```

## 2. Summarize a captured crash log

```sh
python tools/android/nc_device_evidence.py analyze ~/nextcrime-evidence/crash-logcat.txt
```

This is a filter, not a symbolicator. A native backtrace containing only
addresses still requires matching Unity symbols to identify exact functions.

## 3. Verify the APK that was installed

Download the APK artifact and its accompanying `.sha256` file from the same
build. Then run:

```sh
python tools/android/nc_device_evidence.py verify --apk ./NextCrime.apk --sha256-file ./NextCrime.apk.sha256
```

To additionally pull the installed base APK from the connected phone and compare
it with the downloaded artifact:

```sh
python tools/android/nc_device_evidence.py verify --apk ./NextCrime.apk --sha256-file ./NextCrime.apk.sha256 --device
```

A mismatch means the installed APK is not byte-identical to the downloaded
artifact (or the artifact/checksum pair is wrong). Android split APK installs
may require separate handling; this command compares the installed base APK.

## Interpretation and limitations

- Capture logs immediately after one reproducible crash.
- Record which Unity Cloud Build target and build number produced the APK.
- Do not infer a root cause from a single error string.
- Hash equality proves artifact identity, not that the APK is valid or that
  Unity startup succeeds.
- This utility does not build or launch the game and cannot replace a Unity
  Editor scan or on-device runtime test.
