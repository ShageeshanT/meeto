"""Page content for the LeadsGen model-research report."""
from kit import *

PREVIEW_DPI = 80


def cover():
    pillars = "".join([
        ico("lock", "100% on the device", bg="navy-bg"),
        ico("sparkles", "Free open-source models", bg="blue-bg"),
        ico("laptop", "Built for 8 GB laptops", bg="red-bg"),
        ico("languages", "English · Sinhala · Tamil", bg="blue-bg"),
    ])
    return f"""
<section class="page cover">
<style>
.cover {{ background: #fff; }}
.cover .hero {{ position: absolute; left: 0; right: 0; top: 0; height: 158mm; overflow: hidden; }}
.cover .hero img {{ width: 100%; height: 100%; object-fit: cover; object-position: center 45%; }}
.cover .hero .fade {{ position: absolute; left: 0; right: 0; bottom: 0; height: 60mm;
  background: linear-gradient(to bottom, rgba(255,255,255,0), #fff 90%); }}
.cover .wm {{ position: absolute; left: 0; right: 0; bottom: 0; height: 120mm; overflow: hidden; opacity: .9; }}
.cover .wm img {{ position: absolute; bottom: 0; left: 0; width: 100%; }}
.cover .logo {{ position: absolute; top: 12mm; left: 16mm; height: 7.2mm; }}
.cover .body {{ position: absolute; left: 16mm; right: 16mm; top: 146mm; bottom: 13mm; display: flex;
  flex-direction: column; gap: 4.2mm; }}
.cover h1 {{ font-size: 32pt; font-weight: 900; color: {NAVY}; line-height: 1.06; letter-spacing: -.6pt; }}
.cover .subt {{ font-size: 14.5pt; font-weight: 300; color: {RED}; line-height: 1.3; }}
.cover .intro {{ font-size: 10.2pt; font-weight: 300; line-height: 1.55; max-width: 165mm; }}
.cover .pillars {{ display: grid; grid-template-columns: repeat(4, 1fr); gap: 3mm; margin-top: 2mm; }}
.cover .foot {{ margin-top: auto; display: flex; justify-content: space-between; border-top: 1.1pt solid {BLUE};
  padding-top: 2.4mm; font-size: 8pt; color: {MUTED}; }}
.cover .foot b {{ color: {NAVY}; }}
</style>
<div class="wm"><img src="assets/watermark.jpg" alt=""></div>
<div class="hero"><img src="assets/cover.jpg" alt=""><div class="fade"></div></div>
<img class="logo" src="assets/leadsgen-logo.png" alt="LeadsGen">
<div class="body">
  {banner("Model Research Report &nbsp;·&nbsp; December 2026")}
  <h1>Private AI That Runs<br>on Your Laptop</h1>
  <div class="subt">Benchmarks, models and business use cases for local, open-source AI</div>
  <p class="intro">How the Qwen model inside our meeting assistant compares with cloud AI such as ChatGPT, Claude and
  Gemini, which free open-source models can take over everyday business tasks, and why all of it fits comfortably on an
  ordinary 8 GB laptop, with nothing ever leaving the device.</p>
  <div class="pillars">{pillars}</div>
  <div class="foot"><span>Prepared by <b>LeadsGen</b></span><span>www.leadsgen.tech</span><span>Confidential · for discussion</span></div>
</div>
</section>"""


def test_page():
    rows = [("Qwen3.5-4B (ours)", 70, RED, "qwen-color", True), ("GPT-4o (2024)", 73, NAVY, "openai", False),
            ("Claude (frontier)", 88, BLUE, "claude-color", False), ("Gemini (frontier)", 90, BLUE, "gemini-color", False)]
    body = (banner("Component test") +
            '<div class="sub">Strategy development &amp; execution</div>'
            '<p class="lead">This is a <b>layout test</b> with a <span class="hl">highlight</span>.</p>' +
            bars("Sample benchmark (placeholder numbers)", rows, 100, "%") +
            '<div class="grid2">' + chk("Savvy.", "Working with payors.") + chk("Realistic.", "Plans are made.") + '</div>' +
            '<div class="icons" style="grid-template-columns:repeat(5,1fr)">' +
            "".join(ico(n, c, bg=b) for n, c, b in [("mic", "Meeting notes", "blue-bg"), ("mail", "Email drafts", "red-bg"),
                                                     ("scan-text", "OCR", "blue-bg"), ("search", "Search", "red-bg"),
                                                     ("languages", "Translate", "blue-bg")]) + '</div>' +
            '<div class="quote">Local models are <b>more than enough</b> for meetings.</div>' +
            '<table class="t"><tr><th>Model</th><th class="n">Size</th><th>Licence</th></tr>'
            f'<tr><td><span class="mdl">{brand("qwen-color")}Qwen3.5-4B</span></td><td class="n">2.7 GB</td><td><span class="tag ok">Apache 2.0</span></td></tr>'
            f'<tr><td><span class="mdl">{brand("gemma-color")}Gemma</span></td><td class="n">3 GB</td><td><span class="tag warn">Gemma terms</span></td></tr></table>')
    return page("Component Test", body, 2)


def measured(n):
    speech = bars("Speech-to-text word error rate (lower is better)", [
        ("Sinhala · fine-tuned Whisper", 7.4, BLUE, None, False),
        ("Tamil · fine-tuned Whisper", 10.1, BLUE, None, False),
        ("English · Whisper small", 15.7, NAVY, "openai", False)], 20, "%", name_w="44mm", fmt="{:.1f}",
        note="Letter error rate: Sinhala 2.2%, English 4.4%, Tamil 7.9%. Public test sets with human transcripts "
             "(FLEURS; OpenSLR 30 for Sinhala, which may overlap the model's training data).")
    speed = bars("Transcription speed vs. real time (higher is faster)", [
        ("English", 2.3, RED, None, False), ("Tamil", 2.2, RED, None, False),
        ("Sinhala", 1.1, RED, None, False)], 2.6, "×", name_w="44mm", fmt="{:.1f}",
        note="Above 1× keeps up live. 2.3× means one minute of audio is transcribed in about 26 seconds.")
    stats = "".join([
        stat("10–13", "tokens per second written by Qwen3.5-4B on a 4 GB laptop graphics chip: about 450 words a minute, "
             "faster than people read (≈240 words a minute).", "red"),
        stat("~200", "tokens per second read: a 10-minute transcript is taken in within seconds.", "blue"),
        stat("4.1 GB", "total memory with both models loaded during a meeting (notes model 3.7 GB, speech 0.45 GB).", ""),
        stat("160 MB", "when no meeting is running: the models unload 60 seconds after use, and 4.2 GB is freed "
             "within a second when the app quits.", ""),
    ])
    checks = "".join([
        chk("English meeting, 2.5 min:", "title, topics, all 3 to-dos with owners and deadlines, a cause diagram, "
            "two speakers told apart, names spelled right."),
        chk("Tamil meeting:", "1% letter errors in the transcript and all 3 to-dos with the right owners and deadlines."),
        chk("Mixed English, Sinhala and Tamil:", "every language routed to its own model; all to-dos found."),
        chk("Honest gap:", "in Sinhala, numbers and dates in the notes are not yet reliable; a fix is planned.", RED),
    ])
    body = f"""
{banner("Measured on an ordinary business laptop")}
<p class="lead">We did not rely on published numbers alone. Every figure on this page was measured on a standard
business laptop (<b>Intel Core i7-1165G7, 16 GB RAM, NVIDIA T500 with 4 GB</b>) running our meeting assistant
with <b>Qwen3.5-4B</b> compressed to 4-bit and the Whisper speech models, entirely offline.</p>
<div class="grid4">{stats}</div>
<div class="row"><div class="col">{speech}</div><div class="col">{speed}</div></div>
<div class="sub">End-to-end test meetings: what the notes got right</div>
<div class="grid2">{checks}</div>
<p class="src">Test meetings used synthetic voices; a pilot on real meetings is the next step. Final notes arrive about
4 minutes after a 2.5-minute meeting ends. Reading speed: Brysbaert (2019), meta-analysis of 190 studies, 238 words/min
for silent reading of non-fiction. 1 token ≈ ¾ of an English word.</p>
"""
    return page("Qwen3.5-4B in Practice", body, n)


