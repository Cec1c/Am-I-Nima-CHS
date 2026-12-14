"""Validate the v2 dictionaries against Seeker's external game-text manifest.

python tools/validate_translations.py --manifest /path/to/missing_texts_manifest.json
No third-party packages or original game assets are required in the repository.
"""
import argparse
import hashlib
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BASE_DIALOGUE_SHA256 = "4b4dd718f0bea2b97dadd1f0fe7d7ae13d0d6a4bd2087ccb9e4f1640f9df0c9c"
TAGS = re.compile(r"</?[A-Za-z][^<>]*>|\{[^{}]+\}|\[pic=[^\]]+\]")
DELTA_FILES = {"07_Upstream_v11_Dynamic_and_Variants.txt", "08_V1019_Update_Delta.txt"}
# #854: explicit native unclosed sequences, indexed in the #850 authoritative manifest.
NATIVE_OPEN = {"ddb_missing": [58], "ink_missing": [0, 1, 2, 24, 25, 26, 27, 40], "ui_missing": [54, 79, 82, 83]}
NAME_BLOCKS = {"Florence Liew", "Forest Wilard", "Jasper Li", "Jeremy Ho", "Jo Haeseker", "Rasa", "Remy Siu", "Sayang"}


def decode(text):
    return text.replace("%3D", "=").replace(r"\r", "\r").replace(r"\n", "\n")


