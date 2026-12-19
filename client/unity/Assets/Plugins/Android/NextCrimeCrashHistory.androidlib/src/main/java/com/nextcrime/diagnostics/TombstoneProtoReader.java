package com.nextcrime.diagnostics;

import android.util.Base64;

import java.io.ByteArrayOutputStream;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.List;

/**
 * Small dependency-free reader for the Android debuggerd tombstone protobuf.
 * It extracts signal/abort/cause/thread/backtrace/mapping/log fields and keeps
 * the original protobuf as Base64 so no binary evidence is discarded.
 */
final class TombstoneProtoReader {
    private static final int MAX_FIELDS = 200000;

    private static final class Field {
        int number;
        int wire;
        long value;
        byte[] bytes;
    }

    private TombstoneProtoReader() {}

    static String summarize(byte[] data) {
        StringBuilder out = new StringBuilder(8192);
        List<Field> top = fields(data);
        out.append("ANDROID_NATIVE_TOMBSTONE (protobuf)\n");
        out.append("Architecture=").append(architecture(varint(top, 1))).append("\n");
        out.append("BuildFingerprint=").append(string(top, 2)).append("\n");
        out.append("Revision=").append(string(top, 3)).append("\n");
        out.append("CrashTimestamp=").append(string(top, 4)).append("\n");
        out.append("PID=").append(varint(top, 5)).append(" TID=").append(varint(top, 6))
            .append(" UID=").append(varint(top, 7)).append("\n");
        out.append("SELinux=").append(string(top, 8)).append("\n");
        out.append("CommandLine=").append(joinStrings(top, 9)).append("\n");
        out.append("ProcessUptimeSeconds=").append(varint(top, 20)).append("\n");

        Field signal = first(top, 10);
        if (signal != null && signal.bytes != null) {
            List<Field> s = fields(signal.bytes);
            out.append("SIGNAL: ").append(string(s, 2)).append(" (number=")
                .append(varint(s, 1)).append(") code=").append(string(s, 4))
                .append(" codeNumber=").append(varint(s, 3));
            Field fault = first(s, 9);
            if (fault != null) out.append(" faultAddress=0x").append(Long.toHexString(fault.value));
            out.append("\n");
        }

        String abort = string(top, 14);
        if (!abort.isEmpty()) out.append("ABORT_MESSAGE: ").append(abort).append("\n");

        for (Field f : all(top, 15)) {
            if (f.bytes == null) continue;
            String cause = string(fields(f.bytes), 1);
            if (!cause.isEmpty()) out.append("CAUSE: ").append(cause).append("\n");
        }

        appendThreads(out, top, 16, "THREAD");
        appendThreads(out, top, 25, "GUEST_THREAD");
        appendMappings(out, top);
        appendLogs(out, top);
        appendCrashDetails(out, top);
        appendOpenFiles(out, top);

        Field page = first(top, 22);
        out.append("PageSize=").append(page == null ? 0 : page.value)
            .append(" Has16KbMode=").append(varint(top, 23) != 0).append("\n");

        out.append("\nRAW_TOMBSTONE_PROTOBUF_BASE64_BEGIN\n")
            .append(Base64.encodeToString(data, Base64.NO_WRAP))
            .append("\nRAW_TOMBSTONE_PROTOBUF_BASE64_END\n");
        return out.toString();
    }

    private static void appendThreads(StringBuilder out, List<Field> top, int fieldNumber, String label) {
        for (Field entry : all(top, fieldNumber)) {
            if (entry.bytes == null) continue;
            List<Field> map = fields(entry.bytes);
            int mapId = (int) varint(map, 1);
            Field value = first(map, 2);
            if (value == null || value.bytes == null) continue;
            List<Field> thread = fields(value.bytes);
            out.append(label).append(" id=").append(mapId)
                .append(" tid=").append(varint(thread, 1))
                .append(" name=").append(string(thread, 2)).append("\n");
            for (Field note : all(thread, 7))
                if (note.bytes != null) out.append("  BacktraceNote=").append(utf8(note.bytes)).append("\n");
            for (Field unreadable : all(thread, 9))
                if (unreadable.bytes != null) out.append("  UnreadableElf=").append(utf8(unreadable.bytes)).append("\n");
            for (Field frame : all(thread, 4)) {
                if (frame.bytes == null) continue;
                List<Field> fr = fields(frame.bytes);
                out.append("  FRAME pc=0x").append(Long.toHexString(varint(fr, 2)))
                    .append(" rel_pc=0x").append(Long.toHexString(varint(fr, 1)))
                    .append(" function=").append(string(fr, 4))
                    .append("+0x").append(Long.toHexString(varint(fr, 5)))
                    .append(" file=").append(string(fr, 6))
                    .append(" build_id=").append(string(fr, 8)).append("\n");
            }
        }
    }