def duo(title, rows, labels, colors=(RED, NAVY), maxv=100, name_w="30mm", note="", keep=True):
    """rows: (benchmark, ours, other). Two thin bars per row and the share of the other model's score kept."""
    head = (f'<div class="legend"><span><i style="background:{colors[0]}"></i>{labels[0]}</span>'
            f'<span><i style="background:{colors[1]}"></i>{labels[1]}</span></div>')
    out = [f'<div class="chart"><div class="ttl">{title}</div>{head}']
    for name, a, b in rows:
        k = f'<div class="val" style="color:{BLUE}">{100 * a / b:.0f}%</div>' if keep else '<div></div>'
        out.append(
            f'<div class="bar" style="grid-template-columns:{name_w} 1fr 12mm;align-items:center">'
            f'<div class="nm">{name}</div><div style="display:flex;flex-direction:column;gap:.5mm">'
            f'<div style="display:flex;align-items:center;gap:1.4mm"><div class="trk" style="flex:1;height:2.6mm">'
            f'<div class="fill" style="width:{100 * a / maxv:.1f}%;background:{colors[0]}"></div></div>'
            f'<span style="width:8mm;font-weight:700;color:{NAVY};font-size:7.2pt">{a:g}</span></div>'
            f'<div style="display:flex;align-items:center;gap:1.4mm"><div class="trk" style="flex:1;height:2.6mm">'
            f'<div class="fill" style="width:{100 * b / maxv:.1f}%;background:{colors[1]}"></div></div>'
            f'<span style="width:8mm;font-weight:700;color:{MUTED};font-size:7.2pt">{b:g}</span></div></div>{k}</div>')
    if note:
        out.append(f'<div class="note">{note}</div>')
    out.append("</div>")
    return "".join(out)


def glance(n):
    tiles = "".join([
        stat("79.1", "MMLU-Pro score of Qwen3.5-4B, the model in our assistant. GPT-4o, 2024's cloud flagship: 74.0.", "red"),
        stat("77% vs 54%", "expert science questions (GPQA Diamond), our 4B model vs GPT-4o, measured by the same lab.", "blue"),
        stat("97–100%", "of full quality kept on everyday tasks after compressing the model to 4-bit.", ""),
        stat("2.7 GB", "model file; 4.1 GB of memory during a live meeting and 160 MB at rest.", "red"),
        stat("$0", "per-seat AI fees. Cloud chat plus note-taker seats cost a 50-person team about $24,000 a year.", "blue"),
        stat("18 of 20", "of the most common business AI tasks run on the models already installed.", ""),
    ])
    toc = [("The model we use: the Qwen3.5 family", 3), ("Compressed to fit a laptop: what 4-bit costs", 4),
           ("Measured on an ordinary business laptop", 5), ("Local AI vs. ChatGPT, Claude and Gemini", 6),
           ("Cost and privacy of cloud AI", 7), ("What businesses actually use AI for", 8), ("Use cases by industry", 9),
           ("Model catalog: language models", 10), ("Model catalog: speech, search, documents, translation", 11),
           ("20 everyday tasks, done locally", 12), ("Designed for 8 GB laptops", 13), ("Our product: today and next", 14),
           ("Conclusion and next step", 15), ("Sources and method", 16)]
    rows = "".join(f'<div style="display:flex;gap:2mm;align-items:baseline;border-bottom:.6pt dotted {LINE};padding:1.1mm 0">'
                   f'<span style="flex:1">{t}</span><b>{p}</b></div>' for t, p in toc)
    body = f"""
{banner("At a glance")}
<p class="lead">Our meeting assistant runs <b>entirely on the user's laptop</b>: speech recognition, notes, summaries and
translation, with nothing sent to the cloud. This report shows how good the local models are, what they cost, which
business tasks they can take over, and why that is <span class="hl">more than enough</span> for everyday work.</p>
<div class="grid3" style="gap:6mm 6mm">{tiles}</div>
<div class="quote">Small, free, private models now match or beat the paid cloud flagships of 2024 on the skills that
everyday business work depends on: <b>understanding, following instructions, summarising and writing</b>.</div>
<div class="row" style="gap:8mm;align-items:flex-start">
  <div class="col" style="flex:1.1"><div class="sub">Contents</div><div style="font-size:8.6pt">{rows}</div></div>
  <div class="col" style="flex:.9;gap:3mm"><div class="sub">Key terms</div>
    {chk("Parameters:", "the size of a model's “brain”, in billions. More is smarter, but heavier.")}
    {chk("4-bit / quantized:", "the model compressed to about a third of its size so it fits a laptop.")}
    {chk("Benchmark:", "a standard exam for AI models; we compare like with like wherever possible.")}
    {chk("Local / on-device:", "the AI runs on the laptop itself; no data goes to an outside server.")}
  </div>
</div>
"""
    return page("Executive Summary", body, n)


def family(n):
    rows = [
        ("Qwen3.5-0.8B", "Dense", "0.8B", "Mar 2026", '<span class="tag ok">Yes · tiny</span>'),
        ("Qwen3.5-2B", "Dense", "2B", "Mar 2026", '<span class="tag ok">Yes · light</span>'),
        ("<b>Qwen3.5-4B (ours)</b>", "Dense", "<b>4B</b>", "Mar 2026", '<span class="tag ok">Yes · 2.7 GB at 4-bit</span>'),
        ("Qwen3.5-9B", "Dense", "9B", "Mar 2026", '<span class="tag warn">Tight · ≈5.5 GB</span>'),
        ("Qwen3.5-27B", "Dense", "27B", "Feb 2026", '<span class="tag no">No · ≈16 GB+</span>'),
        ("Qwen3.5-35B-A3B", "Mixture of experts", "35B total / 3B active", "Feb 2026", '<span class="tag no">No · ≈20 GB+</span>'),
        ("Qwen3.5-122B-A10B", "Mixture of experts", "122B / 10B", "Feb 2026", '<span class="tag no">No · server</span>'),
        ("<b>Qwen3.5-397B-A17B (flagship)</b>", "Mixture of experts", "397B / 17B", "Feb 2026", '<span class="tag no">No · data centre</span>'),
    ]
    table = ('<table class="t"><tr><th>Model</th><th>Type</th><th>Parameters</th><th>Released</th>'
             '<th>Runs on an 8 GB laptop?</th></tr>' +
             "".join(f"<tr><td>{a}</td><td>{b}</td><td>{c}</td><td>{d}</td><td>{e}</td></tr>" for a, b, c, d, e in rows) +
             "</table>")
    cards = "".join([
        stat("201", "languages and dialects, <b>Sinhala and Tamil included</b> in the official list (up from 119).", "red"),
        stat("262K", "tokens of context natively (about 20 hours of speech); on a laptop, memory sets the practical limit.", "blue"),
        stat("Apache 2.0", "licence: free for commercial use, no fees, no usage reporting.", ""),
        stat("Vision", "built in at every size: reads screenshots and scans (OCRBench 85.0 for the 4B).", ""),
    ])
    chart = duo("Qwen3.5-4B vs. the 397B flagship (official scores)", [
        ("IFEval · following instructions", 89.8, 92.6), ("MMLU-Redux · knowledge", 88.8, 94.9),
        ("TAU2 · tool use / agents", 79.9, 86.7), ("MMLU-Pro · hard knowledge", 79.1, 87.8),
        ("MMMLU · multilingual", 76.1, 88.5), ("GPQA · expert science", 76.2, 88.4),
        ("WMT24++ · translation", 66.6, 78.9), ("LiveCodeBench · coding", 55.8, 83.6)],
        ("Qwen3.5-4B (ours, ~100× smaller)", "Qwen3.5-397B-A17B flagship"), name_w="44mm",
        note="Right-hand column: share of the flagship's score the 4B keeps. Thinking mode, as published by Qwen.")
    body = f"""
{banner("The Qwen3.5 family, and where our model sits")}
<p class="lead">Qwen3.5 is Alibaba's open-weight model family, released in February–March 2026. <b>There is no 70B
Qwen3.5</b>: the family runs from 0.8 billion parameters up to the <b>397-billion-parameter flagship</b>, a
mixture-of-experts model that uses 17B parameters per word. (The last ~70B Qwen was Qwen2.5-72B, from 2024.) Our
assistant uses <span class="hl">Qwen3.5-4B</span>: the largest member that runs comfortably on a laptop.</p>
{table}
<div class="grid4">{cards}</div>
{chart}
<div class="quote">A model <b>about 100 times smaller</b> than the flagship keeps <b>84–97%</b> of its score on knowledge,
instructions, tool use and languages, the skills meeting notes depend on.</div>
<p class="src">Sources: Qwen3.5 blog (qwen.ai, 16 Feb 2026); Hugging Face model cards Qwen/Qwen3.5-4B and
Qwen3.5-397B-A17B; QwenLM GitHub. 8 GB-laptop column: approximate 4-bit file sizes (≈0.6 GB per billion parameters),
our estimate. Newer Qwen3.6/3.8 releases (2026) start at 27B, so 3.5-4B remains Qwen's newest small model.</p>
"""
    return page("The Model We Use: Qwen3.5-4B", body, n)


