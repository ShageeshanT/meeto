import base64, json, pathlib, platform, sys, uuid, concurrent.futures as cf
import httpx

BASE = "https://chatgpt.com/backend-api/codex"
VERSION = "0.174.0"
OUT = pathlib.Path(sys.argv[1])
tokens = json.loads((pathlib.Path.home() / ".codex" / "auth.json").read_text())["tokens"]

def headers():
    return {
        "Authorization": f"Bearer {tokens['access_token']}",
        "ChatGPT-Account-ID": tokens["account_id"],
        "originator": "codex_cli_rs",
        "version": VERSION,
        "User-Agent": f"codex_cli_rs/{VERSION} ({platform.system()} {platform.version()}; {platform.machine().lower()}) WindowsTerminal",
        "x-codex-image-turn-id": str(uuid.uuid4()),
        "Content-Type": "application/json",
    }

JOBS = {
    "watermark": ("1024x1536",
        "A very light, subtle watermark background for a professional corporate A4 report page. "
        "Faint pale periwinkle-blue and soft grey line art of an AI neural network: thin hexagon outlines, "
        "small connected nodes and dots, delicate circuit-board traces and molecule-like connections. "
        "The pattern sits mostly in the top-right corner and the bottom-left corner and fades smoothly into "
        "a clean pure white centre. Minimal, elegant, very low contrast, plenty of empty white space for text. "
        "Flat vector style. No text, no letters, no logos, no people."),
    "cover": ("1536x1024",
        "A clean, modern, premium illustration for the cover of a technology report about private on-device AI. "
        "A sleek open laptop seen from a three-quarter angle on a bright white surface; above the keyboard a glowing "
        "translucent neural-network brain made of periwinkle-blue and indigo light lines and nodes, with a small "
        "padlock shape woven into the network to suggest privacy. Soft white background with faint hexagon line "
        "patterns, gentle blue and soft orange accent light. Corporate, optimistic, airy, high-end. "
        "No text, no letters, no logos, no brand names, no people."),
}

def run(name):
    size, prompt = JOBS[name]
    body = {"prompt": prompt, "model": "gpt-image-2", "background": "opaque", "quality": "high", "size": size}
    r = httpx.post(BASE + "/images/generations", headers=headers(), json=body, timeout=420)
    if r.status_code != 200:
        return f"{name}: HTTP {r.status_code} {r.text[:300]}"
    data = base64.b64decode(r.json()["data"][0]["b64_json"])
    (OUT / f"{name}.png").write_bytes(data)
    return f"{name}: saved {len(data)//1024} KB ({r.json().get('size')}, {r.json().get('quality')})"

names = sys.argv[2:] or list(JOBS)
with cf.ThreadPoolExecutor(len(names)) as ex:
    for line in ex.map(run, names):
        print(line, flush=True)
