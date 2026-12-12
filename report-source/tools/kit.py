"""Design kit for the LeadsGen model-research report: CSS, page shell and reusable blocks."""
import html, pathlib, re

ROOT = pathlib.Path(__file__).resolve().parent.parent
DL = ROOT / "dl"

NAVY = "#1C2A4D"
BLUE = "#4E66E8"
SKY = "#8FA2F5"
RED = "#E4472C"
REDT = "#D23C1E"
INK = "#3F4656"
MUTED = "#7A8193"
LINE = "#DCE1EC"

CSS = f"""
@page {{ size: A4; margin: 0; }}
* {{ box-sizing: border-box; margin: 0; padding: 0; }}
html, body {{ font-family: 'Lato', Arial, sans-serif; color: {INK}; font-size: 9.2pt; line-height: 1.45;
  -webkit-print-color-adjust: exact; print-color-adjust: exact; }}
b, strong {{ color: {NAVY}; font-weight: 700; }}
.page {{ width: 210mm; height: 297mm; position: relative; overflow: hidden; break-after: page;
  background: #fff url(assets/watermark.jpg) center / 100% 100% no-repeat; }}
.page:last-child {{ break-after: auto; }}
.hdr {{ position: absolute; top: 10mm; left: 16mm; right: 15mm; height: 12mm; display: flex;
  align-items: flex-end; justify-content: space-between; }}
.hdr-title {{ font-weight: 300; font-size: 17pt; color: {RED}; line-height: 1; }}
.hdr-logo {{ height: 5.4mm; margin-bottom: 1mm; }}
.hdr-line {{ position: absolute; top: 24.5mm; left: 16mm; right: 15mm; border-top: 1.1pt solid {BLUE}; }}
.hdr-line::after {{ content: ''; position: absolute; right: 0; top: -1.1pt; width: 42mm; border-top: 2.4pt solid {BLUE}; }}
.content {{ position: absolute; top: 30mm; left: 16mm; right: 16mm; bottom: 15mm; display: flex;
  flex-direction: column; gap: 4.2mm; }}
.ftr {{ position: absolute; bottom: 7mm; left: 16mm; right: 16mm; display: flex; justify-content: space-between;
  font-size: 7.4pt; color: {MUTED}; letter-spacing: .2pt; }}
.ftr .site {{ position: absolute; left: 0; right: 0; text-align: center; }}
.banner {{ align-self: flex-start; position: relative; margin-left: -16mm; padding: 1.9mm 13mm 1.9mm 16mm;
  background: {NAVY}; color: #fff; font-size: 12.5pt; font-weight: 400; letter-spacing: .2pt; line-height: 1.25;
  clip-path: polygon(0 0, 100% 0, calc(100% - 6mm) 100%, 0 100%); }}
.sub {{ font-family: 'Roboto Condensed', 'Arial Narrow', sans-serif; font-weight: 700; text-transform: uppercase;
  color: {BLUE}; font-size: 9.8pt; letter-spacing: .3pt; line-height: 1.25; }}
.sub.red {{ color: {REDT}; }}
.sub.navy {{ color: {NAVY}; }}
p {{ margin: 0; }}
.lead {{ font-size: 10.4pt; line-height: 1.5; color: {INK}; font-weight: 300; }}
.lead b {{ font-weight: 700; }}
.hl {{ color: {REDT}; font-weight: 700; }}
.small {{ font-size: 7.8pt; color: {MUTED}; line-height: 1.4; }}
.src {{ font-size: 6.9pt; color: {MUTED}; line-height: 1.35; }}
.row {{ display: flex; gap: 5mm; }}
.col {{ display: flex; flex-direction: column; gap: 2.4mm; flex: 1; min-width: 0; }}
.grid2 {{ display: grid; grid-template-columns: 1fr 1fr; gap: 3.2mm 6mm; }}
.grid3 {{ display: grid; grid-template-columns: 1fr 1fr 1fr; gap: 3.2mm 5mm; }}
.grid4 {{ display: grid; grid-template-columns: 1fr 1fr 1fr 1fr; gap: 3mm 4mm; }}
.card {{ background: rgba(255,255,255,.86); border: .7pt solid {LINE}; border-radius: 2.4mm; padding: 3.2mm 3.6mm; }}
.card.navy {{ background: {NAVY}; border-color: {NAVY}; color: #D9DFF2; }}
.card.navy b {{ color: #fff; }}
.stat {{ display: flex; flex-direction: column; gap: .6mm; }}
.stat .num {{ font-size: 21pt; font-weight: 900; color: {NAVY}; line-height: 1; letter-spacing: -.3pt; }}
.stat .num.red {{ color: {RED}; }}
.stat .num.blue {{ color: {BLUE}; }}
.stat .lbl {{ font-size: 8.2pt; color: {INK}; line-height: 1.35; }}
.chk {{ display: grid; grid-template-columns: 4.2mm 1fr; gap: 1.6mm; align-items: start; }}
.chk svg {{ width: 3.8mm; height: 3.8mm; margin-top: .35mm; }}
.chk .t b {{ color: {NAVY}; }}
.icons {{ display: grid; gap: 4mm 3mm; text-align: center; }}
.ico {{ display: flex; flex-direction: column; align-items: center; gap: 1.6mm; }}
.ico .disc {{ width: 13mm; height: 13mm; border-radius: 50%; display: flex; align-items: center; justify-content: center;
  box-shadow: 0 .6mm 1.6mm rgba(28,42,77,.18); }}
.ico .disc svg {{ width: 6.4mm; height: 6.4mm; }}
.ico .cap {{ font-family: 'Roboto Condensed', 'Arial Narrow', sans-serif; font-weight: 700; text-transform: uppercase;
  font-size: 7.4pt; color: {NAVY}; line-height: 1.2; letter-spacing: .2pt; }}
.ico .txt {{ font-size: 7.6pt; color: {INK}; line-height: 1.35; }}
.blue-bg {{ background: {BLUE}; }}
.red-bg {{ background: {RED}; }}
.navy-bg {{ background: {NAVY}; }}
.quote {{ position: relative; padding: 4mm 9mm; text-align: center; font-size: 12.2pt; font-weight: 300; color: {NAVY};
  line-height: 1.45; }}
.quote::before, .quote::after {{ content: ''; position: absolute; width: 16mm; height: 9mm; }}
.quote::before {{ left: 0; top: 0; border-left: .9pt solid {SKY}; border-top: .9pt solid {SKY}; }}
.quote::after {{ right: 0; bottom: 0; border-right: .9pt solid {SKY}; border-bottom: .9pt solid {SKY}; }}
.quote b {{ font-weight: 700; color: {REDT}; }}
table.t {{ width: 100%; border-collapse: collapse; font-size: 7.9pt; line-height: 1.33; background: rgba(255,255,255,.9); }}
table.t th {{ background: {NAVY}; color: #fff; font-weight: 700; text-align: left; padding: 1.5mm 2mm; font-size: 7.6pt;
  letter-spacing: .2pt; }}
table.t td {{ padding: 1.35mm 2mm; border-bottom: .6pt solid {LINE}; vertical-align: top; }}
table.t tr:nth-child(even) td {{ background: rgba(78,102,232,.045); }}
table.t td.n, table.t th.n {{ text-align: right; white-space: nowrap; }}
table.t td b {{ color: {NAVY}; }}
.mdl {{ display: inline-flex; align-items: center; gap: 1.4mm; }}
.mdl img {{ width: 3.6mm; height: 3.6mm; }}
.tag {{ display: inline-block; font-size: 6.6pt; font-weight: 700; padding: .2mm 1.3mm; border-radius: 1mm;
  letter-spacing: .2pt; text-transform: uppercase; white-space: nowrap; }}
.tag.ok {{ background: #E3F4EA; color: #1E6B43; }}
.tag.warn {{ background: #FDEBD3; color: #8A4B05; }}
.tag.no {{ background: #FBE1DC; color: #9B2A14; }}
.tag.info {{ background: #E5E9FC; color: #3346B8; }}
/* bar charts */
.chart {{ display: flex; flex-direction: column; gap: 1.3mm; }}
.chart .ttl {{ font-family: 'Roboto Condensed', 'Arial Narrow', sans-serif; font-weight: 700; font-size: 8.4pt;
  color: {NAVY}; text-transform: uppercase; letter-spacing: .3pt; }}
.chart .note {{ font-size: 6.9pt; color: {MUTED}; }}
.bar {{ display: grid; align-items: center; gap: 1.8mm; font-size: 7.7pt; }}
.bar .nm {{ display: flex; align-items: center; gap: 1.4mm; color: {INK}; white-space: nowrap; overflow: hidden; }}
.bar .nm img {{ width: 3.5mm; height: 3.5mm; flex: none; }}
.bar .trk {{ height: 3.6mm; background: rgba(28,42,77,.06); border-radius: .8mm; position: relative; }}
.bar .fill {{ position: absolute; left: 0; top: 0; bottom: 0; border-radius: .8mm; }}
.bar .val {{ font-weight: 700; color: {NAVY}; text-align: right; white-space: nowrap; }}
.bar.us .nm {{ font-weight: 700; color: {NAVY}; }}
.legend {{ display: flex; gap: 4mm; font-size: 7pt; color: {INK}; flex-wrap: wrap; }}
.legend i {{ display: inline-block; width: 2.6mm; height: 2.6mm; border-radius: .6mm; margin-right: 1mm; vertical-align: -.3mm; }}
.stack {{ display: flex; height: 7mm; border-radius: 1.2mm; overflow: hidden; }}
.stack > div {{ display: flex; align-items: center; justify-content: center; color: #fff; font-size: 7pt; font-weight: 700;
  white-space: nowrap; overflow: hidden; }}
ul.dots {{ list-style: none; display: flex; flex-direction: column; gap: 1.3mm; }}
ul.dots li {{ position: relative; padding-left: 3.6mm; }}
ul.dots li::before {{ content: ''; position: absolute; left: .4mm; top: 1.6mm; width: 1.6mm; height: 1.6mm; border-radius: 50%;
  background: {BLUE}; }}
ul.dots.red li::before {{ background: {RED}; }}
"""