def quant(n):
    size = bars("File size of Qwen3.5-4B", [
        ("Full precision (BF16)", 8.42, NAVY, None, False), ("8-bit (Q8_0)", 4.48, BLUE, None, False),
        ("4-bit (Q4_K_M) · ours", 2.74, RED, "qwen-color", True)], 9, " GB", name_w="40mm", fmt="{:.2f}",
        note="4-bit is 67% smaller than full precision: it loads in seconds and leaves room for Windows, Zoom and Chrome.")
    keep = duo("4-bit vs. full precision, Qwen3.5-4B (Red Hat measurement)", [
        ("GSM8k · everyday maths", 94.5, 94.5), ("MATH-500 · school maths", 83.7, 84.5),
        ("IFEval · instructions", 90.4, 91.5), ("MMLU-Pro · knowledge", 77.5, 79.3),
        ("GPQA · expert science", 73.1, 79.6), ("AIME 2025 · competition maths", 73.3, 82.2)],
        ("4-bit", "Full precision (BF16)"), colors=(RED, "#9AA6C4"), name_w="44mm",
        note="Right-hand column: share of full-precision quality kept. 4-bit GPTQ (W4A16) on vLLM, averaged over seeds.")
    ppl = bars("Extra prediction error from 4-bit (perplexity rise, lower is better)", [
        ("Qwen2-7B · official GGUF test", 1.1, BLUE, "qwen-color", False),
        ("Qwen2-1.5B · official GGUF test", 1.7, BLUE, "qwen-color", False),
        ("Qwen3-4B · community test", 2.2, BLUE, "qwen-color", False)], 5, "%", name_w="48mm", fmt="{:.1f}")
    body = f"""
{banner("From 8.4 GB to 2.7 GB: what 4-bit compression costs")}
<p class="lead"><b>Quantization</b> stores each of the model's billions of numbers in 4 bits instead of 16, the way a
high-quality JPEG stores a photo in a fraction of the space of the RAW file. The model gets <b>three times smaller</b>
and faster to run. The question a buyer should ask is what it loses. The measurements below answer it.</p>
<div class="row"><div class="col">{size}</div><div class="col">{ppl}</div></div>
{keep}
<div class="grid3">
  {chk("Everyday work keeps 97–100%.", "Knowledge, instructions and arithmetic lose 0–2 points: the skills behind notes, summaries and emails.")}
  {chk("Hard reasoning loses more.", "Competition maths and PhD-level science lose 6–9 points. Meeting notes never need either.", RED)}
  {chk("We turn “thinking” off.", "Step-by-step thinking averages 2,654 extra tokens (≈2,000 words) per answer; for notes it only adds minutes, so we run the fast mode. Published scores in this report use thinking mode; our own meeting tests (next page) show the fast mode at work.")}
</div>
<p class="src">Sources: RedHatAI/Qwen3.5-4B-quantized.w4a16 (Hugging Face); Unsloth Qwen3.5-4B GGUF file sizes; Qwen2
GGUF perplexity tables (Qwen/Qwen2-7B-Instruct-GGUF); Qwen3-4B WikiText-2 run (b4ph/qwen3-4b-lowram-bench, single
community test); thinking-length figure: SaladCloud Qwen3.5 benchmarks (Mar 2026). A small independent Ollama Q4_K_M check
(100 samples) found IFEval 84.0 vs 89.8 official: we test our own build on real tasks rather than rely on one number.</p>
"""
    return page("Compressed to Fit a Laptop", body, n)


def versus(n):
    G = "#9AA6C4"
    gpqa = bars("GPQA Diamond · expert-level science questions", [
        ("Qwen3.5-4B · laptop (ours)", 77.1, RED, "qwen-color", True),
        ("Qwen3-4B · laptop (2025)", 66.7, "#F08A73", "qwen-color", False),
        ("Claude 3.5 Sonnet · cloud 2024", 59.9, NAVY, "claude-color", False),
        ("Gemma 4 E4B · laptop", 57.6, BLUE, "gemma-color", False),
        ("GPT-4o · cloud 2024", 54.3, NAVY, "openai", False),
        ("GPT-4o mini · cloud 2024", 42.6, G, "openai", False),
        ("Phi-4-mini · laptop", 33.1, G, "microsoft-color", False),
        ("Llama 3.2 3B · laptop", 25.5, G, "meta-color", False)], 100, "%", name_w="46mm", fmt="{:.1f}")
    ifb = bars("IFBench · following precise instructions", [
        ("Qwen3.5-4B · laptop (ours)", 52.0, RED, "qwen-color", True),
        ("Qwen3-4B · laptop (2025)", 49.8, "#F08A73", "qwen-color", False),
        ("Gemma 4 E4B · laptop", 44.2, BLUE, "gemma-color", False),
        ("GPT-4o · cloud 2024", 34.3, NAVY, "openai", False),
        ("GPT-4o mini · cloud 2024", 31.0, G, "openai", False),
        ("Llama 3.2 3B · laptop", 26.2, G, "meta-color", False),
        ("Phi-4-mini · laptop", 21.1, G, "microsoft-color", False)], 100, "%", name_w="46mm", fmt="{:.1f}")
    hle = bars("Humanity's Last Exam · the hardest public test (today's models)", [
        ("Claude Fable 5.2 · Anthropic", 74.3, NAVY, "claude-color", False),
        ("Claude Opus 5.5 · Anthropic", 61.4, NAVY, "claude-color", False),
        ("Claude Sonnet 5.5 · Anthropic", 55.0, NAVY, "claude-color", False),
        ("Claude Haiku 5.5 · Anthropic", 44.4, BLUE, "claude-color", False),
        ("Grok 4.7 · xAI", 43.1, BLUE, "grok", False),
        ("DeepSeek V4-Pro", 41.0, BLUE, "deepseek-color", False),
        ("GPT-6 Luna · OpenAI", 38.5, BLUE, "openai", False),
        ("Qwen3.5-4B · laptop (ours)", 9.9, RED, "qwen-color", True)], 100, "%", name_w="50mm", fmt="{:.1f}",
        note="OpenAI's GPT-6.2 Astra and Google's Gemini 4 Neon report a different variant (HLE-Diamond: 72.2% and 71.3%).")
    body = f"""
{banner("How a laptop model compares with ChatGPT, Claude and Gemini")}
<p class="lead">The fairest comparison is the <b>same tests run by the same independent lab</b>. Artificial Analysis tests
cloud and open models alike. On its results, the 4B model in our assistant <span class="hl">outscores GPT-4o and Claude 3.5
Sonnet</span>, the paid cloud flagships businesses ran on in 2024, on expert questions and on following instructions.</p>
<div class="row"><div class="col">{gpqa}</div><div class="col">{ifb}</div></div>
<div class="sub">Where the cloud still wins: the very hardest problems</div>
{hle}
<div class="grid2">
  {chk("Beats the 2024 flagships.", "Qwen3.5-4B scores 77.1% on GPQA Diamond against 54.3% for GPT-4o and 59.9% for Claude 3.5 Sonnet, measured by the same lab.")}
  {chk("One size up goes further.", "On Epoch AI's capability index, Qwen3.5-9B (139.5) ranks above GPT-4o (128.1) and Claude 3.5 Sonnet (130.0).")}
  {chk("Today's frontier is far ahead on research-grade work.", "PhD-level problem solving still belongs in the cloud. Meeting notes and emails are not that kind of task.", RED)}
  {chk("Grounded, not recalled.", "Small models recall trivia poorly (high error on memory-only quizzes), so our assistant only ever works from the transcript in front of it, never from memory.")}
</div>
<p class="src">Sources: Artificial Analysis model pages (GPQA Diamond, IFBench, Humanity's Last Exam as measured by AA), read
8 Dec 2026; Epoch AI Capabilities Index (ECI), Dec 2026; Google Gemini 4 Neon and OpenAI GPT-6.2 launch posts. Small-model
results are reasoning-mode where offered. Vendor-reported scores on the same benchmarks also show Qwen3.5-4B ahead of GPT-4o
(MMLU-Pro 79.1 vs 74.0, IFEval 89.8 vs 85.6), though test set-ups differ.</p>
"""
    return page("Local AI vs. Cloud AI", body, n)