    private static void appendMappings(StringBuilder out, List<Field> top) {
        for (Field f : all(top, 17)) {
            if (f.bytes == null) continue;
            List<Field> m = fields(f.bytes);
            out.append("MAPPING 0x").append(Long.toHexString(varint(m, 1)))
                .append("-0x").append(Long.toHexString(varint(m, 2)))
                .append(" name=").append(string(m, 7))
                .append(" build_id=").append(string(m, 8))
                .append(" load_bias=0x").append(Long.toHexString(varint(m, 9))).append("\n");
        }
    }

    private static void appendLogs(StringBuilder out, List<Field> top) {
        int count = 0;
        for (Field f : all(top, 18)) {
            if (f.bytes == null) continue;
            List<Field> buffer = fields(f.bytes);
            out.append("LOG_BUFFER ").append(string(buffer, 1)).append("\n");
            for (Field log : all(buffer, 2)) {
                if (count++ >= 300) { out.append("LOGS_TRUNCATED\n"); return; }
                if (log.bytes == null) continue;
                List<Field> item = fields(log.bytes);
                out.append("  ").append(string(item, 1))
                    .append(" pid=").append(varint(item, 2))
                    .append(" tid=").append(varint(item, 3))
                    .append(" priority=").append(varint(item, 4))
                    .append(" tag=").append(string(item, 5))
                    .append(" message=").append(string(item, 6)).append("\n");
            }
        }
    }

    private static void appendCrashDetails(StringBuilder out, List<Field> top) {
        for (Field f : all(top, 21)) {
            if (f.bytes == null) continue;
            List<Field> detail = fields(f.bytes);
            out.append("CRASH_DETAIL name=").append(string(detail, 1))
                .append(" data=").append(string(detail, 2)).append("\n");
        }
    }

    private static void appendOpenFiles(StringBuilder out, List<Field> top) {
        int count = 0;
        for (Field f : all(top, 19)) {
            if (count++ >= 200) { out.append("OPEN_FDS_TRUNCATED\n"); return; }
            if (f.bytes == null) continue;
            List<Field> fd = fields(f.bytes);
            out.append("FD ").append(varint(fd, 1))
                .append(" path=").append(string(fd, 2))
                .append(" owner=").append(string(fd, 3)).append("\n");
        }
    }

    private static String architecture(long value) {
        switch ((int) value) {
            case 0: return "ARM32";
            case 1: return "ARM64";
            case 2: return "X86";
            case 3: return "X86_64";
            case 4: return "RISCV64";
            case 5: return "NONE";
            default: return "UNKNOWN(" + value + ")";
        }
    }

    private static String joinStrings(List<Field> fields, int number) {
        StringBuilder out = new StringBuilder();
        for (Field f : all(fields, number)) {
            if (f.bytes == null) continue;
            if (out.length() > 0) out.append(' ');
            out.append(utf8(f.bytes));
        }
        return out.toString();
    }

    private static String string(List<Field> fields, int number) {
        Field f = first(fields, number);
        return f == null || f.bytes == null ? "" : utf8(f.bytes);
    }

    private static long varint(List<Field> fields, int number) {
        Field f = first(fields, number);
        return f == null ? 0L : f.value;
    }

    private static Field first(List<Field> fields, int number) {
        for (Field f : fields) if (f.number == number) return f;
        return null;
    }

    private static List<Field> all(List<Field> fields, int number) {
        List<Field> result = new ArrayList<>();
        for (Field f : fields) if (f.number == number) result.add(f);
        return result;
    }

    private static List<Field> fields(byte[] data) {
        List<Field> result = new ArrayList<>();
        int[] position = new int[] { 0 };
        while (position[0] < data.length && result.size() < MAX_FIELDS) {
            long key = readVarint(data, position);
            if (key == 0) break;
            Field f = new Field();
            f.number = (int) (key >>> 3);
            f.wire = (int) (key & 7);
            if (f.number <= 0) break;
            if (f.wire == 0) {
                f.value = readVarint(data, position);
            } else if (f.wire == 1) {
                if (position[0] + 8 > data.length) break;
                position[0] += 8;
            } else if (f.wire == 2) {
                long length = readVarint(data, position);
                if (length < 0 || length > data.length - position[0]) break;
                int n = (int) length;
                f.bytes = new byte[n];
                System.arraycopy(data, position[0], f.bytes, 0, n);
                position[0] += n;
            } else if (f.wire == 5) {
                if (position[0] + 4 > data.length) break;
                position[0] += 4;
            } else {
                break;
            }
            result.add(f);
        }
        return result;
    }

    private static long readVarint(byte[] data, int[] position) {
        long value = 0;
        int shift = 0;
        while (position[0] < data.length && shift < 64) {
            int b = data[position[0]++] & 0xff;
            value |= (long) (b & 0x7f) << shift;
            if ((b & 0x80) == 0) return value;
            shift += 7;
        }
        return value;
    }

    private static String utf8(byte[] bytes) {
        return new String(bytes, StandardCharsets.UTF_8);
    }
}