FONTS = ('<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Lato:wght@300;400;700;900'
         '&family=Roboto+Condensed:wght@700&display=block">')

_ALLOWED = re.compile(r"<(path|circle|rect|line|polyline|polygon|ellipse)\b[^>]*?/?>", re.S)


def icon(name, color="#fff", stroke=2.0):
    """A Lucide icon inlined as plain shapes (nothing but drawing elements is kept)."""
    raw = (DL / "icon" / f"{name}.svg").read_text(encoding="utf-8")
    shapes = "".join(m.group(0) for m in _ALLOWED.finditer(raw) if " on" not in m.group(0).lower())
    return (f'<svg viewBox="0 0 24 24" fill="none" stroke="{color}" stroke-width="{stroke}" '
            f'stroke-linecap="round" stroke-linejoin="round">{shapes}</svg>')


def brand(name):
    p = DL / "brand" / f"{name}.svg"
    return f'<img src="dl/brand/{name}.svg" alt="">' if p.exists() else ""


def esc(s):
    return html.escape(s, quote=False)


def page(title, body, n):
    return f"""
<section class="page">
  <div class="hdr"><div class="hdr-title">{title}</div><img class="hdr-logo" src="assets/leadsgen-logo.png" alt="LeadsGen"></div>
  <div class="hdr-line"></div>
  <div class="content">{body}</div>
  <div class="ftr"><span>Private AI on Your Laptop · Model Research</span><span class="site">www.leadsgen.tech</span><span>{n}</span></div>
</section>"""