def cost(n):
    seats = bars("Per-seat price, US$ per user per month (annual billing)", [
        ("Fathom Business · notes", 25.0, NAVY, None, False),
        ("Read.ai Enterprise · notes", 22.5, NAVY, None, False),
        ("Microsoft 365 Copilot Business", 21.0, BLUE, "microsoft-color", False),
        ("ChatGPT Business", 20.0, BLUE, "openai", False),
        ("Claude Team", 20.0, BLUE, "claude-color", False),
        ("Otter.ai Business · notes", 19.99, NAVY, None, False),
        ("Fireflies Business · notes", 19.0, NAVY, None, False),
        ("Granola Business · notes (monthly)", 14.0, NAVY, None, False),
        ("Open-source models on the laptop", 0.0, RED, "qwen-color", True)], 26, "", name_w="56mm", fmt="${:.2f}",
        note="Premium seats cost more: ChatGPT Business and Claude Team premium seats are $100 per user per month.")
    risk = "".join([
        stat("27%", "of organisations had banned generative AI “for the time being” (Cisco, 2024).", "red"),
        stat("48%", "of respondents admitted entering non-public company information into AI tools (Cisco, 2024).", "red"),
        stat("43%", "of security incidents involved “shadow AI”: staff using unapproved AI tools (IBM, 2026).", ""),
        stat("$4.99M", "average cost of a data breach in 2026 (IBM Cost of a Data Breach).", ""),
    ])
    body = f"""
{banner("What cloud AI costs, and what it risks")}
<div class="row">
  <div class="col" style="flex:1.25">{seats}</div>
  <div class="col" style="flex:.75">
    <div class="card navy"><div class="sub" style="color:#AFC0FF">A 50-person team</div>
    <div class="stat"><div class="num" style="color:#fff">≈ $24,000</div>
    <div class="lbl" style="color:#D9DFF2">a year for one AI-chat seat (ChatGPT Business, $20) and one meeting-notes seat
    (Otter Business, $19.99) per person, at annual list prices. <b>Local models: $0 in AI fees, every year.</b></div></div></div>
    <p class="small">Prices from each vendor's pricing page, December 2026. Microsoft list price shown ($18 promotional rate
    until 31 Dec 2026). Google Workspace bundles Gemini from $14 per user per month.</p>
  </div>
</div>
<div class="sub">The privacy problem, in numbers</div>
<div class="grid4">{risk}</div>
<div class="grid2">
  <div class="card">{chk("Samsung, 2023:", "an engineer uploaded confidential source code to ChatGPT, and another employee shared an entire internal meeting to have it turned into minutes. Samsung then banned generative AI tools for staff.", RED)}</div>
  <div class="card">{chk("Banks, 2023:", "JPMorgan, Bank of America, Citigroup, Goldman Sachs and Deutsche Bank restricted or blocked ChatGPT at work. Apple and Verizon followed.", RED)}</div>
  <div class="card">{chk("Retention:", "consumer AI chats can be kept for a long time: up to 5 years on Claude's consumer plans when training is on, and up to 3 years for Gemini chats seen by human reviewers.", RED)}</div>
  <div class="card">{chk("On the laptop, none of this applies:", "no upload, no retention by a vendor, no training on your data, and nothing for staff to paste into an outside service.")}</div>
</div>
<p class="src">Sources: openai.com/business/chatgpt-pricing; claude.com/pricing; microsoft.com Microsoft 365 Copilot pricing;
workspace.google.com/pricing; otter.ai/pricing; Fireflies pricing blog (Jul 2026); fathom.ai/pricing; read.ai plans;
granola.ai/pricing. Cisco Data Privacy Benchmark 2024; IBM Cost of a Data Breach 2025 and 2026 (via Help Net Security, 30 Jul
2026); Fortune, 2 and 19 May 2023; privacy.claude.com; support.google.com/gemini.</p>
"""
    return page("Cost &amp; Privacy", body, n)


def business(n):
    tasks = bars("What US workers who use AI chatbots use them for (Pew, 2025)", [
        ("Research and finding information", 57, BLUE, None, False),
        ("Editing their own writing", 52, BLUE, None, False),
        ("Drafting new text", 47, BLUE, None, False),
        ("Summarising documents or meetings", 40, RED, None, True),
        ("Brainstorming ideas", 35, BLUE, None, False),
        ("Analysing data or writing code", 27, NAVY, None, False)], 70, "%", name_w="52mm", fmt="{:.0f}")
    side = "".join([
        stat("88%", "of organisations use AI, 70% use generative AI (Stanford AI Index 2026).", ""),
        stat("78%", "of AI users bring their own AI tools to work, often unapproved (Microsoft 2024).", "red"),
        stat("40–60 min", "saved per day by ChatGPT Enterprise users (OpenAI, ~9,000 workers, 2025).", "blue"),
    ])
    meet = "".join([
        stat("3×", "more Teams meetings per week in 2023 than in February 2020 (+192%, Microsoft).", "blue"),
        stat("80%", "of workers want AI to summarise meetings and list action items (Microsoft 2023).", "red"),
        stat("78%", "struggle to get work done because of how many meetings they attend (Atlassian).", ""),
        stat("3.8×", "faster to catch up on a missed 35-minute meeting with AI notes (Microsoft study).", ""),
    ])
    priv = "".join([
        stat("55%", "of organisations avoided some gen-AI uses because of data issues (Deloitte 2024).", "red"),
        stat("73%", "name data privacy and security as the top AI risk (Deloitte 2026).", "red"),
        stat("86%", "believe data stored locally is safer (Cisco 2026).", ""),
        stat("81%", "face growing demand to keep data in the country (Cisco 2026).", ""),
    ])
    body = f"""
{banner("What businesses actually use AI for")}
<p class="lead">AI is now ordinary office equipment. What people do with it is mostly <b>everyday language work</b>:
finding information, editing, drafting and summarising. These are the tasks small models handle well, and
<span class="hl">none of them needs a data centre</span>.</p>
<div class="row"><div class="col" style="flex:1.35">{tasks}</div><div class="col" style="flex:.65;gap:3.4mm">{side}</div></div>
<div class="sub">Meetings: the biggest single time sink</div>
<div class="grid4">{meet}</div>
<div class="sub red">Why the data has to stay inside</div>
<div class="grid4">{priv}</div>
<div class="quote">Most of what companies pay cloud AI for is <b>search, edit, draft and summarise</b>. A laptop model
does all four <b>without the data ever leaving the building</b>.</div>
<div class="card navy"><div class="row" style="align-items:center">
  <div class="stat" style="flex:none;width:44mm"><div class="num" style="color:#fff">142×</div>
  <div class="lbl" style="color:#AFC0FF">smaller in two years</div></div>
  <div style="flex:1;font-size:8.8pt;line-height:1.5">The smallest model to score above 60% on the MMLU knowledge test shrank from
  <b>540 billion parameters in 2022 to 3.8 billion in 2024</b>, and the cost of running GPT-3.5-level AI fell more than
  <b>280-fold</b> (Stanford AI Index 2025). Laptop-sized models now do what needed a data centre three years ago.</div>
</div></div>
<p class="src">Sources: Pew Research Center (25 Feb 2025); Stanford HAI AI Index 2025 and 2026; Microsoft Work Trend Index 2023 and
2024; OpenAI State of Enterprise AI (Dec 2025); Atlassian workplace survey (5,000 knowledge workers); Microsoft Copilot early
users study (Nov 2023, n=60); Deloitte State of Gen AI Q3 2024 and State of AI in the Enterprise 2026; Cisco Data Privacy
Benchmark 2026.</p>
"""
    return page("How Businesses Use AI", body, n)


def industries(n):
    items = [
        ("wallet", "Finance &amp; banking", "Knowledge search 49%, invoice processing 37%, anomaly checks 34% of finance teams (Gartner).", "Client-call notes, policy Q&amp;A, invoice extraction", "navy-bg"),
        ("scale", "Legal", "Document review 74%, research 73%, summaries 72%, memo drafting 59% (Thomson Reuters).", "Privileged meeting notes, contract checklists", "red-bg"),
        ("heart-pulse", "Healthcare", "81% of physicians use AI: research summaries 39%, care notes 30%, translation 18% (AMA).", "Visit notes that never leave the clinic", "blue-bg"),
        ("shield-check", "Insurance", "65% of EU insurers use gen AI; document analysis and data extraction lead (EIOPA).", "Claim-call summaries, form extraction", "navy-bg"),
        ("user-check", "HR &amp; recruiting", "Job descriptions 66%, CV screening 44% of HR teams using AI (SHRM).", "Interview notes, job ads, CV summaries", "red-bg"),
        ("briefcase", "Sales", "87% of sales teams use AI; reps expect 36% less time drafting emails (Salesforce).", "Call notes and follow-up emails", "blue-bg"),
        ("sparkles", "Marketing", "Content creation and copywriting: 76% of marketers (Salesforce).", "Drafts, posts, product copy", "navy-bg"),
        ("headset", "Customer support", "30% of cases already handled by AI; about 4 hours a week freed per agent (Salesforce).", "Reply drafts, case summaries", "red-bg"),
        ("building-2", "Real estate", "Listing descriptions 75%, social posts 56%, follow-up emails 52% (NAR 2026).", "Listing copy, client follow-ups", "blue-bg"),
        ("graduation-cap", "Education", "60% of teachers used AI; weekly users save 5.9 hours a week (Gallup).", "Lesson plans, worksheets", "navy-bg"),
        ("landmark", "Government", "Drafting saves 24 min a day; over 70% search less (UK government Copilot trial).", "Minutes and briefings kept in-house", "red-bg"),
        ("globe", "Any team", "The same engine with an industry template, word list and output format.", "One product, many editions", "blue-bg"),
    ]
    cells = "".join(
        f'<div class="ico" style="gap:1.2mm"><div class="disc {bg}">{icon(i)}</div><div class="cap">{c}</div>'
        f'<div class="txt">{t}</div><div class="txt" style="color:{BLUE};font-weight:700">Local edition: {l}</div></div>'
        for i, c, t, l, bg in items)
    body = f"""
{banner("AI by industry: the everyday tasks a local edition can take over")}
<p class="lead">Every industry uses AI for the same core jobs (<b>summarise, draft, extract, search</b>), wrapped in its
own vocabulary and rules. That is why one private engine can serve them all, with an industry-specific edition on top.</p>
<div class="icons" style="grid-template-columns:repeat(4,1fr);gap:5mm 4mm">{cells}</div>
<div class="sub red">Regulated industries need the data to stay put</div>
<div class="grid2">
  {chk("Healthcare (HIPAA):", "a cloud provider that stores patient data is a “business associate” even if it only holds encrypted data, so a formal agreement is required. On-device processing avoids the hand-off.", RED)}
  {chk("Financial services (FINRA 24-09):", "existing rules apply to generative AI, including third-party tools, and firms' policies must cover data privacy.", RED)}
  {chk("Data residency:", "81% of organisations face growing demand to keep data in the country (Cisco 2026). A laptop never sends it anywhere.", RED)}
  {chk("Clinical proof it works:", "AI scribes that listen to visits are already mainstream: about two-thirds of US hospitals on Epic adopted ambient documentation by mid-2025.", BLUE)}
</div>
<p class="src">Sources: Gartner finance AI survey (Nov 2025); Thomson Reuters GenAI report (Apr 2025); AMA physician survey
(Mar 2026); EIOPA gen-AI survey via DLA Piper (Feb 2026); SHRM 2025 Talent Trends; Salesforce State of Sales 2026, State of
Service 2025 and marketers survey 2023; NAR Technology Report 2026; Gallup–Walton (Jun 2025); UK GDS Copilot experiment
(Jun 2025); HHS HIPAA cloud FAQ; FINRA Regulatory Notice 24-09; Cisco 2026; Becker's Hospital Review (hospital figure is a
secondary report).</p>
"""
    return page("Use Cases by Industry", body, n)


