# Android native crash report capture

## Why this is a next-launch report

A native Unity failure such as `SIGTRAP`, `SIGSEGV`, or `SIGABRT` can terminate
the process without running C# callbacks, `OnApplicationQuit`, or an in-game
overlay. No managed-only Unity script can truthfully display the exact cause at
the instant that process is killed.

This Android library queries `ActivityManager.getHistoricalProcessExitReasons`
on the next launch (Android 11 / API 30+). For native crashes, Android 12 / API
31+ may provide a tombstone protobuf through
`ApplicationExitInfo.getTraceInputStream()`. The included reader decodes the
signal, abort message, causes, threads, backtrace frames, mappings, and log
buffers. The raw protobuf is retained as Base64 in `nextcrime_diagnostics.log`.
The report is shown only when a new abnormal process-exit record is found. It also attaches up to the last 512 KiB of the most recent Unity session log (managed errors, stack traces, scene scans, and device/graphics context) from before the process died.

## What the report can contain

- OS exit classification (native/Java crash, ANR, initialization failure, signal kill, low-memory kill, excessive resource use, freezer, package/permission changes, and other system terminations)
- Process name, timestamp, status, description, importance, PSS/RSS
- Android-provided ANR trace or decoded native tombstone, when the OS makes it available
- Native signal name/number, fault address, abort message, thread names, PCs, symbol names, build IDs, memory mappings, and crash-time log buffers
- Unity's own managed exception messages and stack traces captured before exit

## Important limits

- Android may not provide a trace stream for every exit.
- If the tombstone has only program counters and library offsets, preserve
  matching unstripped IL2CPP, Unity, and native-plugin symbols from the exact build
  to resolve them into function names.
- The Android API does not expose arbitrary private system tombstones on every
  device. If no trace is supplied, collect `adb logcat -b crash -d` or the
  bug report from the device.
- Android versions below API 30 cannot use `ApplicationExitInfo`; the
  component silently skips OS exit-history reporting rather than showing a
  false crash alert. Android 12 / API 31+ is required for native tombstone protobufs. Normal exits
  and explicit user force-stops are intentionally not shown as crashes.
- This is not a guarantee that every crash will be fully symbolicated. It is
  designed to preserve the strongest evidence the app is allowed to retrieve.

## Unity integration

The `.androidlib` project is imported by Unity's Android Gradle build. The C#
diagnostics bootstrap obtains Unity's current Activity and passes it to
`CrashHistory.consumePreviousCrashReport(Activity)` before the first scene.
The Java library therefore does not need a compile-time dependency on UnityPlayer.
The report is displayed only if a new qualifying exit record exists. No custom
Unity Activity or Application subclass is needed.
