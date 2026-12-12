"""Builds report.html from content.py, prints it to PDF with headless Chrome, and renders PNG previews."""
import pathlib, subprocess, sys, tempfile
import fitz

sys.path.insert(0, str(pathlib.Path(__file__).parent))
import kit
import content

ROOT = kit.ROOT
CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"


def main():
    html = kit.doc(content.pages())
    out_html = ROOT / "report.html"
    out_html.write_text(html, encoding="utf-8")
    pdf = ROOT / "report.pdf"
    with tempfile.TemporaryDirectory() as prof:
        subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--no-pdf-header-footer",
                        f"--user-data-dir={prof}", f"--print-to-pdf={pdf}", out_html.as_uri()],
                       check=True, capture_output=True, timeout=180)
    d = fitz.open(pdf)
    prev = ROOT / "preview"
    prev.mkdir(exist_ok=True)
    for old in prev.glob("*.png"):
        old.unlink()
    want = [int(a) for a in sys.argv[1:]] or range(1, d.page_count + 1)
    for n in want:
        if 1 <= n <= d.page_count:
            d[n - 1].get_pixmap(dpi=int(content.PREVIEW_DPI)).save(prev / f"p{n:02d}.png")
    fonts = sorted({f[3] for i in range(d.page_count) for f in d[i].get_fonts()})
    print(f"pages={d.page_count} size={pdf.stat().st_size // 1024} KB fonts={fonts}")


if __name__ == "__main__":
    main()