OK, WARN, NO, INFO = "ok", "warn", "no", "info"


def tag(kind, text):
    return f'<span class="tag {kind}">{text}</span>'


def mdl(logo, name):
    return f'<span class="mdl">{brand(logo) if logo else ""}<span>{name}</span></span>'


def llms(n):
    rows = [
        ("qwen-color", "<b>Qwen3.5-4B (ours)</b>", "Alibaba · Mar 2026", "2.74 GB", tag(OK, "Apache 2.0"), tag(OK, "Both"), "MMLU-Pro 79.1 · IFEval 89.8", tag(OK, "Yes")),
        ("qwen-color", "Qwen3.5-2B", "Alibaba · Mar 2026", "1.28 GB", tag(OK, "Apache 2.0"), tag(OK, "Both"), "MMLU-Pro 66.5 · IFEval 78.6", tag(OK, "Yes · light")),
        ("gemma-color", "Gemma 4 E2B", "Google · Apr 2026", "3.11 GB", tag(OK, "Apache 2.0"), tag(WARN, "Not listed"), "MMLU-Pro 60.0 · hears audio", tag(OK, "Yes")),
        ("gemma-color", "Gemma 4 E4B", "Google · Apr 2026", "4.98 GB", tag(OK, "Apache 2.0"), tag(WARN, "Not listed"), "MMLU-Pro 69.4 · GPQA 58.6", tag(WARN, "Tight")),
        ("ibm", "Granite 4.2 3B", "IBM · Aug 2026", "2.2 GB", tag(OK, "Apache 2.0"), tag(NO, "No"), "MMLU-Pro 67.8 · IFBench 74.3", tag(OK, "Yes")),
        ("ibm", "Granite 4.2 8B", "IBM · Aug 2026", "5.3 GB", tag(OK, "Apache 2.0"), tag(NO, "No"), "MMLU-Pro 74.0 · IFBench 79.3", tag(WARN, "Tight")),
        ("mistral-color", "Ministral 3 3B", "Mistral · Dec 2025", "3.0 GB", tag(OK, "Apache 2.0"), tag(WARN, "Not listed"), "40+ languages · vision", tag(OK, "Yes")),
        ("microsoft-color", "Phi-4-mini", "Microsoft · Feb 2025", "2.49 GB", tag(OK, "MIT"), tag(NO, "No"), "MMLU-Pro 52.8 · GSM8K 88.6", tag(OK, "Yes")),
        ("huggingface-color", "SmolLM3-3B", "Hugging Face · 2025", "1.92 GB", tag(OK, "Apache 2.0"), tag(NO, "No"), "Fully open recipe", tag(OK, "Yes")),
        ("liquid", "LFM3-1.7B", "Liquid AI · Oct 2026", "1.05 GB", tag(WARN, "Under $10M revenue"), tag(NO, "No"), "IFEval 96.7 · GPQA 63.4", tag(OK, "Yes")),
        ("meta-color", "Llama 3.2 3B", "Meta · 2024", "2.0 GB", tag(WARN, "Llama licence"), tag(NO, "No"), "MMLU 63.4 · superseded", tag(WARN, "Not advised")),
        ("qwen-color", "Qwen3.5-9B", "Alibaba · Mar 2026", "6.6 GB", tag(OK, "Apache 2.0"), tag(OK, "Both"), "MMLU-Pro 82.5 · IFEval 91.5", tag(NO, "16 GB laptops")),
        ("openai", "gpt-oss-20b", "OpenAI · Aug 2025", "~16 GB RAM", tag(OK, "Apache 2.0"), tag(INFO, "—"), "Strong, but too big", tag(NO, "No")),
    ]
    table = ('<table class="t"><tr><th>Model</th><th>Maker · released</th><th class="n">4-bit size</th><th>Licence</th>'
             '<th>Sinhala / Tamil</th><th>Headline scores</th><th>8 GB laptop</th></tr>' +
             "".join(f'<tr><td>{mdl(a, b)}</td><td>{c}</td><td class="n">{d}</td><td>{e}</td><td>{f}</td><td>{g}</td><td>{h}</td></tr>'
                     for a, b, c, d, e, f, g, h in rows) + "</table>")
    chart = bars("MMLU-Pro, maker-reported (knowledge and reasoning across 14 subjects)", [
        ("Qwen3.5-4B (ours)", 79.1, RED, "qwen-color", True),
        ("Granite 4.2 8B", 74.0, BLUE, "ibm", False),
        ("GPT-4o · cloud 2024 (reference)", 74.0, NAVY, "openai", False),
        ("Gemma 4 E4B", 69.4, BLUE, "gemma-color", False),
        ("Granite 4.2 3B", 67.8, BLUE, "ibm", False),
        ("Qwen3.5-2B", 66.5, "#F08A73", "qwen-color", False),
        ("Gemma 4 E2B", 60.0, BLUE, "gemma-color", False),
        ("Phi-4-mini", 52.8, "#9AA6C4", "microsoft-color", False)], 100, "", name_w="50mm", fmt="{:.1f}",
        note="GPT-4o from Meta's Llama 3 paper (same benchmark, different test set-up). Qwen3.5 scores in its default thinking mode.")
    body = f"""
{banner("Free language models that fit a laptop: the 2026 field")}
<p class="lead">These are the strongest open-weight language models a business can run for free on its own laptops. We
compared them on quality, size, licence and language support. <span class="hl">Qwen3.5-4B leads its class</span> on
quality, is free for commercial use, and is one of the few to support <b>Sinhala and Tamil</b>.</p>
{table}
<div class="row" style="align-items:flex-start"><div class="col" style="flex:1.3">{chart}</div>
<div class="col" style="flex:.7;gap:2.6mm">
  {chk("Why Qwen3.5-4B:", "best scores below 5 GB, Apache 2.0, 201 languages and vision built in.")}
  {chk("8 GB fallback:", "Qwen3.5-2B, the same family at half the size, for laptops already running heavy apps.")}
  {chk("Licence traps:", "LFM's revenue cap and Llama's terms rule them out for many buyers. We only ship permissively licensed models.", RED)}
</div></div>
<p class="src">Sources: Hugging Face model cards (Qwen/Qwen3.5-4B, -2B, -9B; google Gemma 4; ibm-granite/granite-4.2-3b; mistralai
Ministral-3; microsoft/Phi-4-mini-instruct; HuggingFaceTB/SmolLM3-3B; LiquidAI/LFM3-1.7B; meta-llama 3.2; openai/gpt-oss-20b);
GGUF/Ollama file sizes from Unsloth, ggml-org and ollama.com. Sinhala and Tamil: Qwen3.5 launch blog language table. "Not
listed" means the maker does not name the language; it may still partly work.</p>
"""
    return page("The Model Catalog · Language", body, n)


