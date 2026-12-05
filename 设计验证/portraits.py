"""Check each illustrated card against the native binding, Godot export and source PNG."""
import json
import re
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / "Gawr_Gura_v4.4_Beta_完整数据表.json"


def check(condition, message):
    if not condition:
        raise ValueError(message)


def main():
    cards = json.loads(DATA.read_text(encoding="utf-8"))["cards"]
    illustrated = [card for card in cards if "portrait_path" in card]
    check(len(illustrated) == len(cards), "A design card has no portrait_path")
    paths = {card["id"]: card["portrait_path"] for card in illustrated}
    check(len(paths) == len(illustrated), "Illustrated cards have duplicate IDs")
    check(len(set(paths.values())) == len(paths), "Illustrated cards share a path")

    source = (ROOT / "Scripts/BetaCard.cs").read_text(encoding="utf-8")
    switch = source.split("IllustrationPath => Code switch", 1)[1].split("};", 1)[0]
    bindings = re.findall(r'"([A-Z]\d+)"\s*=>\s*"([^"]+)"', switch)
    check(bindings and len(bindings) == len(dict(bindings)), "Missing or duplicate native bindings")
    check(paths == dict(bindings), "JSON and native portrait mappings differ")

    preset = (ROOT / "export_presets.cfg").read_text(encoding="utf-8")
    exports = re.search(r"^export_files=PackedStringArray\((.*)\)$", preset, re.MULTILINE)
    check(exports, "Cannot find Godot resource export list")
    exported = re.findall(r'"([^"]+)"', exports.group(1))
    # Enumerating preserves case even on Windows.
    actual = {f"res://{p.relative_to(ROOT).as_posix()}": p for p in (ROOT / "Gura/cards").iterdir()}
    for code, uri in paths.items():
        check(uri in actual and exported.count(uri) == 1, f"{code}: missing file or export: {uri}")
        check(re.fullmatch(r"res://Gura/cards/[A-Z][a-zA-Z0-9]*\.png", uri), f"{code}: invalid name")
        with Image.open(actual[uri]) as image:
            image.load()
            check((image.format, image.mode, image.size) == ("PNG", "RGB", (660, 480)), f"{code}: {uri}")
        remap = actual[uri].with_suffix(".png.import").read_text(encoding="utf-8")
        check(f'source_file="{uri}"' in remap and 'type="CompressedTexture2D"' in remap, f"{code}: import mismatch")
    print(f"Validated {len(paths)} illustrated cards across JSON, native code, exports, imports and RGB PNGs.")


if __name__ == "__main__":
    main()
