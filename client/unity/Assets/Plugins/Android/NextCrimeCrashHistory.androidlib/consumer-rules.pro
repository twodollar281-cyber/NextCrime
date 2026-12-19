# Called by Unity C# through AndroidJavaClass; keep the reflection entry point.
-keep class com.nextcrime.diagnostics.CrashHistory {
    public static java.lang.String consumePreviousCrashReport(android.app.Activity);
}