def catalog2(n):
    def mini(title, ic, rows, heads):
        cols = '<colgroup><col style="width:38%"><col style="width:21%"><col style="width:13%"><col style="width:28%"></colgroup>'
        th = "<tr>" + "".join(f"<th>{h}</th>" for h in heads) + "</tr>"
        tr = "".join(f'<tr><td>{m}<div style="font-size:6.5pt;color:{MUTED}">{sz}</div></td><td>{lic}</td><td>{st}</td><td>{note}</td></tr>'
                     for m, sz, lic, st, note in rows)
        disc = icon(ic).replace("<svg ", '<svg style="width:4.4mm;height:4.4mm" ')
        return (f'<div class="col" style="gap:1.6mm"><div class="row" style="align-items:center;gap:2mm">'
                f'<div style="width:8mm;height:8mm;border-radius:50%;background:{NAVY};display:flex;'
                f'align-items:center;justify-content:center;flex:none">{disc}</div>'
                f'<div class="sub navy">{title}</div></div>'
                f'<table class="t mini" style="font-size:7pt;table-layout:fixed">{cols}{th}{tr}</table></div>')
    H = ["Model · size", "Licence", "Si/Ta", "Strength"]
    stt = mini("Speech to text", "audio-lines", [
        [mdl("openai", "<b>Whisper small (ours)</b>"), "0.19–0.49 GB", tag(OK, "MIT"), tag(OK, "Both"), "99 languages; Si/Ta fine-tunes"],
        [mdl("openai", "Whisper large-v3-turbo"), "0.57 GB", tag(OK, "MIT"), tag(OK, "Both"), "WER 8.75 (Open ASR)"],
        [mdl(None, "Cohere Transcribe 2.0 Nano"), "0.91 GB", tag(OK, "Apache"), tag(NO, "No"), "WER 5.77, rank 5 of all"],
        [mdl("nvidia-color", "Parakeet TDT 0.6B v3"), "0.65 GB", tag(INFO, "CC-BY"), tag(NO, "No"), "WER 7.04, very fast"],
        [mdl("meta-color", "Omnilingual ASR 300M"), "≈2 GB", tag(OK, "Apache"), tag(OK, "Both"), "1,600+ languages"]], H)
    tts = mini("Text to speech", "volume-2", [
        [mdl(None, "Kokoro-82M"), "80–300 MB", tag(OK, "Apache"), tag(NO, "No"), "Natural English, 54 voices"],
        [mdl(None, "Kitten TTS 2 Mini"), "48–83 MB", tag(OK, "Apache"), tag(NO, "No"), "Tiny; 16 languages"],
        [mdl(None, "Piper Sinhala / Tamil voices"), "77 MB each", tag(WARN, "GPL engine"), tag(OK, "Both"), "Only Si/Ta voices"]], H)
    emb = mini("Search your own files", "file-search", [
        [mdl("microsoft-color", "Harrier-OSS-v1 0.6B / 270M"), "small", tag(OK, "MIT"), tag(OK, "Both"), "MTEB multilingual 69.0 / 66.5"],
        [mdl("gemma-color", "EmbeddingGemma 2"), "≈0.2 GB", tag(OK, "Apache"), tag(WARN, "—"), "Text, image, audio"],
        [mdl("qwen-color", "Qwen3-Embedding-0.6B"), "0.64 GB", tag(OK, "Apache"), tag(INFO, "100+"), "MMTEB 64.3"]], H)
    ocr = mini("Read documents and screens", "scan-text", [
        [mdl("qwen-color", "Qwen3.5-4B vision add-on"), "+0.67 GB to our model", tag(OK, "Apache"), tag(OK, "Both"), "OCRBench 85.0"],
        [mdl(None, "PaddleOCR-VL-1.8"), "0.9B", tag(OK, "Apache"), tag(NO, "No"), "OmniDocBench 97.4, top"],
        [mdl("ibm", "Granite Docling 500M"), "0.54B", tag(OK, "Apache"), tag(NO, "No"), "PDF → structured text"],
        [mdl(None, "Tesseract"), "6–8 MB", tag(OK, "Apache"), tag(OK, "Both"), "Sinhala/Tamil fallback"]], H)
    tr = mini("Translate", "languages", [
        [mdl("qwen-color", "<b>Qwen3.5-4B (ours)</b>"), "built in", tag(OK, "Apache"), tag(OK, "Both"), "WMT24++ 66.6"],
        [mdl("google-color", "MADLAD-400-3B"), "≈2 GB at 4-bit (est.)", tag(OK, "Apache"), tag(OK, "Both"), "419 languages"],
        [mdl("gemma-color", "TranslateGemma-4B"), "2.49 GB", tag(WARN, "Restricted"), tag(OK, "Both"), "COMET 81.6"],
        [mdl("meta-color", "NLLB-200 600M"), "2.46 GB", tag(NO, "Non-comm."), tag(OK, "Both"), "Not for products"]], H)
    wake = mini("Wake word and speakers", "mic", [
        [mdl(None, "sherpa-onnx keyword spotting"), "≈3M params", tag(OK, "Apache"), tag(INFO, "Any"), "New wake word, no retraining"],
        [mdl(None, "openWakeWord"), "tiny", tag(WARN, "NC models"), tag(INFO, "En"), "Train your own word"],
        [mdl(None, "<b>WeSpeaker ResNet34 (ours)</b>"), "6.6M params", tag(OK, "CC-BY"), tag(INFO, "Any"), "Voiceprints, EER 0.87%"],
        [mdl(None, "pyannote community-1"), "small", tag(OK, "CC-BY"), tag(INFO, "Any"), "Who spoke when, DER 11.2"]], H)
    body = f"""
{banner("Beyond text: free models for speech, voice, search, documents and translation")}
<style>table.mini th {{ padding: 1.1mm 1.6mm; white-space: nowrap; }} table.mini td {{ padding: .8mm 1.6mm; line-height: 1.25; }}</style>
<p class="lead">Each of these runs offline on a laptop, most in <b>under 1 GB</b>. Our product already uses the three marked <b>(ours)</b>.</p>
<div class="grid2" style="gap:3mm 6mm">{stt}{tts}{emb}{ocr}{tr}{wake}</div>
<div class="card"><div class="sub red" style="margin-bottom:1.2mm">Licence watch-list: free to download is not always free to sell</div>
<p class="small" style="color:{INK}">Non-commercial: NLLB-200, SeamlessM4T, openWakeWord's bundled models. Revenue caps: LFM
(US$10M). Use restrictions passed to users: TranslateGemma, EmbeddingGemma v1. Copyleft: Piper engine (GPL-3.0). Every model we
ship is checked against its licence first.</p></div>
<p class="src">Sources: Hugging Face Open ASR Leaderboard (v1.18.1, Dec 2026, English average WER); model cards for each model;
OmniDocBench v1.6 leaderboard; MTEB scores from model cards; k2-fsa sherpa-onnx docs; openWakeWord, Piper voices, Tesseract
tessdata repositories. Si / Ta = Sinhala and Tamil support named by the maker; — = not named.</p>
"""
    return page("The Model Catalog · Speech, Search &amp; More", body, n)


def usecases(n):
    B, X, R = tag(OK, "Built"), tag(INFO, "Next"), tag(OK, "Model ready")
    q = mdl("qwen-color", "Qwen3.5-4B")
    rows = [
        ("Meeting transcripts &amp; minutes", "80% of workers want AI meeting summaries (Microsoft); 40% of chatbot users summarise meetings or documents (Pew)", mdl("openai", "Whisper") + " + " + q, "—", B),
        ("Email drafting &amp; replies", "Sales reps expect 36% less email-drafting time (Salesforce); 52% of estate agents use AI for emails (NAR)", q + " (+ Whisper by voice)", "—", X),
        ("Editing &amp; rewriting", "52% of workers who use chatbots edit their writing with them (Pew)", q, "—", R),
        ("First drafts of reports &amp; memos", "47% draft with AI (Pew); drafting saves 24 min a day (UK government)", q, "—", R),
        ("Document summaries", "72% of legal AI users; 39% of physicians summarise research (AMA)", q, "—", R),
        ("Ask your own files", "62% spend too long searching (Microsoft); knowledge search is the top finance use, 49% (Gartner)", mdl("microsoft-color", "Harrier-OSS") + " + " + q, "≈0.3–0.6 GB", X),
        ("Translation", "18% of physicians translate with AI (AMA)", q + " (201 languages)", "—", tag(OK, "Built · lines")),
        ("Invoice &amp; form extraction", "37% of finance teams automate payables (Gartner)", q + " vision / PaddleOCR-VL", "+0.67 GB", R),
        ("Email &amp; ticket triage", "30% of service cases are already handled by AI (Salesforce)", mdl("qwen-color", "Qwen3.5-2B or 4B"), "—", R),
        ("Contract &amp; document review", "Document review: 74% of legal AI users (Thomson Reuters)", q + " + checklist", "—", R),
        ("Support replies &amp; case summaries", "About 4 hours a week freed per support agent (Salesforce)", q, "—", R),
        ("Clinical visit notes", "28–30% of physicians use AI for notes and charts (AMA)", mdl("openai", "Whisper") + " + " + q, "—", R),
        ("Customer &amp; patient message replies", "19% of physicians draft portal replies with AI (AMA)", q, "—", R),
        ("Job descriptions &amp; postings", "66% of HR teams using AI write job descriptions with it (SHRM)", q, "—", R),
        ("CV screening summaries", "44% of HR teams (SHRM); a person makes the decision", q, "—", R),
        ("Marketing &amp; listing copy", "75% of agents write listings with AI (NAR); 76% of marketers (Salesforce)", q, "—", R),
        ("Lesson &amp; training material", "37% of teachers prepare lessons with AI (Gallup)", q, "—", R),
        ("Presentation outlines", "Saves 19 minutes a day (UK government Copilot trial)", q, "—", R),
        ("Brainstorming", "35% of workers who use chatbots (Pew)", q, "—", R),
        ("Spreadsheet formulas, SQL, scripts", "27% analyse data or write code with AI (Pew)", q + " / " + mdl("ibm", "Granite 4.2 3B"), "— / 2.2 GB", R),
    ]
    table = ('<table class="t" style="font-size:7.3pt;table-layout:fixed"><colgroup><col style="width:4%"><col style="width:20%">'
             '<col style="width:39%"><col style="width:22%"><col style="width:7%"><col style="width:8%"></colgroup>'
             '<tr><th>#</th><th>Use case</th><th>How common it is</th><th>Local model</th><th>Extra</th><th>Status</th></tr>' +
             "".join(f'<tr><td><b>{i}</b></td><td><b>{a}</b></td><td>{b}</td><td>{c}</td><td>{d}</td><td>{e}</td></tr>'
                     for i, (a, b, c, d, e) in enumerate(rows, 1)) + "</table>")
    tiles = "".join([stat("18 of 20", "run on the models <b>already installed</b> with our assistant.", "red"),
                     stat("2", "need one small extra download, under 1 GB each.", "blue"),
                     stat("0", "require a cloud service or a per-seat AI subscription.", "")])
    body = f"""
{banner("The 20 most common business AI tasks, done on the laptop")}
<div class="grid3">{tiles}</div>
<style>.uc table.t td {{ padding: .95mm 1.6mm; line-height: 1.28; }} .uc .tag {{ white-space: normal; }}</style>
<div class="uc">{table}</div>
<p class="small"><b>Built</b> = in the product today. <b>Next</b> = on our roadmap (see next pages). <b>Model ready</b> = the
model is already installed and can do the task; it needs its own screen in the app. Evidence: Microsoft Work Trend Index
2023; Pew (Feb 2025); Salesforce State of Sales 2026 and State of Service 2025; NAR 2026; UK GDS Copilot experiment (2025);
Thomson Reuters (2025); AMA (2026); Gartner (2025); SHRM (2025); Gallup–Walton (2025).</p>
"""
    return page("20 Everyday Tasks, Done Locally", body, n)


