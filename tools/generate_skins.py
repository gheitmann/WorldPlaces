#!/usr/bin/env python3
"""Generate per-skin WorldPlaces.xml, WorldPlacesOverlay.xml layouts for all selectable 1.39 skins."""
import json
import pathlib
import re

ROOT = pathlib.Path(__file__).resolve().parent.parent
MATRIX = pathlib.Path(r"C:\\OpenCode\\mp-tools\\audit\\skin_plugin_matrix.json")
SKINS = ROOT / "Skins"
FILES = ['WorldPlaces.xml', 'WorldPlacesOverlay.xml']
X_TAGS = set(['posX', 'width', 'textureWidth', 'itemWidth', 'scrollbarWidth', 'textXOff', 'textXOff2', 'textXOff3', 'IconXOff', 'spinWidth', 'spinPosX', 'thumbWidth', 'thumbPosX', 'cardWidth', 'markWidth', 'markXOff', 'maxWidth', 'labelWidth', 'sideDepth', 'sideGap', 'sideShift', 'shadowDistance', 'zoomXPixels', 'IconXOff'])
Y_TAGS = set(['posY', 'height', 'textureHeight', 'itemHeight', 'scrollbarHeight', 'textYOff', 'textYOff2', 'textYOff3', 'IconYOff', 'spinHeight', 'spinPosY', 'thumbHeight', 'thumbPosY', 'cardHeight', 'markHeight', 'markYOff', 'maxHeight', 'offsetY', 'zoomYPixels'])
TAG_RE = re.compile(r"<([A-Za-z0-9_]+)>(\\d+)</\\1>")

def scale_xml(text, sx, sy):
    if sx == 1.0 and sy == 1.0:
        return text
    def repl(m):
        tag, value = m.group(1), int(m.group(2))
        if value == 0:
            return m.group(0)
        if tag in X_TAGS:
            factor = sx
        elif tag in Y_TAGS:
            factor = sy
        else:
            return m.group(0)
        return "<%s>%d</%s>" % (tag, max(1, int(round(value * factor))), tag)
    return TAG_RE.sub(repl, text)

def main():
    data = json.load(open(MATRIX, encoding="utf-8"))
    existing = {d.name for d in SKINS.iterdir() if d.is_dir() and d.name != "Generic"}
    made = 0
    for item in data["skins"]:
        skin = item["skin"]
        if skin in existing:
            continue
        w, h = [int(x) for x in item["resolution"].split("x")]
        sx, sy = w / 1920.0, h / 1080.0
        d = SKINS / skin
        (d / "Media").mkdir(parents=True, exist_ok=True)
        for name in FILES:
            text = (SKINS / "Generic" / name).read_text(encoding="utf-8-sig")
            out = scale_xml(text, sx, sy)
            if skin == "aMPed":
                out = out.replace("<controls>", "<controls>" + chr(10) + "    <import>aMPed.settings.xml</import>", 1)
            (d / name).write_text(out, encoding="utf-8")
        for src in (SKINS / "Generic" / "Media").iterdir():
            if src.is_file():
                (d / "Media" / src.name).write_bytes(src.read_bytes())
        made += 1
    print("total", made)

if __name__ == "__main__":
    main()
