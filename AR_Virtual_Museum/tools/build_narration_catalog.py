"""Seed the narration catalog from the existing Unity scene once.

After seeding, edit the catalog directly and regenerate clips with
build_narration_audio.ps1. The scene fields are retained as fallback metadata.
"""
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "unity_museum/Virtual_Museum/Assets"
SCENE = ASSETS / "Scenes/TutankhamunGallery.unity"
CATALOG = ASSETS / "Resources/Narration/catalog.json"


def scalar(lines, index):
    value = lines[index].split(": ", 1)[1].strip()
    parts = [value]
    for line in lines[index + 1:]:
        if line and not line.startswith("    "):
            break
        parts.append(line.strip())
    value = " ".join(parts).strip()
    if value.startswith("'") and value.endswith("'"):
        value = value[1:-1].replace("''", "'")
    value = re.sub(r"<[^>]*>", "", value)
    value = re.sub(r"\b(PERIOD|MATERIAL|OBJECT & BACKGROUND|SIGNIFICANCE|VERIFIED FACT)\b\s*", "", value)
    return " ".join(value.split())


def main():
    if CATALOG.exists():
        raise SystemExit("Catalog already exists; edit it directly to preserve authored narration.")
    entries = []
    for document in re.split(r"(?m)^--- !u!", SCENE.read_text(encoding="utf-8")):
        lines = document.splitlines()
        fields = {}
        for i, line in enumerate(lines):
            match = re.match(r"  (artifactName|historicalPeriod|description|significance): ", line)
            if match:
                fields[match.group(1)] = scalar(lines, i)
        if len(fields) != 4:
            continue
        name = fields["artifactName"]
        key = re.sub(r"[^a-zA-Z0-9]", "", name)
        entry = dict(id=key, name=name, period=fields["historicalPeriod"],
                     description=fields["description"], significance=fields["significance"])
        entries.append(entry)
    if not entries:
        raise SystemExit("No exhibits found.")
    CATALOG.parent.mkdir(parents=True, exist_ok=True)
    CATALOG.write_text(json.dumps({"entries": sorted(entries, key=lambda e: e["id"])},
                                 ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