def stackbar(label, sub, segs, total=8.0, shown=None):
    used = sum(v for _, v, _ in segs)
    parts = "".join(f'<div style="width:{100 * v / total:.2f}%;background:{c}">{t if v / total > .07 else ""}</div>'
                    for t, v, c in segs)
    free = total - used
    return (f'<div style="display:grid;grid-template-columns:52mm 1fr 15mm;gap:2.4mm;align-items:center">'
            f'<div><div style="font-weight:700;color:{NAVY};font-size:8.4pt">{label}</div><div class="small">{sub}</div></div>'
            f'<div class="stack" style="background:repeating-linear-gradient(135deg,#EEF1F8 0 2mm,#F7F8FC 2mm 4mm);'
            f'border:.6pt solid {LINE}">{parts}<div style="flex:1;color:{MUTED};font-weight:400">'
            f'{free:.1f} GB free for Windows &amp; apps</div></div>'
            f'<div style="font-weight:900;color:{NAVY};font-size:10pt;text-align:right">{shown or f"{used:.1f} GB"}</div></div>')


def memory(n):
    L2 = "#F08A73"
    rows = "".join([
        stackbar("App open, no meeting", "measured", [("", 0.16, MUTED)], shown="160 MB"),
        stackbar("Live meeting today", "measured · Qwen3.5-4B + Whisper", [("Notes model 3.7 GB", 3.7, RED), ("Speech", 0.45, BLUE)], shown="4.1 GB"),
        stackbar("Live meeting, 8 GB profile", "estimate · Qwen3.5-2B + Whisper", [("Notes model ≈2.6 GB", 2.6, L2), ("Speech", 0.45, BLUE)]),
        stackbar("Email by voice", "estimate · wake word + Whisper + Qwen", [("Notes model 3.7 GB", 3.7, RED), ("Speech", 0.45, BLUE), ("", 0.02, NAVY)]),
        stackbar("Search past meetings", "estimate · embeddings + Qwen", [("Notes model 3.7 GB", 3.7, RED), ("Search", 0.35, SKY)]),
        stackbar("Read a scanned document", "estimate · Qwen + vision add-on", [("Notes model 3.7 GB", 3.7, RED), ("Vision", 0.67, NAVY)]),
    ])
    principles = "".join([
        chk("Loaded on demand.", "A model starts only when a task needs it; nothing sits in memory all day."),
        chk("Released after 60 seconds.", "When the meeting or task ends, the memory goes straight back to Windows."),
        chk("One heavy model at a time.", "Every scenario above shares the same notes model instead of loading a second large one."),
        chk("Short memory window.", "We cap the model's working context, which otherwise grows to gigabytes on long inputs."),
        chk("A lighter profile for 8 GB.", "Qwen3.5-2B (1.28 GB file) can replace the 4B on machines that are already busy."),
        chk("Crash-proof clean-up.", "Windows itself closes the AI engines if the app ever stops, so memory is never left locked."),
    ])
    body = f"""
{banner("Built for 8 GB: how the models share a laptop's memory")}
<p class="lead">Most office laptops have 8 GB of memory, and Windows, the meeting app and a browser need their share.
Our rule is simple: <b>AI takes memory only while it works, and gives it back straight after</b>. The bars show an 8 GB
laptop; the striped part stays free.</p>
<div class="chart" style="gap:3mm">{rows}</div>
<div class="legend"><span><i style="background:{RED}"></i>Qwen3.5-4B notes model</span><span><i style="background:{L2}"></i>Qwen3.5-2B (8 GB profile)</span>
<span><i style="background:{BLUE}"></i>Whisper speech</span><span><i style="background:{SKY}"></i>Search embeddings</span>
<span><i style="background:{NAVY}"></i>Vision add-on / wake word</span></div>
<div class="sub">How we keep it light</div>
<div class="grid2">{principles}</div>
<div class="card"><p class="small" style="color:{INK}"><b>How the estimates were made.</b> Measured rows come from our test laptop.
Estimates use a published rule of thumb, parameters × 0.55 bytes + 1.5 GB of working memory, which predicts 3.7 GB for the
4B model: exactly what we measured. Add-on sizes are the files' download sizes. Long documents need more working memory
than short meetings; the app keeps that window small on 8 GB machines.</p></div>
<p class="src">Sources: our measurements (i7-1165G7, 16 GB, NVIDIA T500); rule of thumb from modelgrep.com (8 GB RAM guide);
file sizes from Unsloth (Qwen3.5-4B vision add-on 0.67 GB), Qwen3.5-2B download (1.28 GB) and k2-fsa sherpa-onnx (keyword
spotter, ≈3M parameters).</p>
"""
    return page("Designed for 8 GB Laptops", body, n)


def product(n):
    today = "".join([
        ico("audio-lines", "Live transcript", "Every speaker, seconds behind", "blue-bg"),
        ico("notebook-pen", "Running notes", "Refreshed about every 75 s", "red-bg"),
        ico("file-text", "Final summary", "Decisions and key points", "navy-bg"),
        ico("list-checks", "To-dos", "With owners and deadlines", "blue-bg"),
        ico("users", "Who said what", "Voiceprints tell speakers apart", "red-bg"),
        ico("volume-2", "Click to replay", "Hear any line again", "navy-bg"),
        ico("languages", "Three languages", "English, Sinhala, Tamil", "blue-bg"),
        ico("lock", "No bot, no cloud", "Listens to the laptop's own sound", "red-bg"),
    ])
    nxt = [
        ("Who-does-what lists", "After the meeting, one card per person with their tasks and deadlines, and Copy, Email and WhatsApp buttons to send each person their own list.", "Qwen3.5-4B · nothing extra"),
        ("Email by voice", "“Hey [name], draft me an email…”: speak freely; a clean draft opens in Gmail or Outlook with subject and body filled in, ready to send.", "Wake word (≈3M params) + Whisper + Qwen"),
        ("Ask your meetings", "“What did we decide about the lease?” answered from every past meeting, in English, Sinhala or Tamil.", "Harrier-OSS embeddings · MIT"),
        ("Read documents &amp; screens", "Pull figures from invoices, forms and screenshots into notes or spreadsheets.", "Qwen vision add-on · +0.67 GB"),
        ("Invites &amp; formal minutes", "Deadlines become calendar invites; minutes export to Word or PDF on the company letterhead.", "No AI model needed"),
        ("Industry editions", "Templates, word lists and output formats for finance, legal, healthcare, sales and HR.", "Same engine, new templates"),
    ]
    cards = "".join(f'<div class="card" style="display:flex;flex-direction:column;gap:1.2mm"><div class="sub">{a}</div>'
                    f'<div style="font-size:8.2pt;line-height:1.4">{b}</div>'
                    f'<div style="margin-top:auto"><span class="tag info">{c}</span></div></div>' for a, b, c in nxt)
    body = f"""
{banner("What our meeting assistant does today")}
<div class="icons" style="grid-template-columns:repeat(4,1fr);gap:4.5mm 3mm">{today}</div>
{banner("Next: features our clients asked for")}
<div class="grid3" style="gap:3.4mm">{cards}</div>
<div class="sub red">Proof of privacy, not just a promise (planned)</div>
<div class="grid2">
  {chk("Locked off the internet.", "After the one-time model download, the installer will add Windows Firewall rules so the AI engines cannot reach the internet at all.", RED)}
  {chk("Independently tested.", "A third-party penetration test and network audit will confirm there are no back channels and that no other files are read.", RED)}
  {chk("Open-source foundations.", "The engines (llama.cpp, whisper.cpp) and the models are open, so anyone can inspect what runs.")}
  {chk("One-click install.", "A single installer will set up the app, engines and models: no terminal and no technical steps for staff.")}
</div>
"""
    return page("Our Product: Today and Next", body, n)


