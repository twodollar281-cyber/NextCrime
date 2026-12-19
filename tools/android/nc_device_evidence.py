#!/usr/bin/env python3
"""Collect and compare Android evidence for NextCrime startup crashes.

Requires Android platform-tools (adb) for collect/verify. No third-party Python packages.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import re
import shutil
import subprocess
import sys
from datetime import datetime, timezone
from pathlib import Path

DEFAULT_PACKAGE = "com.twodollar281.nextcrime"


def run(command: list[str], *, check: bool = False) -> subprocess.CompletedProcess[str]:
    return subprocess.run(command, text=True, stdout=subprocess.PIPE,
                          stderr=subprocess.STDOUT, check=check)


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def require_adb() -> str:
    adb = shutil.which("adb")
    if not adb:
        raise SystemExit("adb was not found. Install Android platform-tools and enable USB debugging.")
    return adb


def collect(args: argparse.Namespace) -> int:
    adb = require_adb()
    output = Path(args.output).expanduser()
    output.mkdir(parents=True, exist_ok=True)
    commands = {
        "crash-logcat.txt": [adb, "logcat", "-b", "crash", "-d", "-v", "threadtime"],
        "native-crash-dropbox.txt": [adb, "shell", "dumpsys", "dropbox", "--print", "data_app_native_crash"],
        "exit-info.txt": [adb, "shell", "dumpsys", "activity", "exit-info", args.package],
        "device-build.txt": [adb, "shell", "getprop"],
    }
    report: dict[str, object] = {
        "package": args.package,
        "collected_at_utc": datetime.now(timezone.utc).isoformat(),
        "files": {},
    }
    for filename, command in commands.items():
        result = run(command)
        (output / filename).write_text(result.stdout, encoding="utf-8")
        report["files"][filename] = {"returncode": result.returncode, "bytes": len(result.stdout.encode())}
    (output / "collection.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(f"Evidence saved to: {output.resolve()}")
    return 0


def analyze(args: argparse.Namespace) -> int:
    path = Path(args.log).expanduser()
    if not path.is_file():
        raise SystemExit(f"Log file not found: {path}")
    text = path.read_text(encoding="utf-8", errors="replace")
    patterns = {
        "fatal_signals": r"Fatal signal[^\n]*",
        "signal_details": r"signal\s+\d+\s+\([^\n]*",
        "abort_messages": r"Abort message:[^\n]*",
        "unity_level0": r"[^\n]*level0[^\n]*(?:corrupt|error|fail)[^\n]*",
        "position_errors": r"[^\n]*Position out of bounds[^\n]*",
        "preload_lines": r"[^\n]*Loading\.Preload[^\n]*",
        "backtrace_lines": r"[^\n]*(?:backtrace|#\d+\s+pc\s+)[^\n]*",
    }
    found = False
    for label, pattern in patterns.items():
        matches = re.findall(pattern, text, flags=re.IGNORECASE)
        print(f"\n## {label} ({len(matches)})")
        for item in matches[-args.limit:]:
            print(item[:1000])
            found = True
    if not found:
        print("No matching crash markers found. Confirm the log was captured immediately after reproducing the crash.")
    return 0


def verify(args: argparse.Namespace) -> int:
    local = Path(args.apk).expanduser()
    if not local.is_file():
        raise SystemExit(f"APK not found: {local}")
    local_hash = sha256(local)
    print(f"LOCAL  {local_hash}  {local}")
    expected = None
    if args.sha256_file:
        sha_file = Path(args.sha256_file).expanduser()
        if not sha_file.is_file():
            raise SystemExit(f"SHA-256 file not found: {sha_file}")
        match = re.search(r"\b([0-9a-fA-F]{64})\b", sha_file.read_text(encoding="utf-8", errors="replace"))
        if not match:
            raise SystemExit("No 64-character SHA-256 value found in checksum file.")
        expected = match.group(1).lower()
        print(f"CI     {expected}  {'MATCH' if expected == local_hash else 'MISMATCH'}")
    device_hash = None
    if args.device:
        adb = require_adb()
        result = run([adb, "shell", "pm", "path", args.package])
        match = re.search(r"package:(\S+)", result.stdout)
        if not match:
            raise SystemExit(f"Package {args.package} is not installed or adb cannot access it. Output: {result.stdout.strip()}")
        device_apk = Path(args.device_apk).expanduser()
        device_apk.parent.mkdir(parents=True, exist_ok=True)
        pulled = run([adb, "pull", match.group(1), str(device_apk)])
        if pulled.returncode != 0 or not device_apk.is_file():
            raise SystemExit("Could not pull installed base.apk: " + pulled.stdout)
        device_hash = sha256(device_apk)
        print(f"DEVICE {device_hash}  {device_apk}")
        print(f"LOCAL vs DEVICE: {'MATCH' if local_hash == device_hash else 'MISMATCH'}")
    ok = (expected is None or expected == local_hash) and (device_hash is None or device_hash == local_hash)
    print("\nRESULT: " + ("ALL AVAILABLE HASHES MATCH" if ok else "HASH MISMATCH — do not interpret this as the tested APK"))
    return 0 if ok else 2


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)
    p_collect = sub.add_parser("collect", help="Collect crash buffers and Android exit information")
    p_collect.add_argument("--package", default=DEFAULT_PACKAGE)
    p_collect.add_argument("--output", default="nextcrime-device-evidence")
    p_collect.set_defaults(func=collect)
    p_analyze = sub.add_parser("analyze", help="Summarize crash markers from a log file")
    p_analyze.add_argument("log")
    p_analyze.add_argument("--limit", type=int, default=30)
    p_analyze.set_defaults(func=analyze)
    p_verify = sub.add_parser("verify", help="Compare CI, local, and optionally installed APK hashes")
    p_verify.add_argument("--apk", required=True)
    p_verify.add_argument("--sha256-file")
    p_verify.add_argument("--device", action="store_true")
    p_verify.add_argument("--package", default=DEFAULT_PACKAGE)
    p_verify.add_argument("--device-apk", default="nextcrime-installed-base.apk")
    p_verify.set_defaults(func=verify)
    args = parser.parse_args()
    return args.func(args)


if __name__ == "__main__":
    sys.exit(main())