def banner(text):
    return f'<div class="banner">{text}</div>'


def chk(label, text, color=BLUE):
    return f'<div class="chk">{icon("square-check", color, 2.2)}<div class="t"><b>{label}</b> {text}</div></div>'


def ico(name, cap, txt="", bg="blue-bg"):
    t = f'<div class="txt">{txt}</div>' if txt else ""
    return f'<div class="ico"><div class="disc {bg}">{icon(name)}</div><div class="cap">{cap}</div>{t}</div>'


def stat(num, label, cls=""):
    return f'<div class="stat"><div class="num {cls}">{num}</div><div class="lbl">{label}</div></div>'


def bars(title, rows, maxv, unit="", note="", name_w="34mm", val_w="11mm", fmt="{:g}"):
    """rows: (label, value, color, brand_or_None, is_us)"""
    out = [f'<div class="chart"><div class="ttl">{title}</div>']
    for label, v, color, b, us in rows:
        w = 0.0 if v is None else max(0.0, min(100.0, 100.0 * v / maxv))
        logo = brand(b) if b else ""
        val = (fmt.format(v) + unit) if v is not None else "n/a"
        out.append(f'<div class="bar{" us" if us else ""}" style="grid-template-columns:{name_w} 1fr {val_w}">'
                   f'<div class="nm">{logo}<span>{label}</span></div>'
                   f'<div class="trk"><div class="fill" style="width:{w:.1f}%;background:{color}"></div></div>'
                   f'<div class="val">{val}</div></div>')
    if note:
        out.append(f'<div class="note">{note}</div>')
    out.append("</div>")
    return "".join(out)


def doc(pages_html):
    return (f'<!doctype html><html lang="en"><head><meta charset="utf-8"><title>Private AI on Your Laptop — Model Research'
            f'</title>{FONTS}<style>{CSS}</style></head><body>{"".join(pages_html)}</body></html>')
