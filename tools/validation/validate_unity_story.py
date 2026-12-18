#!/usr/bin/env python3
"""Fast source-level guardrails; this is not a substitute for Unity compilation."""
from pathlib import Path
import re
import sys
from tree_sitter_languages import get_parser

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "client/unity/Assets"
parser = get_parser("c_sharp")
files = sorted(ASSETS.rglob("*.cs"))
if not files:
    raise SystemExit("No Unity C# source files found.")

errors = []
for path in files:
    source = path.read_bytes()
    tree = parser.parse(source)
    stack = [tree.root_node]
    while stack:
        node = stack.pop()
        if node.type == "ERROR" or node.is_missing:
            row, col = node.start_point
            errors.append(f"{path.relative_to(ROOT)}:{row + 1}:{col + 1}: {node.type}")
            break
        stack.extend(node.children)

if errors:
    print("\n".join(errors))
    raise SystemExit(f"C# syntax validation failed in {len(errors)} file(s).")

catalog = (ASSETS / "Scripts/Story/StoryCampaignContent.cs").read_text()
def array_count(name):
    match = re.search(rf"{name}\s*=\s*\{{(.*?)\}};", catalog, re.S)
    if not match:
        raise SystemExit(f"Story catalog array missing: {name}")
    return len(re.findall(r'"[^"]+"', match.group(1)))

counts = {name: array_count(name) for name in ("Titles", "Briefings", "Objectives")}
if counts != {"Titles": 30, "Briefings": 30, "Objectives": 30}:
    raise SystemExit(f"Campaign content mismatch: {counts}")

required = {
    "StoryCampaignDirector.cs": ("RetryFromCheckpoint", "AddObjectiveProgress", "StoryModeSession.Started"),
    "StoryDialogueController.cs": ("choiceNextLineIndices", "voiceClip", "PlayOneShot"),
    "StoryProtagonistSwitcher.cs": ("RAFI", "KAMRAN", "SelectProtagonist"),
    "StorySideMissionSystem.cs": ("StartMission", "CompleteObjective", "PlayerPrefs"),
    "NextCrimeMainMenu.cs": ("STORY MODE", "MULTIPLAYER", "StartStory"),
}
for filename, tokens in required.items():
    matches = list(ASSETS.rglob(filename))
    if not matches:
        raise SystemExit(f"Required source file missing: {filename}")
    text = matches[0].read_text()
    absent = [token for token in tokens if token not in text]
    if absent:
        raise SystemExit(f"{filename} missing required integration markers: {absent}")

print(f"PASS: parsed {len(files)} Unity C# files with no syntax errors.")
print("PASS: story catalog has 30 titles, 30 briefings and 30 objectives.")
print("PASS: campaign, dialogue, protagonist, side-job and menu source markers are present.")
print("NOTE: Unity API compatibility, scene baking, Android build and device gameplay still require the Unity Editor and a licensed build runner.")
