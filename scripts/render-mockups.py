"""Render this repository's static SVG primitives with Windows system fonts.

Run with the isolated environment from Setup-Dev.ps1 -WithMockups.
SVG files remain the editable source; no temporary authoring scripts are needed.
"""

import argparse
import math
import os
from pathlib import Path
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont


def render(source: Path, destination: Path) -> None:
    root = ET.parse(source).getroot()
    width, height = int(root.attrib["width"]), int(root.attrib["height"])
    scale = 2
    image = Image.new("RGB", (width * scale, height * scale), "white")
    draw = ImageDraw.Draw(image)
    fonts = Path(os.environ.get("WINDIR", "C:/Windows")) / "Fonts"
    for element in root:
        kind, attrs = element.tag.split("}")[-1], element.attrib
        fill = attrs.get("fill")
        fill = None if fill == "none" else fill
        stroke = attrs.get("stroke")
        stroke = None if stroke == "none" else stroke
        weight = max(1, round(float(attrs.get("stroke-width", 1)) * scale))
        if kind in {"title", "desc"}:
            continue
        if kind == "rect":
            x, y, w, h = [float(attrs.get(key, 0)) * scale for key in ("x", "y", "width", "height")]
            if "opacity" in attrs:
                overlay = image.copy()
                ImageDraw.Draw(overlay).rectangle((x, y, x + w, y + h), fill=fill)
                image = Image.blend(image, overlay, float(attrs["opacity"]))
                draw = ImageDraw.Draw(image)
            else:
                draw.rounded_rectangle((x, y, x + w, y + h), radius=float(attrs.get("rx", 0)) * scale,
                                       fill=fill, outline=stroke, width=weight)
        elif kind == "circle":
            x, y, radius = [float(attrs[key]) * scale for key in ("cx", "cy", "r")]
            draw.ellipse((x - radius, y - radius, x + radius, y + radius),
                         fill=fill, outline=stroke, width=weight)
        elif kind == "polyline":
            points = [tuple(float(value) * scale for value in item.split(",")) for item in attrs["points"].split()]
            dash = attrs.get("stroke-dasharray")
            if not dash:
                draw.line(points, fill=stroke, width=weight, joint="curve")
                continue
            lengths = [float(value) * scale for value in dash.replace(",", " ").split()]
            if not lengths or min(lengths) <= 0:
                raise ValueError(f"Invalid dash pattern: {source}")
            phase, remaining = 0, lengths[0]
            for start, end in zip(points, points[1:]):
                dx, dy = end[0] - start[0], end[1] - start[1]
                length, position = math.hypot(dx, dy), 0.0
                while position < length:
                    step = min(remaining, length - position)
                    if phase % 2 == 0:
                        draw.line((start[0] + dx * position / length, start[1] + dy * position / length,
                                   start[0] + dx * (position + step) / length, start[1] + dy * (position + step) / length),
                                  fill=stroke, width=weight)
                    position += step
                    remaining -= step
                    if remaining < 0.001:
                        phase = (phase + 1) % len(lengths)
                        remaining = lengths[phase]
        elif kind == "text":
            bold = attrs.get("font-weight") == "600"
            filename = ("consolab.ttf" if bold else "consola.ttf") if attrs.get("font-family") == "Consolas" else ("seguisb.ttf" if bold else "segoeui.ttf")
            font = ImageFont.truetype(str(fonts / filename), int(float(attrs["font-size"]) * scale))
            point = (float(attrs["x"]) * scale, float(attrs["y"]) * scale)
            value = element.text or ""
            bounds = draw.textbbox(point, value, font=font, anchor="lt")
            if bounds[0] < 0 or bounds[1] < 0 or bounds[2] > width * scale or bounds[3] > height * scale:
                raise ValueError(f"Text outside viewport in {source}: {value}")
            draw.text(point, value, font=font, fill=fill, anchor="lt")
        else:
            raise ValueError(f"Unsupported SVG primitive {kind}: {source}")
    destination.parent.mkdir(parents=True, exist_ok=True)
    image.resize((width, height), Image.Resampling.LANCZOS).save(destination)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, help="One SVG file or a directory of SVG sheets")
    parser.add_argument("--output-dir", required=True, type=Path, help="Destination for PNGs; original SVGs remain unchanged")
    args = parser.parse_args()
    sources = sorted(args.source.rglob("*.svg")) if args.source.is_dir() else [args.source]
    if not sources:
        parser.error("No SVG sheets found")
    for svg in sources:
        relative = svg.relative_to(args.source) if args.source.is_dir() else Path(svg.name)
        render(svg, args.output_dir / relative.with_suffix(".png"))
    print(f"Rendered {len(sources)} static sheets; viewport text bounds checked")
