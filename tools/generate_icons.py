"""Convert the vendored Lucide subset into Avalonia geometries; no runtime SVG dependency."""
from pathlib import Path
import argparse
import xml.etree.ElementTree as ET
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[1] / "src/AvSandbox"

def geometry(element):
    tag = element.tag.rsplit("}", 1)[-1]
    attrs = element.attrib
    def number(key): return float(attrs.get(key, 0))
    if tag == "path":
        data = attrs["d"]
        # Separate SVG paths each start at (0,0). Preserve implicit relative line commands.
        return ("M0 0 " if data.startswith("m") else "") + data
    if tag == "line":
        return f"M{number('x1')},{number('y1')} L{number('x2')},{number('y2')}"
    if tag == "rect":
        x,y,w,h,r = [number(key) for key in ("x","y","width","height","rx")]
        if not r: return f"M{x},{y} h{w} v{h} h{-w} Z"
        return f"M{x+r},{y} H{x+w-r} A{r},{r} 0 0 1 {x+w},{y+r} V{y+h-r} A{r},{r} 0 0 1 {x+w-r},{y+h} H{x+r} A{r},{r} 0 0 1 {x},{y+h-r} V{y+r} A{r},{r} 0 0 1 {x+r},{y} Z"
    if tag == "circle":
        x,y,r = [number(key) for key in ("cx","cy","r")]
        return f"M{x-r},{y} A{r},{r} 0 1 0 {x+r},{y} A{r},{r} 0 1 0 {x-r},{y}"
    if tag in ("polyline", "polygon"):
        return "M" + attrs["points"] + (" Z" if tag == "polygon" else "")
    raise ValueError(f"Unsupported vendored icon element: {tag}")

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--check", action="store_true")
args = parser.parse_args()
lines = ['<ResourceDictionary xmlns="https://github.com/avaloniaui" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">']
for source in sorted((ROOT / "Assets/Icons").glob("*.svg")):
    data = " ".join(geometry(element) for element in ET.parse(source).getroot())
    lines.append(f'  <StreamGeometry x:Key="Icon-{source.stem}">{escape(data)}</StreamGeometry>')
lines.append("</ResourceDictionary>")
expected = "\n".join(lines) + "\n"
target = ROOT / "Theme/Icons.axaml"
if args.check:
    if target.read_text(encoding="utf-8") != expected: raise SystemExit("Icon resources are stale; run python tools/generate_icons.py")
    print("Icon resources match vendored SVGs")
else:
    target.write_text(expected, encoding="utf-8")