def unbalanced(text):
    stack = []
    for tag in TAGS.findall(text):
        if not tag.startswith("<"):
            continue
        match = re.match(r"<(/?)([A-Za-z]+)", tag)
        closing, name = match.groups()
        if name == "br" or tag.endswith("/>"):
            continue
        if closing:
            if not stack or stack.pop() != name:
                return True
        else:
            stack.append(name)
    return bool(stack)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", required=True, type=Path)
    parser.add_argument("--delta", type=Path, default=None)
    parser.add_argument("--richtext", type=Path, default=None)
    parser.add_argument("--v1019", type=Path, default=None)
    args = parser.parse_args()
    source = args.manifest.read_text(encoding="utf-8")
    manifest = json.loads(source)
    errors, exceptions = [], {}
    expected = {"ddb_missing": 73, "ink_missing": 66, "ui_missing": 174, "keywords_missing": 19}
    for category, count in expected.items():
        if len(manifest[category]) != count:
            errors.append(f"Unexpected manifest count: {category}")
    for category, indices in NATIVE_OPEN.items():
        for index in indices:
            item = manifest[category][index]
            en = item if isinstance(item, str) else item["en"]
            encoded = json.dumps(en, ensure_ascii=False)
            source_line = next(n for n, line in enumerate(source.splitlines(), 1) if encoded in line)
            origin = f"{args.manifest.name}:{source_line} ({category}[{index}])"
            if not unbalanced(en):
                errors.append(f"Obsolete native-tag exception: {origin}")
            exceptions[en] = origin
            if en.startswith("<br><br>"):
                exceptions[en[8:]] = origin + " / leading <br><br> removed"
    richtext, richtext_open = [], 0
    if args.richtext is not None:
        richtext_source = args.richtext.read_text(encoding="utf-8")
        richtext = json.loads(richtext_source)["richtext_dialogue"]
        if len(richtext) != 383:
            errors.append("Unexpected richtext count: richtext_dialogue")
        for index, item in enumerate(richtext):
            en = item["en"]
            if unbalanced(en):
                encoded = json.dumps(en, ensure_ascii=False)
                source_line = next(n for n, line in enumerate(richtext_source.splitlines(), 1) if encoded in line)
                exceptions[en] = f"{args.richtext.name}:{source_line} (richtext_dialogue[{index}])"
                richtext_open += 1
    entries, locations, open_rows = {}, {}, []
    total = 0
    for path in sorted((ROOT / "zh/Text").glob("*.txt")):
        raw = path.read_bytes()
        if raw.startswith(b"\xef\xbb\xbf"):
            errors.append(f"UTF-8 BOM: {path.name}")
        for number, line in enumerate(raw.decode("utf-8").splitlines(), 1):
            if not line.strip() or line.startswith(("#", ";")):
                continue
            where = f"{path.name}:{number}"
            if "//" in line:
                errors.append(f"Unescaped inline comment '//': {where}")
            if line.count("=") != 1:
                errors.append(f"Unescaped internal '=' or missing delimiter: {where}")
                continue
            en, zh = map(decode, line.split("=", 1))
            total += 1
            if not en.strip() or not zh.strip():
                errors.append(f"Empty key/value: {where}")
            if en in entries and zh != entries[en]:
                errors.append(f"Conflicting key: {where} and {locations[en]}: {en!r}")
            if en in entries and path.name in DELTA_FILES:
                errors.append(f"Duplicate upstream delta key: {where} and {locations[en]}: {en!r}")
            entries[en], locations[en] = zh, where
            if en.startswith(('r:"', 'sr:"')):
                re.compile(en.split('"', 1)[1][:-1])
                continue
            same_tags = TAGS.findall(en) == TAGS.findall(zh)
            if not same_tags:
                errors.append(f"Source/translation tag sequence differs: {where}")
            if unbalanced(en):
                # The upstream delta retains native effect sequences; 06 can use its external manifest.
                native_file = path.name in DELTA_FILES or (
                    args.richtext is None and path.name == "06_RichText_Dialogue.txt"
                )
                if native_file and same_tags and en not in exceptions:
                    exceptions[en] = f"{where} (matching native source tags)"
                    richtext_open += 1
                if en not in exceptions:
                    errors.append(f"Unlisted native open tags: {where}: {en!r}")
                else:
                    open_rows.append(f"{where} <- {exceptions[en]}: {en!r}")
            elif unbalanced(zh):
                errors.append(f"Unbalanced translation: {where}")
    if args.richtext is not None:
        wanted = [item["en"] for item in richtext]
        missing = [en for en in wanted if not entries.get(en, "").strip()]
        print(f"richtext_dialogue: {len(wanted) - len(missing)}/{len(wanted)}")
        errors.extend(f"Missing or empty richtext_dialogue: {en!r}" for en in missing)
    if args.delta is not None:
        delta = json.loads(args.delta.read_text(encoding="utf-8"))
        for category, count in {"elements_added": 3, "ink_updated": 32}.items():
            wanted = [item["en"] for item in delta[category]]
            if len(wanted) != count:
                errors.append(f"Unexpected delta count: {category}")
            missing = [en for en in wanted if not entries.get(en, "").strip()]
            print(f"{category}: {len(wanted) - len(missing)}/{len(wanted)}")
            errors.extend(f"Missing or empty {category}: {en!r}" for en in missing)
    if args.v1019 is not None:
        v1019 = json.loads(args.v1019.read_text(encoding="utf-8"))
        wanted = [decode(item["en"]) for item in v1019["entries"]]
        if v1019["count"] != 217 or len(wanted) != 217 or len(set(wanted)) != 217:
            errors.append("Unexpected V1.0.19 delta count or duplicate manifest keys")
        missing = [en for en in wanted if not entries.get(en, "").strip()]
        print(f"v1019_delta: {len(wanted) - len(missing)}/{len(wanted)}")
        errors.extend(f"Missing or empty v1019_delta: {en!r}" for en in missing)
    for category in expected:
        wanted = []
        excluded = []
        for item in manifest[category]:
            en = item if isinstance(item, str) else item["en"]
            if category == "ui_missing" and en.splitlines()[0] in NAME_BLOCKS:
                excluded.append(en)
            else:
                wanted.append(en)
        missing = [en for en in wanted if en not in entries]
        print(f"{category}: {len(wanted) - len(missing)}/{len(wanted)}; excluded real-name blocks: {len(excluded)}")
        errors.extend(f"Missing {category}: {en!r}" for en in missing)
        if category == "ui_missing" and len(excluded) != 8:
            errors.append("UI name-block exclusion count changed")
    for en in manifest["ink_missing"]:
        if en.startswith("<br><br>") and en[8:] not in entries:
            errors.append(f"Missing normalized Ink key: {en[8:]!r}")
    normalized_ui = 0
    for item in manifest["ui_missing"]:
        en = item["en"]
        if "\r\n" not in en:
            continue
        normalized = en.replace("\r\n", "\n")
        if normalized not in entries or entries[normalized] != entries.get(en, "").replace("\r\n", "\n"):
            errors.append(f"Missing or inconsistent LF-only tutorial: {normalized!r}")
        else:
            normalized_ui += 1
    print(f"LF-only tutorial compatibility: {normalized_ui}/3")
    for en in ["A lava lamp.", "Anti Depressants", "Self Loathe", "Self Destruction", "Marine Biology", "You", "RESUME", "MAIN MENU", "GAMEPLAY", "AUDIO", "DISPLAY", "VISUALS", "TUTORIALS", "DEVELOPER", "BACK TO MAIN MENU", "QUIT GAME", "SKIP"]:
        if en not in entries:
            errors.append(f"Missing compatibility key: {en}")
    for en, clue in [('“James Pond”', 'James Pond'), ('"DUM BASS"', 'DUM BASS')]:
        if clue not in entries.get(en, ""):
            errors.append(f"English puzzle clue lost: {en}")
    original = ROOT / "zh/Text/04_Dialogue_and_Choices.txt"
    if hashlib.sha256(original.read_bytes()).hexdigest() != BASE_DIALOGUE_SHA256:
        errors.append("04_Dialogue_and_Choices.txt differs from v1 baseline bytes")
    print(f"Native open-tag exceptions ({len(open_rows)} translated rows, {sum(map(len, NATIVE_OPEN.values())) + richtext_open} source entries):")
    print("\n".join(open_rows))
    if errors:
        raise SystemExit("FAIL:\n" + "\n".join(errors))
    print(f"PASS: {total} entries; tag sequence differences 0; empty values 0; unescaped '=' 0; unescaped '//' 0; conflicting keys 0; 04 SHA256 unchanged.")


if __name__ == "__main__":
    main()
