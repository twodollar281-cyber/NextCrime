package com.nextcrime.diagnostics;

import android.app.Activity;
import android.app.ActivityManager;
import android.app.ApplicationExitInfo;
import android.content.Context;
import android.os.Build;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.nio.charset.StandardCharsets;
import java.util.List;

/**
 * Reads Android's OS-owned exit record for the previous app process.
 * This is deliberately queried on the next launch: a native SIGTRAP/SIGSEGV
 * can terminate Unity before managed code or an in-game overlay can run.
 */
public final class CrashHistory {
    private static final String PREFS = "nextcrime_crash_history";
    private static final String LAST_REPORTED = "last_reported_exit_timestamp";
    private static final int MAX_TRACE_BYTES = 1024 * 1024;

    private CrashHistory() {}

    public static String consumePreviousCrashReport(Activity activity) {
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.R) {
            // No OS crash-history API: do not show a false crash panel on normal launch.
            return "";
        }

        if (activity == null) return "";

        try {
            ActivityManager manager =
                (ActivityManager) activity.getSystemService(Context.ACTIVITY_SERVICE);
            if (manager == null) return "";

            android.content.SharedPreferences preferences =
                activity.getSharedPreferences(PREFS, Context.MODE_PRIVATE);
            if (!preferences.contains(LAST_REPORTED)) {
                // Establish the baseline on the first instrumented launch even
                // when Android has no historical exit records yet. Otherwise,
                // the first crash would be discarded as the baseline on the
                // second launch because the preference would still be absent.
                preferences.edit().putLong(LAST_REPORTED, System.currentTimeMillis()).apply();
                return "";
            }
            long lastReported = preferences.getLong(LAST_REPORTED, 0L);

            List<ApplicationExitInfo> exits =
                manager.getHistoricalProcessExitReasons(activity.getPackageName(), 0, 8);
            if (exits == null || exits.isEmpty()) return "";

            for (ApplicationExitInfo info : exits) {
                if (info == null || info.getTimestamp() <= lastReported) continue;

                int reason = info.getReason();
                if (!isCrashReason(reason)) continue;

                StringBuilder report = new StringBuilder(2048);
                report.append("ANDROID PROCESS EXIT REPORT\n");
                report.append("Reason=").append(reasonName(reason)).append(" (").append(reason).append(")\n");
                report.append("TimestampMs=").append(info.getTimestamp()).append("\n");
                report.append("Process=").append(info.getProcessName()).append(" PID=").append(info.getPid()).append("\n");
                report.append("Description=").append(safe(info.getDescription())).append("\n");
                report.append("Status=").append(info.getStatus());
                if (reason == ApplicationExitInfo.REASON_CRASH_NATIVE || reason == ApplicationExitInfo.REASON_SIGNALED) {
                    report.append(" (signal=").append(signalName(info.getStatus())).append(")");
                }
                report.append("\n");
                report.append("Importance=").append(info.getImportance()).append("\n");
                report.append("PssKb=").append(info.getPss()).append(" RssKb=").append(info.getRss()).append("\n");

                InputStream trace = null;
                try {
                    trace = info.getTraceInputStream();
                    if (trace != null) {
                        report.append("\n--- ANDROID NATIVE/JAVA TRACE ---\n");
                        byte[] traceBytes = readLimited(trace);
                        if (reason == ApplicationExitInfo.REASON_CRASH_NATIVE && Build.VERSION.SDK_INT >= 31) {
                            report.append(TombstoneProtoReader.summarize(traceBytes));
                        } else {
                            report.append(new String(traceBytes, StandardCharsets.UTF_8));
                        }
                        report.append("\n--- END TRACE ---\n");
                    } else {
                        report.append("\nOS did not provide a trace stream for this exit record.\n");
                    }
                } catch (Throwable traceError) {
                    report.append("\nTraceReadError=").append(traceError.toString()).append("\n");
                } finally {
                    if (trace != null) try { trace.close(); } catch (Exception ignored) {}
                }

                preferences.edit().putLong(LAST_REPORTED, info.getTimestamp()).apply();
                return report.toString();
            }
        } catch (Throwable error) {
            return "ANDROID_CRASH_HISTORY_READ_FAILED\n" + error;
        }
        return "";
    }

    private static boolean isCrashReason(int reason) {
        // Include crashes and unexpected/system-initiated terminations, but not
        // normal exits or an explicit user force-stop.
        return reason == ApplicationExitInfo.REASON_UNKNOWN
            || reason == ApplicationExitInfo.REASON_SIGNALED
            || reason == ApplicationExitInfo.REASON_LOW_MEMORY
            || reason == ApplicationExitInfo.REASON_CRASH
            || reason == ApplicationExitInfo.REASON_CRASH_NATIVE
            || reason == ApplicationExitInfo.REASON_ANR
            || reason == ApplicationExitInfo.REASON_INITIALIZATION_FAILURE
            || reason == ApplicationExitInfo.REASON_PERMISSION_CHANGE
            || reason == ApplicationExitInfo.REASON_EXCESSIVE_RESOURCE_USAGE
            || reason == ApplicationExitInfo.REASON_DEPENDENCY_DIED
            || reason == ApplicationExitInfo.REASON_OTHER
            || reason == ApplicationExitInfo.REASON_FREEZER
            || reason == ApplicationExitInfo.REASON_PACKAGE_STATE_CHANGE
            || reason == ApplicationExitInfo.REASON_PACKAGE_UPDATED;
    }

    private static String reasonName(int reason) {
        switch (reason) {
            case ApplicationExitInfo.REASON_UNKNOWN: return "UNKNOWN";
            case ApplicationExitInfo.REASON_SIGNALED: return "OS_SIGNAL";
            case ApplicationExitInfo.REASON_LOW_MEMORY: return "LOW_MEMORY_KILL";
            case ApplicationExitInfo.REASON_CRASH: return "JAVA_CRASH";
            case ApplicationExitInfo.REASON_CRASH_NATIVE: return "NATIVE_CRASH";
            case ApplicationExitInfo.REASON_ANR: return "ANR";
            case ApplicationExitInfo.REASON_INITIALIZATION_FAILURE: return "INITIALIZATION_FAILURE";
            case ApplicationExitInfo.REASON_PERMISSION_CHANGE: return "PERMISSION_CHANGE";
            case ApplicationExitInfo.REASON_EXCESSIVE_RESOURCE_USAGE: return "EXCESSIVE_RESOURCE_USAGE";
            case ApplicationExitInfo.REASON_DEPENDENCY_DIED: return "DEPENDENCY_DIED";
            case ApplicationExitInfo.REASON_OTHER: return "SYSTEM_OTHER";
            case ApplicationExitInfo.REASON_FREEZER: return "APP_FREEZER";
            case ApplicationExitInfo.REASON_PACKAGE_STATE_CHANGE: return "PACKAGE_STATE_CHANGE";
            case ApplicationExitInfo.REASON_PACKAGE_UPDATED: return "PACKAGE_UPDATED";
            default: return "UNKNOWN(" + reason + ")";
        }
    }

    private static String safe(String value) {
        return value == null ? "(none)" : value;
    }

    private static byte[] readLimited(InputStream input) throws Exception {
        ByteArrayOutputStream output = new ByteArrayOutputStream();
        byte[] buffer = new byte[8192];
        int total = 0;
        int count;
        while ((count = input.read(buffer)) != -1 && total < MAX_TRACE_BYTES) {
            int allowed = Math.min(count, MAX_TRACE_BYTES - total);
            output.write(buffer, 0, allowed);
            total += allowed;
        }
        return output.toByteArray();
    }

    private static String signalName(int signal) {
        switch (signal) {
            case 4: return "SIGILL";
            case 5: return "SIGTRAP";
            case 6: return "SIGABRT";
            case 7: return "SIGBUS";
            case 8: return "SIGFPE";
            case 9: return "SIGKILL";
            case 11: return "SIGSEGV";
            case 15: return "SIGTERM";
            default: return "signal " + signal;
        }
    }
}
