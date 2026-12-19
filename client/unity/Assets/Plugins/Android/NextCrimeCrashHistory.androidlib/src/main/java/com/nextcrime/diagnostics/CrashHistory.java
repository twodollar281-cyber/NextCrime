package com.nextcrime.diagnostics;

import android.app.Activity;
import android.app.ActivityManager;
import android.app.ApplicationExitInfo;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.os.Build;
import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.nio.charset.StandardCharsets;
import java.util.List;

/** Captures the previous process exit from Android before Unity's Activity starts. */
public final class CrashHistory {
    private static final String PREFS = "nextcrime_crash_history";
    private static final String LAST_REPORTED = "last_reported_exit_timestamp";
    private static final String PENDING_REPORT = "pending_crash_report";
    private static final String CHANNEL_ID = "nextcrime_crash_reports";
    private static final int NOTIFICATION_ID = 62019;
    private static final int MAX_TRACE_BYTES = 1024 * 1024;
    private CrashHistory() {}

    /** Called by the Android ContentProvider during process startup, before Unity. */
    public static void capturePreviousCrash(Context context) {
        if (context == null || Build.VERSION.SDK_INT < Build.VERSION_CODES.R) return;
        Context app = context.getApplicationContext();
        try {
            SharedPreferences prefs = app.getSharedPreferences(PREFS, Context.MODE_PRIVATE);
            if (!prefs.contains(LAST_REPORTED)) {
                prefs.edit().putLong(LAST_REPORTED, System.currentTimeMillis()).commit();
                return;
            }
            String pendingReport = prefs.getString(PENDING_REPORT, "");
            if (pendingReport != null && !pendingReport.isEmpty()) return;
            ActivityManager manager = (ActivityManager) app.getSystemService(Context.ACTIVITY_SERVICE);
            if (manager == null) return;
            long lastReported = prefs.getLong(LAST_REPORTED, 0L);
            List<ApplicationExitInfo> exits = manager.getHistoricalProcessExitReasons(app.getPackageName(), 0, 8);
            if (exits == null || exits.isEmpty()) return;
            for (ApplicationExitInfo info : exits) {
                if (info == null || info.getTimestamp() <= lastReported) continue;
                int reason = info.getReason();
                if (!isCrashReason(reason)) {
                    prefs.edit().putLong(LAST_REPORTED, info.getTimestamp()).commit();
                    continue;
                }
                String report = buildReport(info, reason);
                boolean saved = prefs.edit().putLong(LAST_REPORTED, info.getTimestamp())
                    .putString(PENDING_REPORT, report).commit();
                if (saved) showNotificationIfAllowed(app, info, reason);
                return;
            }
        } catch (Throwable ignored) {
            // Diagnostics must never prevent Android from starting the app.
        }
    }

    /** Unity consumes the persisted report only after its managed bootstrap runs. */
    public static String consumePreviousCrashReport(Activity activity) {
        if (activity == null) return "";
        try {
            SharedPreferences prefs = activity.getSharedPreferences(PREFS, Context.MODE_PRIVATE);
            String report = prefs.getString(PENDING_REPORT, "");
            if (report == null || report.isEmpty()) return "";
            prefs.edit().remove(PENDING_REPORT).commit();
            return report;
        } catch (Throwable error) {
            return "ANDROID_CRASH_HISTORY_READ_FAILED\n" + error;
        }
    }

    private static String buildReport(ApplicationExitInfo info, int reason) {
        StringBuilder report = new StringBuilder(2048);
        report.append("ANDROID PROCESS EXIT REPORT\n");
        report.append("Reason=").append(reasonName(reason)).append(" (").append(reason).append(")\n");
        report.append("TimestampMs=").append(info.getTimestamp()).append("\n");
        report.append("Process=").append(safe(info.getProcessName())).append(" PID=").append(info.getPid()).append("\n");
        report.append("Description=").append(safe(info.getDescription())).append("\n");
        report.append("Status=").append(info.getStatus());
        if (reason == ApplicationExitInfo.REASON_CRASH_NATIVE || reason == ApplicationExitInfo.REASON_SIGNALED)
            report.append(" (signal=").append(signalName(info.getStatus())).append(")");
        report.append("\nImportance=").append(info.getImportance()).append("\n");
        report.append("PssKb=").append(info.getPss()).append(" RssKb=").append(info.getRss()).append("\n");
        InputStream trace = null;
        try {
            trace = info.getTraceInputStream();
            if (trace != null) {
                report.append("\n--- ANDROID NATIVE/JAVA TRACE ---\n");
                byte[] bytes = readLimited(trace);
                if (reason == ApplicationExitInfo.REASON_CRASH_NATIVE && Build.VERSION.SDK_INT >= 31)
                    report.append(TombstoneProtoReader.summarize(bytes));
                else report.append(new String(bytes, StandardCharsets.UTF_8));
                report.append("\n--- END TRACE ---\n");
            } else report.append("\nOS did not provide a trace stream for this exit record.\n");
        } catch (Throwable error) {
            report.append("\nTraceReadError=").append(error).append("\n");
        } finally {
            if (trace != null) try { trace.close(); } catch (Exception ignored) {}
        }
        return report.toString();
    }