def conclusion(n):
    reasons = "".join([
        ico("chart-column", "Strong enough", "Beats 2024's cloud flagships on expert questions (77% vs 54% for GPT-4o) and following instructions.", "red-bg"),
        ico("hard-drive", "Compression costs little", "4-bit keeps 97–100% of quality on everyday tasks while cutting the size by two-thirds.", "blue-bg"),
        ico("square-check", "Proven in testing", "In our test meetings: live transcripts, every to-do with its owner and deadline, final notes in about four minutes.", "navy-bg"),
        ico("shield-check", "Private by design", "Nothing leaves the laptop: no uploads, no vendor retention, no training on your data.", "red-bg"),
        ico("wallet", "No per-seat AI fees", "About $24,000 a year saved for a 50-person team, compared with cloud chat plus note-taker seats.", "blue-bg"),
        ico("laptop", "Fits 8 GB", "4.1 GB at the peak of a meeting, 160 MB at rest, and a lighter profile for busy machines.", "navy-bg"),
    ])
    body = f"""
{banner("Conclusion: more than enough for the job")}
<div class="quote" style="font-size:13.5pt;padding:6mm 10mm">Frontier cloud models win at research-grade problems. But
recording meetings, writing notes, assigning tasks and drafting emails are <b>not research-grade problems</b>. For this work, a
compressed open-source model on the laptop is <b>more than enough</b>, and it is <b>private, free per seat and always
available</b>.</div>
<div class="icons" style="grid-template-columns:repeat(3,1fr);gap:6mm 6mm">{reasons}</div>
<div class="card navy"><div class="row" style="align-items:center;gap:6mm">
  <div style="flex:1"><div class="sub" style="color:#AFC0FF">Where the cloud still leads</div>
  <div style="font-size:8.6pt;line-height:1.5;margin-top:1mm">On Humanity's Last Exam, the hardest public test, today's
  best cloud model scores 74% against 10% for our 4B model. That gap matters for scientific research, not for meeting notes,
  emails or task lists. And because we use more than one model, each job gets the right specialist: Whisper for speech,
  Qwen for writing, small search and vision models when needed.</div></div>
</div></div>
{banner("Recommended next step")}
<div class="grid3">
  {chk("Pilot:", "install on a few of your team's laptops for two weeks and use it in real meetings.")}
  {chk("Measure:", "notes accuracy against the transcript, speed, and memory use on your own hardware.")}
  {chk("Decide:", "pick the edition, languages and features to roll out first.")}
</div>
<div style="margin-top:auto;display:flex;align-items:center;justify-content:space-between;border-top:1.1pt solid {BLUE};padding-top:3mm">
  <img src="assets/leadsgen-logo.png" alt="LeadsGen" style="height:6.5mm">
  <div style="text-align:right;font-size:8.4pt;color:{MUTED}">Private AI that runs on your laptop<br><b>www.leadsgen.tech</b></div>
</div>
"""
    return page("Conclusion", body, n)


def sources(n):
    groups = [
        ("Qwen3.5 and quantization", ["qwen.ai/blog?id=qwen3.5 (16 Feb 2026)", "huggingface.co/Qwen/Qwen3.5-4B · -2B · -9B · -397B-A17B",
          "huggingface.co/unsloth/Qwen3.5-4B-GGUF (file sizes)", "huggingface.co/RedHatAI/Qwen3.5-4B-quantized.w4a16",
          "huggingface.co/Qwen/Qwen2-7B-Instruct-GGUF (perplexity)", "arxiv.org/abs/2505.02214 (Qwen3 quantization study)",
          "blog.salad.com Qwen3.5 small-model benchmarks (Mar 2026)", "artificialanalysis.ai/articles/qwen3-5-small-models"]),
        ("Cloud model comparisons", ["artificialanalysis.ai model pages: Qwen3.5 4B, GPT-4o, GPT-4o mini, Claude 3.5 Sonnet, Gemma 4 E4B, Phi-4-mini, Llama 3.2 3B, Claude 5.x, GPT-6, Grok 4.7, DeepSeek V4",
          "epoch.ai/benchmarks/eci (Epoch Capabilities Index, Dec 2026)", "arxiv.org/abs/2407.21783 (Llama 3 paper, GPT-4o scores)",
          "Anthropic, OpenAI and Google launch posts (Nov 2026)", "vals.ai benchmark archive"]),
        ("Pricing and privacy", ["openai.com/business/chatgpt-pricing · claude.com/pricing · workspace.google.com/pricing",
          "microsoft.com Microsoft 365 Copilot pricing · otter.ai · fireflies.ai · fathom.ai · read.ai · granola.ai",
          "Cisco Data Privacy Benchmark 2024, 2025, 2026", "IBM Cost of a Data Breach 2025 and 2026",
          "Fortune, 2 and 19 May 2023 (Samsung, banks)", "privacy.claude.com · support.google.com/gemini · help.openai.com"]),
        ("Business use of AI", ["Pew Research Center, Feb 2025", "Microsoft Work Trend Index 2023, 2024, 2026", "Stanford HAI AI Index 2025, 2026",
          "OpenAI State of Enterprise AI (Dec 2025)", "Deloitte State of Gen AI (2024) and State of AI in the Enterprise (2026)",
          "McKinsey State of AI (2025, 2026)", "Salesforce State of Sales 2026, State of Service 2025", "Thomson Reuters (2025) · AMA (2026) · SHRM (2025) · NAR (2026) · Gallup–Walton (2025)",
          "UK GDS Copilot experiment (2025) · Gartner finance survey (2025) · EIOPA via DLA Piper (2026)", "HHS HIPAA cloud FAQ · FINRA Notice 24-09"]),
        ("Model catalog", ["Hugging Face Open ASR Leaderboard v1.18.1 (Dec 2026)", "Model cards: Gemma 4, Granite 4.2, Ministral 3, Phi-4-mini, SmolLM3, LFM3, Llama 3.2, gpt-oss",
          "Model cards: Cohere Transcribe 2.0 Nano, Parakeet TDT v3, Whisper, Omnilingual ASR, Kokoro, Kitten TTS 2, Piper voices",
          "Model cards: Harrier-OSS-v1, EmbeddingGemma 2, Qwen3-Embedding, PaddleOCR-VL-1.8, Granite Docling, MADLAD-400, TranslateGemma, NLLB-200",
          "OmniDocBench v1.6 leaderboard · k2-fsa sherpa-onnx · openWakeWord · WeSpeaker · pyannote"]),
        ("Our own measurements", ["Test laptop: Intel Core i7-1165G7, 16 GB RAM, NVIDIA T500 4 GB, Windows 11",
          "Speech: FLEURS (English, Tamil) and OpenSLR 30 (Sinhala) public test sets", "Notes: end-to-end test meetings with synthetic voices, Dec 2026",
          "Engines: llama.cpp b12927 (Vulkan), whisper.cpp b5907"]),
    ]
    cols = "".join(f'<div class="col" style="gap:1.2mm"><div class="sub">{t}</div><ul class="dots" style="font-size:7.6pt;gap:.9mm">'
                   + "".join(f"<li>{x}</li>" for x in items) + "</ul></div>" for t, items in groups)
    body = f"""
{banner("Sources and method")}
<p class="lead" style="font-size:9.4pt">All figures were checked against the sources below in December 2026. Benchmarks are the
model makers' own unless an independent lab is named. Estimates are marked as such. Small differences between labs come from
different test settings, so we compare like with like wherever possible.</p>
<div class="grid2" style="gap:5mm 8mm">{cols}</div>
<div class="card"><p class="small" style="color:{INK}"><b>A note on names.</b> Benchmark names: MMLU-Pro (knowledge across 14
subjects), GPQA Diamond (expert science questions), IFEval / IFBench (following instructions), Humanity's Last Exam (the
hardest public test), WER (word error rate in speech recognition, lower is better), OCRBench (reading text in images). Product
and company names belong to their owners and are used only to identify the models compared.</p></div>
"""
    return page("Sources", body, n)


def pages():
    return [cover(), glance(2), family(3), quant(4), measured(5), versus(6), cost(7), business(8), industries(9), llms(10),
            catalog2(11), usecases(12), memory(13), product(14), conclusion(15), sources(16)]
