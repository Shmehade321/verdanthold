"""Draws verdanthold.ico from the shapes in icon.svg. Needs Pillow."""
import pathlib, re, xml.etree.ElementTree as ET
from PIL import Image, ImageDraw

here = pathlib.Path(__file__).parent
K = 16
im = Image.new("RGBA", (128 * K, 128 * K)); d = ImageDraw.Draw(im)
for e in ET.parse(here.parent.parent / "icon.svg").getroot():
    if e.tag.endswith("rect"):
        d.rounded_rectangle((0, 0, 128 * K - 1, 128 * K - 1), int(e.get("rx")) * K, e.get("fill"))
        continue
    x = y = 0; pts = []
    for c, a in re.findall(r"([MLHVZ])([^MLHVZ]*)", e.get("d")):
        n = [float(v) for v in a.split()]
        if c == "V": y = n[0]; pts.append((x * K, y * K))
        elif c == "H": x = n[0]; pts.append((x * K, y * K))
        else:
            for i in range(0, len(n), 2): x, y = n[i:i + 2]; pts.append((x * K, y * K))
    d.polygon(pts, e.get("fill"))
im.resize((256, 256), Image.LANCZOS).save(here / "verdanthold.ico", sizes=[(s, s) for s in (16, 24, 32, 48, 64, 128, 256)])