    private static void showNotificationIfAllowed(Context context, ApplicationExitInfo info, int reason) {
        try {
            if (Build.VERSION.SDK_INT >= 33 &&
                context.checkSelfPermission(android.Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED)
                return;
            NotificationManager manager = (NotificationManager) context.getSystemService(Context.NOTIFICATION_SERVICE);
            if (manager == null) return;
            if (Build.VERSION.SDK_INT >= 24 && !manager.areNotificationsEnabled()) return;
            if (Build.VERSION.SDK_INT >= 26) {
                NotificationChannel channel = new NotificationChannel(CHANNEL_ID,
                    "NextCrime crash reports", NotificationManager.IMPORTANCE_HIGH);
                channel.setDescription("Reports from the previous NextCrime session");
                manager.createNotificationChannel(channel);
            }
            Intent launch = context.getPackageManager().getLaunchIntentForPackage(context.getPackageName());
            PendingIntent pending = null;
            if (launch != null) {
                int flags = PendingIntent.FLAG_UPDATE_CURRENT;
                if (Build.VERSION.SDK_INT >= 23) flags |= PendingIntent.FLAG_IMMUTABLE;
                pending = PendingIntent.getActivity(context, NOTIFICATION_ID, launch, flags);
            }
            String title = "NextCrime əvvəlki sessiyada çökdü";
            String detail = reasonName(reason) + " · " + safe(info.getDescription());
            Notification.Builder builder = Build.VERSION.SDK_INT >= 26
                ? new Notification.Builder(context, CHANNEL_ID) : new Notification.Builder(context);
            builder.setSmallIcon(android.R.drawable.stat_notify_error).setContentTitle(title)
                .setContentText(detail).setAutoCancel(true);
            if (Build.VERSION.SDK_INT >= 16)
                builder.setStyle(new Notification.BigTextStyle().bigText(
                    detail + "\nHesabat saxlanılıb; tətbiqi açanda diaqnostika panelində görünəcək."));
            if (pending != null) builder.setContentIntent(pending);
            manager.notify(NOTIFICATION_ID, builder.build());
        } catch (Throwable ignored) {
            // Notification is optional; the report remains persisted.
        }
    }

    private static boolean isCrashReason(int reason) {
        return reason == ApplicationExitInfo.REASON_UNKNOWN || reason == ApplicationExitInfo.REASON_SIGNALED
            || reason == ApplicationExitInfo.REASON_LOW_MEMORY || reason == ApplicationExitInfo.REASON_CRASH
            || reason == ApplicationExitInfo.REASON_CRASH_NATIVE || reason == ApplicationExitInfo.REASON_ANR
            || reason == ApplicationExitInfo.REASON_INITIALIZATION_FAILURE || reason == ApplicationExitInfo.REASON_PERMISSION_CHANGE
            || reason == ApplicationExitInfo.REASON_EXCESSIVE_RESOURCE_USAGE || reason == ApplicationExitInfo.REASON_DEPENDENCY_DIED
            || reason == ApplicationExitInfo.REASON_OTHER || reason == ApplicationExitInfo.REASON_FREEZER
            || reason == ApplicationExitInfo.REASON_PACKAGE_STATE_CHANGE || reason == ApplicationExitInfo.REASON_PACKAGE_UPDATED;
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
    private static String safe(String value) { return value == null ? "(none)" : value; }
    private static byte[] readLimited(InputStream input) throws Exception {
        ByteArrayOutputStream output = new ByteArrayOutputStream();
        byte[] buffer = new byte[8192]; int total = 0, count;
        while ((count = input.read(buffer)) != -1 && total < MAX_TRACE_BYTES) {
            int allowed = Math.min(count, MAX_TRACE_BYTES - total);
            output.write(buffer, 0, allowed); total += allowed;
        }
        return output.toByteArray();
    }
    private static String signalName(int signal) {
        switch (signal) {
            case 4: return "SIGILL"; case 5: return "SIGTRAP"; case 6: return "SIGABRT";
            case 7: return "SIGBUS"; case 8: return "SIGFPE"; case 9: return "SIGKILL";
            case 11: return "SIGSEGV"; case 15: return "SIGTERM";
            default: return "signal " + signal;
        }
    }
}