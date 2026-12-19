# Android-native early crash reporting

Previous-process crash history is captured by an Android ContentProvider. Android
initializes providers before the launcher Activity, so capture does not depend on
Unity reaching RuntimeInitializeOnLoadMethod or Awake.

## Flow

1. The first instrumented process start records a timestamp baseline.
2. On a later process start, the provider queries
   ActivityManager.getHistoricalProcessExitReasons().
3. An abnormal exit report and available native tombstone trace are saved in
   app-private SharedPreferences before Unity starts.
4. If notification permission is already granted and notifications are enabled,
   Android posts a native notification. Tapping it opens NextCrime.
5. If Unity reaches the diagnostics bootstrap, it consumes the saved report and
   shows the existing in-game full-report panel. The report is removed only after read.

## Platform limits

- Previous-process exit history requires Android 11 (API 30) or newer.
- Native tombstone protobuf decoding is available on Android 12 (API 31) and newer.
- Android 13+ requires POST_NOTIFICATIONS permission. The provider cannot request
  runtime permission; the notification is skipped when permission is absent. The
  report remains persisted and can be consumed if Unity starts successfully.
- Android may withhold the trace stream, so an exit reason may be available without
  a full native stack.
- This reports the previous process failure; it does not repair the Unity
  Loading.Preload crash or guarantee a symbolicated stack.

## Verification required

A Unity Android build and on-device test are still required. Launch once to establish
the baseline, reproduce a crash, then launch again. Confirm that the report is captured
before Unity startup and that a native notification appears when permission is granted.
