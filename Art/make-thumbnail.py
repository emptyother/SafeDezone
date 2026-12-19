#!/usr/bin/env python3
"""Genererer Thumbnail.svg for Safe Dezone. Kjør: python3 make-thumbnail.py && inkscape ..."""
cell, gap = 132, 14
cols, rows = 5, 3
gw = cols * cell + (cols - 1) * gap
x0 = (1024 - gw) // 2
y0 = 150
# Ruter med bygning (beskyttet). Resten er avsonet.
occupied = {(0, 0), (1, 0), (0, 1), (2, 1), (1, 2), (3, 0), (4, 2)}
house = "M{cx},{top} L{r},{eave} H{br} V{bot} H{bl} V{eave} H{l} Z M{dl},{dtop} H{dr} V{bot} H{dl} Z"

parts = []
for r in range(rows):
    for c in range(cols):
        x = x0 + c * (cell + gap)
        y = y0 + r * (cell + gap)
        if (c, r) in occupied:
            parts.append(f'<rect x="{x}" y="{y}" width="{cell}" height="{cell}" rx="14" fill="url(#zone)"/>')
            cx = x + cell / 2
            s = cell / 11
            d = house.format(
                cx=cx, top=y + 2.0 * s, l=cx - 4.6 * s, r=cx + 4.6 * s, eave=y + 5.8 * s,
                bl=cx - 3.1 * s, br=cx + 3.1 * s, bot=y + 9.6 * s,
                dl=cx - 0.8 * s, dr=cx + 0.8 * s, dtop=y + 7.2 * s)
            parts.append(f'<path d="{d}" fill="#ffffff" fill-rule="evenodd"/>')
        else:
            parts.append(
                f'<rect x="{x + 5}" y="{y + 5}" width="{cell - 10}" height="{cell - 10}" rx="11" '
                f'fill="#ffffff" fill-opacity="0.04" stroke="#ffffff" stroke-opacity="0.75" '
                f'stroke-width="7" stroke-dasharray="20 13"/>')

grid = "\n    ".join(parts)
svg = f'''<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024">
  <defs>
    <linearGradient id="bg" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0" stop-color="#24476d"/>
      <stop offset="1" stop-color="#0f1d2f"/>
    </linearGradient>
    <linearGradient id="zone" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0" stop-color="#7fd16a"/>
      <stop offset="1" stop-color="#4fa64a"/>
    </linearGradient>
  </defs>
  <rect width="1024" height="1024" fill="url(#bg)"/>
  <g>
    {grid}
  </g>
  <text x="512" y="790" text-anchor="middle" font-family="Ubuntu Sans" font-weight="700" font-size="124" fill="#ffffff">Safe Dezone</text>
  <text x="512" y="872" text-anchor="middle" font-family="Ubuntu Sans" font-weight="400" font-size="46" fill="#cfe0f2">Dezone empty cells. Keep buildings zoned.</text>
</svg>
'''
open("Thumbnail.svg", "w").write(svg)
print("Thumbnail.svg skrevet")
