# Android native crash report capture

## Why this is a next-launch report

A native Unity failure such as `SIGTRAP`, `SIGSEGV`, or `SIGABRT` can terminate
the process without running C# callbacks, `OnApplicationQuit`, or an in-game
overlay. No managed-only Unity script can truthfully display the exact cause at
the instant that process is killed.

This Android library queries `ActivityManager.getHistoricalProcessExitReasons`
on the next launch (Android 11 / API 30+). For native crashes, Android may
provide an OS-generated tombstone/trace through
`ApplicationExitInfo.getTraceInputStream()`. The result is shown only when a
new crash/ANR/initialization-failure record is found, and is saved by the Unity
diagnostics component to `nextcrime_diagnostics.log`.

## What the report can contain

- OS exit classification (native/Java crash, ANR, initialization failure, signal kill, low-memory kill, excessive resource use, freezer, package/permission changes, and other system terminations)
- Process name, timestamp, status, description, importance, PSS/RSS
- Android-provided trace/tombstone text, when the OS makes it available
- Unity's own managed exception messages and stack traces captured before exit

## Important limits

- Android may not provide a trace stream for every exit.
- A native trace may contain program counters and library offsets rather than
  function names. To symbolicate it, preserve matching unstripped IL2CPP,
  Unity, and native-plugin symbols from the exact build.
- The Android API does not expose arbitrary private system tombstones on every
  device. If no trace is supplied, collect `adb logcat -b crash -d` or the
  bug report from the device.
- Android versions below API 30 cannot use `ApplicationExitInfo`; the
  component silently skips OS exit-history reporting rather than showing a
  false crash alert. Android 12 / API 31+ is required for native tombstone protobufs.
- This is not a guarantee that every crash will be fully symbolicated. It is
  designed to preserve the strongest evidence the app is allowed to retrieve.

## Unity integration

The `.androidlib` project is imported by Unity's Android Gradle build. The C#
diagnostics bootstrap obtains Unity's current Activity and passes it to
`CrashHistory.consumePreviousCrashReport(Activity)` before the first scene.
The Java library therefore does not need a compile-time dependency on UnityPlayer.
The report is displayed only if a new qualifying exit record exists. No custom
Unity Activity or Application subclass is needed.
