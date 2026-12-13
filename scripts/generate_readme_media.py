"""Generate CueDesk animated README header/footer SVGs and Teams/Google Meet demo video (MP4 + GIF)."""

from pathlib import Path
import numpy as np
import cv2
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
README_ASSETS = ROOT / "assets" / "readme"
DEMO_ASSETS = ROOT / "assets" / "demo"
BRANDING = ROOT / "assets" / "branding"

README_ASSETS.mkdir(parents=True, exist_ok=True)
DEMO_ASSETS.mkdir(parents=True, exist_ok=True)


def load_font(size: int, bold: bool = False):
    candidates = (
        ["C:/Windows/Fonts/segoeuib.ttf", "C:/Windows/Fonts/arialbd.ttf"]
        if bold
        else ["C:/Windows/Fonts/segoeui.ttf", "C:/Windows/Fonts/arial.ttf"]
    )
    for path in candidates:
        if Path(path).exists():
            return ImageFont.truetype(path, size)
    return ImageFont.load_default()


def generate_header_svg():
    svg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 300" width="1200" height="300">
  <defs>
    <linearGradient id="hdrBg" x1="0%" y1="0%" x2="100%" y2="100%">
      <stop offset="0%" stop-color="#0B111E"/>
      <stop offset="55%" stop-color="#101827"/>
      <stop offset="100%" stop-color="#171C25"/>
    </linearGradient>
    <linearGradient id="blueAccent" x1="0%" y1="0%" x2="100%" y2="0%">
      <stop offset="0%" stop-color="#3987FF"/>
      <stop offset="100%" stop-color="#38BDF8"/>
    </linearGradient>
    <linearGradient id="iconCard" x1="0%" y1="0%" x2="0%" y2="100%">
      <stop offset="0%" stop-color="#1C212B"/>
      <stop offset="100%" stop-color="#12151C"/>
    </linearGradient>
    <radialGradient id="ambientGlow" cx="22%" cy="50%" r="42%">
      <stop offset="0%" stop-color="#3987FF" stop-opacity="0.24"/>
      <stop offset="100%" stop-color="#3987FF" stop-opacity="0"/>
    </radialGradient>
    <style>
      .pulse-glow { animation: pulseGlow 3.2s ease-in-out infinite; }
      .cue-slide { animation: cueSlide 2.6s ease-in-out infinite; }
      .dot-blink { animation: dotBlink 2.0s ease-in-out infinite; }
      .wave-bar { animation: waveFlow 4s linear infinite; }
      @keyframes pulseGlow {
        0%, 100% { opacity: 0.72; }
        50% { opacity: 1.0; }
      }
      @keyframes cueSlide {
        0%, 100% { transform: translateX(0px); }
        50% { transform: translateX(4px); }
      }
      @keyframes dotBlink {
        0%, 100% { opacity: 1; }
        50% { opacity: 0.35; }
      }
      @keyframes waveFlow {
        0% { stroke-dashoffset: 0; }
        100% { stroke-dashoffset: -120; }
      }
    </style>
  </defs>

  <!-- Main Banner Card -->
  <rect x="6" y="6" width="1188" height="288" rx="22" fill="url(#hdrBg)" stroke="#243045" stroke-width="2"/>
  <rect x="6" y="6" width="1188" height="288" rx="22" fill="url(#ambientGlow)"/>

  <!-- Subtle Animated Accent Wave Line -->
  <path d="M 40 256 Q 300 232 600 256 T 1160 256" fill="none" stroke="url(#blueAccent)" stroke-width="2" stroke-opacity="0.35" stroke-dasharray="18 12" class="wave-bar"/>

  <!-- Official CueDesk Icon Logo in Header -->
  <g transform="translate(68, 52) scale(0.76)">
    <rect x="16" y="16" width="224" height="224" rx="54" fill="url(#iconCard)" stroke="#333D50" stroke-width="5"/>
    <rect x="54" y="60" width="148" height="136" rx="22" fill="#FFFFFF" fill-opacity="0.04" stroke="#FFFFFF" stroke-width="8.5"/>
    <rect x="78" y="92" width="66" height="15" rx="7.5" fill="#64748B"/>
    <g class="cue-slide">
      <polygon points="76,118 93,129.5 76,141" fill="#38BDF8"/>
      <rect x="99" y="120" width="76" height="19" rx="9.5" fill="url(#blueAccent)" class="pulse-glow"/>
    </g>
    <rect x="78" y="153" width="79" height="15" rx="7.5" fill="#CBD5E1"/>
    <rect x="179" y="92" width="7" height="76" rx="3.5" fill="#64748B" fill-opacity="0.4"/>
    <rect x="179" y="113" width="7" height="30" rx="3.5" fill="#38BDF8">
      <animate attributeName="y" values="102;130;102" dur="3.4s" repeatCount="indefinite"/>
    </rect>
  </g>

  <!-- Brand Typography -->
  <text x="292" y="124" font-family="Segoe UI, Inter, Arial, sans-serif" font-size="62" font-weight="800" fill="#FFFFFF" letter-spacing="-1">Cue<tspan fill="#3987FF">Desk</tspan></text>
  <text x="294" y="166" font-family="Segoe UI, Inter, Arial, sans-serif" font-size="24" font-weight="500" fill="#A6B0BF">Your desktop speaking assistant.</text>

  <!-- Feature & Version Pills -->
  <g transform="translate(294, 194)">
    <rect x="0" y="0" width="176" height="34" rx="9" fill="#102D22" stroke="#35C98A" stroke-width="1.2"/>
    <circle cx="18" cy="17" r="5" fill="#35C98A" class="dot-blink"/>
    <text x="32" y="22" font-family="Segoe UI, Arial, sans-serif" font-size="13.5" font-weight="700" fill="#35C98A">Private Screen Mode</text>

    <rect x="190" y="0" width="176" height="34" rx="9" fill="#17243B" stroke="#3987FF" stroke-width="1.2"/>
    <text x="208" y="22" font-family="Segoe UI, Arial, sans-serif" font-size="13.5" font-weight="700" fill="#FFFFFF">V2 Midnight Blue</text>

    <rect x="380" y="0" width="154" height="34" rx="9" fill="#171C25" stroke="#293142" stroke-width="1.2"/>
    <text x="398" y="22" font-family="Segoe UI, Arial, sans-serif" font-size="13.5" font-weight="600" fill="#A6B0BF">V1 Original Kept</text>

    <rect x="548" y="0" width="166" height="34" rx="9" fill="#171C25" stroke="#293142" stroke-width="1.2"/>
    <text x="566" y="22" font-family="Segoe UI, Arial, sans-serif" font-size="13.5" font-weight="600" fill="#A6B0BF">.NET 10 · WPF x64</text>
  </g>
</svg>
"""
    (README_ASSETS / "cuedesk-header.svg").write_text(svg, encoding="utf-8")


def generate_footer_svg():
    svg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 130" width="1200" height="130">
  <defs>
    <linearGradient id="ftrBg" x1="0%" y1="0%" x2="100%" y2="0%">
      <stop offset="0%" stop-color="#0D1422"/>
      <stop offset="50%" stop-color="#101827"/>
      <stop offset="100%" stop-color="#0D1422"/>
    </linearGradient>
    <linearGradient id="ftrLine" x1="0%" y1="0%" x2="100%" y2="0%">
      <stop offset="0%" stop-color="#101827"/>
      <stop offset="50%" stop-color="#3987FF"/>
      <stop offset="100%" stop-color="#101827"/>
    </linearGradient>
    <style>
      .shimmer { animation: shimmerBar 3.6s ease-in-out infinite; }
      @keyframes shimmerBar {
        0%, 100% { opacity: 0.45; }
        50% { opacity: 1.0; }
      }
    </style>
  </defs>
  <rect x="6" y="6" width="1188" height="118" rx="16" fill="url(#ftrBg)" stroke="#243045" stroke-width="1.5"/>
  <rect x="120" y="14" width="960" height="3" rx="1.5" fill="url(#ftrLine)" class="shimmer"/>
  <text x="600" y="58" text-anchor="middle" font-family="Segoe UI, Inter, Arial, sans-serif" font-size="22" font-weight="700" fill="#FFFFFF">Cue<tspan fill="#3987FF">Desk</tspan> — Your desktop speaking assistant.</text>
  <text x="600" y="88" text-anchor="middle" font-family="Segoe UI, Arial, sans-serif" font-size="14" fill="#A6B0BF">100% Local &amp; Private · V1 Original &amp; V2 Midnight Blue · Windows 10 (2004+) &amp; Windows 11</text>
</svg>
"""
    (README_ASSETS / "cuedesk-footer.svg").write_text(svg, encoding="utf-8")


def draw_cuedesk_icon_paste(canvas: Image.Image, icon_rgba: Image.Image, x: int, y: int, size: int):
    ic = icon_rgba.resize((size, size), Image.Resampling.LANCZOS)
    canvas.paste(ic, (x, y), ic)


def draw_rounded_card(draw: ImageDraw.ImageDraw, box, r, fill, outline=None, width=1):
    draw.rounded_rectangle(box, radius=r, fill=fill, outline=outline, width=width)


def render_demo_frames():
    W, H = 1280, 720
    FPS = 24
    TOTAL_SECONDS = 14
    TOTAL_FRAMES = FPS * TOTAL_SECONDS

    icon_rgba = Image.open(BRANDING / "cuedesk-256.png").convert("RGBA")

    f_h1 = load_font(44, bold=True)
    f_h2 = load_font(28, bold=True)
    f_h3 = load_font(20, bold=True)
    f_body = load_font(16, bold=False)
    f_body_b = load_font(16, bold=True)
    f_small = load_font(13, bold=False)
    f_small_b = load_font(13, bold=True)
    f_tp = load_font(22, bold=False)
    f_tp_b = load_font(22, bold=True)

    # Colors
    BG_NAVY = (16, 24, 39)         # #101827
    BG_CHARCOAL = (23, 28, 37)     # #171C25
    BG_DARK = (11, 16, 27)
    BORDER = (38, 50, 72)
    ELECTRIC = (57, 135, 255)      # #3987FF
    CYAN = (56, 189, 248)
    GREEN = (53, 201, 138)         # #35C98A
    WHITE = (255, 255, 255)
    GRAY = (166, 176, 191)         # #A6B0BF
    AMBER = (245, 158, 11)

    mp4_path = DEMO_ASSETS / "cuedesk-teams-meet-demo.mp4"
    gif_path = DEMO_ASSETS / "cuedesk-teams-meet-demo.gif"

    fourcc = cv2.VideoWriter_fourcc(*"mp4v")
    writer = cv2.VideoWriter(str(mp4_path), fourcc, FPS, (W, H))
    gif_frames = []

    script_lines = [
        ("# Yesterday", True),
        ("Completed API authentication refactor and merged PR #418.", False),
        ("# Today", True),
        ("Presenting Q4 telemetry architecture and rollout milestones.", False),
        ("Running live QA benchmarks with the platform team at 2 PM.", False),
        ("# Blockers", True),
        ("Awaiting final security review sign-off for staging.", False),
        ("# Next Steps", True),
        ("Publish CueDesk V2 release notes to engineering channel.", False),
    ]

    for f in range(TOTAL_FRAMES):
        t = f / FPS
        img = Image.new("RGBA", (W, H), BG_NAVY + (255,))
        draw = ImageDraw.Draw(img)

        # Subtle top header bar across demo frames (scenes 2..4)
        if t < 2.2:
            # SCENE 1: Intro Hero
            draw_cuedesk_icon_paste(img, icon_rgba, W // 2 - 58, 150, 116)
            draw = ImageDraw.Draw(img)
            t1 = "CueDesk"
            bb1 = draw.textbbox((0, 0), t1, font=f_h1)
            draw.text(((W - (bb1[2] - bb1[0])) // 2, 288), t1, font=f_h1, fill=WHITE)

            t2 = "Your desktop speaking assistant."
            bb2 = draw.textbbox((0, 0), t2, font=f_h2)
            draw.text(((W - (bb2[2] - bb2[0])) // 2, 350), t2, font=f_h2, fill=ELECTRIC)

            t3 = "How CueDesk keeps your notes private on Microsoft Teams & Google Meet"
            bb3 = draw.textbbox((0, 0), t3, font=f_h3)
            draw.text(((W - (bb3[2] - bb3[0])) // 2, 412), t3, font=f_h3, fill=GRAY)

            # Progress pill
            draw_rounded_card(draw, (W // 2 - 170, 480, W // 2 + 170, 520), 10, (16, 45, 34), outline=GREEN, width=1)
            msg = "WDA_EXCLUDEFROMCAPTURE · Active"
            bb4 = draw.textbbox((0, 0), msg, font=f_body_b)
            draw.text(((W - (bb4[2] - bb4[0])) // 2, 490), msg, font=f_body_b, fill=GREEN)

        elif t < 5.5:
            # SCENE 2: Teleprompter Studio V2 (3-column UI)
            local_t = (t - 2.2) / 3.3
            draw_rounded_card(draw, (18, 16, W - 18, 76), 12, (13, 20, 34), outline=BORDER)
            draw_cuedesk_icon_paste(img, icon_rgba, 34, 28, 36)
            draw = ImageDraw.Draw(img)
            draw.text((80, 26), "Step 1 — Prepare Script & Customize in Teleprompter Studio V2", font=f_h3, fill=WHITE)
            draw.text((80, 50), "Midnight Blue V2 · 3-Column Editor, Live Preview & Appearance Tabs", font=f_small, fill=GRAY)

            # Apply button highlight animation
            btn_col = GREEN if local_t > 0.72 else ELECTRIC
            draw_rounded_card(draw, (W - 230, 28, W - 34, 64), 8, btn_col)
            btn_lbl = "Applied to Teleprompter" if local_t > 0.72 else "Apply to Teleprompter"
            draw.text((W - 214, 37), btn_lbl, font=f_small_b, fill=WHITE)

            # Left: Script Editor
            draw_rounded_card(draw, (18, 92, 390, 624), 12, BG_CHARCOAL, outline=BORDER)
            draw.text((34, 108), "SCRIPT EDITOR", font=f_small_b, fill=ELECTRIC)
            draw_rounded_card(draw, (34, 134, 374, 166), 6, BG_DARK, outline=BORDER)
            draw.text((44, 142), "B   I   U   •   1.   Link   |   + Yesterday  + Today", font=f_small, fill=GRAY)
            y_ed = 184
            for ln, is_h in script_lines[:7]:
                draw.text((36, y_ed), ln[:38], font=f_small_b if is_h else f_small, fill=CYAN if is_h else WHITE)
                y_ed += 28
            draw.text((34, 592), "142 words · Est. 1m 05s · Auto-saved", font=f_small, fill=GREEN)

            # Center: Live Preview
            draw_rounded_card(draw, (404, 92, 910, 624), 12, BG_CHARCOAL, outline=BORDER)
            draw.text((420, 108), "LIVE TELEPROMPTER PREVIEW", font=f_small_b, fill=ELECTRIC)
            draw_rounded_card(draw, (424, 140, 890, 560), 14, (11, 16, 27), outline=ELECTRIC, width=2)
            scroll_px = int(local_t * 95)
            y_pv = 180 - scroll_px
            for idx, (ln, is_h) in enumerate(script_lines):
                if 160 <= y_pv <= 515:
                    if idx == 3:
                        draw_rounded_card(draw, (438, y_pv - 6, 876, y_pv + 30), 6, (25, 45, 80))
                    draw.text((450, y_pv), ln[:36], font=f_body_b if is_h else f_body, fill=CYAN if is_h else WHITE)
                y_pv += 42
            draw.text((426, 578), "Section 2 / 4  ·  42 px/s  ·  135 WPM", font=f_small, fill=GRAY)

            # Right: Appearance 4 Tabs
            draw_rounded_card(draw, (924, 92, W - 18, 624), 12, BG_CHARCOAL, outline=BORDER)
            draw.text((940, 108), "APPEARANCE SETTINGS", font=f_small_b, fill=ELECTRIC)
            draw_rounded_card(draw, (940, 134, W - 34, 166), 7, BG_DARK, outline=BORDER)
            draw.text((948, 142), "Typography | Background | Window | Layout", font=f_small_b, fill=WHITE)
            props = [
                ("Font Family", "Segoe UI Variable"),
                ("Font Size", "28 pt"),
                ("Background", "Transparent (78%)"),
                ("Highlight Color", "#3987FF"),
                ("Paragraph Pause", "650 ms"),
                ("Private Screen", "Auto-Enabled"),
            ]
            py = 190
            for k, v in props:
                draw.text((942, py), k, font=f_small, fill=GRAY)
                draw_rounded_card(draw, (942, py + 20, W - 34, py + 48), 6, BG_DARK, outline=BORDER)
                draw.text((952, py + 26), v, font=f_small_b, fill=WHITE)
                py += 64

            # Bottom Control Bar
            draw_rounded_card(draw, (18, 638, W - 18, 702), 12, (13, 20, 34), outline=BORDER)
            draw.text((38, 661), "Preset: Daily Stand-up", font=f_small_b, fill=WHITE)
            draw.text((470, 661), "Speed: 42 px/s (135 WPM)    [ Start ]  [ Pause ]  [ Restart ]", font=f_small_b, fill=WHITE)
            draw_rounded_card(draw, (W - 265, 650, W - 34, 690), 8, (16, 45, 34), outline=GREEN)
            draw.text((W - 250, 661), "Private Screen Mode: ON", font=f_small_b, fill=GREEN)

        elif t < 9.0:
            # SCENE 3: Live Google Meet / Microsoft Teams Call + Floating Teleprompter
            local_t = (t - 5.5) / 3.5
            # Meeting Window Mockup (Teams / Google Meet)
            draw_rounded_card(draw, (24, 18, W - 24, H - 18), 16, (20, 24, 33), outline=BORDER)
            draw.text((48, 34), "Microsoft Teams / Google Meet — Sprint Review Call (Screen Sharing Active)", font=f_h3, fill=WHITE)
            draw_rounded_card(draw, (W - 280, 30, W - 46, 64), 8, (127, 29, 29), outline=(239, 68, 68))
            draw.text((W - 264, 39), "● You are sharing your screen", font=f_small_b, fill=WHITE)

            # Shared Screen Content (Slide / Code)
            draw_rounded_card(draw, (48, 84, 920, 650), 12, (15, 23, 42), outline=(51, 65, 85))
            draw.text((76, 108), "Shared Presentation: Q4 Platform Architecture", font=f_h2, fill=WHITE)
            draw_rounded_card(draw, (76, 165, 460, 360), 10, (30, 41, 59), outline=(71, 85, 105))
            draw.text((96, 186), "API Gateway Latency", font=f_body_b, fill=CYAN)
            draw.text((96, 224), "-38% p95 latency after refactor", font=f_body, fill=WHITE)
            draw.text((96, 256), "99.94% availability SLA", font=f_body, fill=GREEN)

            draw_rounded_card(draw, (490, 165, 890, 360), 10, (30, 41, 59), outline=(71, 85, 105))
            draw.text((510, 186), "Next Sprint Roadmap", font=f_body_b, fill=CYAN)
            draw.text((510, 224), "1. Automated canary rollouts", font=f_body, fill=WHITE)
            draw.text((510, 256), "2. Stakeholder feedback sign-off", font=f_body, fill=WHITE)

            # Participant Video Tiles on Right
            participants = [("Alex (PM)", (37, 99, 235)), ("Priya (Eng)", (16, 185, 129)), ("Sam (Design)", (124, 58, 237))]
            py = 84
            for pname, pcol in participants:
                draw_rounded_card(draw, (940, py, W - 48, py + 174), 12, (30, 36, 48), outline=BORDER)
                draw.ellipse((1065, py + 32, 1135, py + 102), fill=pcol)
                draw.text((960, py + 136), pname, font=f_body_b, fill=WHITE)
                py += 192

            # FLOATING CUEDESK TELEPROMPTER OVERLAY (visible to user on physical screen!)
            tp_box = (210, 96, 930, 386)
            draw_rounded_card(draw, tp_box, 16, (14, 20, 32, 238), outline=ELECTRIC, width=2)
            draw_rounded_card(draw, (222, 106, 918, 146), 10, (20, 28, 44))
            draw_cuedesk_icon_paste(img, icon_rgba, 232, 114, 22)
            draw = ImageDraw.Draw(img)
            draw.text((262, 116), "CueDesk Floating Teleprompter", font=f_small_b, fill=WHITE)
            draw_rounded_card(draw, (485, 113, 608, 139), 6, (16, 45, 34), outline=GREEN)
            draw.text((497, 118), "PRIVATE ON", font=f_small_b, fill=GREEN)
            draw.text((635, 117), "Pause  |  Restart  |  135 WPM", font=f_small, fill=GRAY)

            # Scrolling text inside Floating Teleprompter
            scroll_offset = int(local_t * 110)
            ty = 172 - scroll_offset
            for idx, (ln, is_h) in enumerate(script_lines):
                if 158 <= ty <= 340:
                    if idx == 3:
                        draw_rounded_card(draw, (230, ty - 4, 908, ty + 30), 6, (25, 52, 95))
                    draw.text((246, ty), ln, font=f_tp_b if is_h else f_tp, fill=CYAN if is_h else WHITE)
                ty += 40
            draw.text((232, 358), "Section 2/4 · Today", font=f_small_b, fill=CYAN)
            draw.text((810, 358), "0m 42s left", font=f_small_b, fill=GRAY)

        elif t < 12.2:
            # SCENE 4: Split-Screen Proof — Physical Monitor vs Teams/Meet Participants
            local_t = (t - 9.0) / 3.2
            draw.text((40, 22), "Step 3 — Private Screen Mode During Screen Sharing", font=f_h2, fill=WHITE)
            draw.text((40, 58), "SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE) excludes CueDesk on Windows 10 (2004+) & Windows 11", font=f_body, fill=GRAY)

            # Left Panel: YOUR MONITOR
            draw_rounded_card(draw, (32, 100, 624, 646), 14, BG_CHARCOAL, outline=ELECTRIC, width=2)
            draw_rounded_card(draw, (48, 114, 608, 152), 8, (25, 45, 80))
            draw.text((64, 123), "WHAT YOU SEE (Your Physical Monitor)", font=f_body_b, fill=WHITE)

            # Shared slide behind
            draw_rounded_card(draw, (52, 170, 604, 624), 10, (15, 23, 42), outline=(51, 65, 85))
            draw.text((74, 192), "Shared Screen: Architecture Slides", font=f_h3, fill=WHITE)
            draw.text((74, 236), "• API latency reduced by 38%", font=f_body, fill=GRAY)
            draw.text((74, 268), "• Rollout checklist ready", font=f_body, fill=GRAY)

            # CueDesk VISIBLE on left
            draw_rounded_card(draw, (76, 300, 580, 540), 14, (14, 20, 34), outline=GREEN, width=2)
            draw_rounded_card(draw, (90, 312, 210, 338), 6, (16, 45, 34), outline=GREEN)
            draw.text((100, 317), "PRIVATE ON", font=f_small_b, fill=GREEN)
            draw.text((226, 317), "CueDesk Teleprompter", font=f_small_b, fill=WHITE)
            sy = 360 - int(local_t * 50)
            for ln, is_h in script_lines[2:6]:
                if 348 <= sy <= 505:
                    short_ln = ln if len(ln) <= 42 else ln[:39] + "..."
                    draw.text((96, sy), short_ln, font=f_body_b if is_h else f_body, fill=CYAN if is_h else WHITE)
                sy += 36
            draw.text((88, 578), "[OK] Teleprompter stays clear & readable to you", font=f_body_b, fill=GREEN)

            # Right Panel: WHAT PARTICIPANTS SEE
            draw_rounded_card(draw, (656, 100, W - 32, 646), 14, BG_CHARCOAL, outline=GREEN, width=2)
            draw_rounded_card(draw, (672, 114, W - 48, 152), 8, (16, 45, 34))
            draw.text((688, 123), "WHAT TEAMS / MEET PARTICIPANTS SEE", font=f_body_b, fill=GREEN)

            # Exact same shared slide WITHOUT CueDesk!
            draw_rounded_card(draw, (676, 170, W - 52, 624), 10, (15, 23, 42), outline=(51, 65, 85))
            draw.text((698, 192), "Shared Screen: Architecture Slides", font=f_h3, fill=WHITE)
            draw.text((698, 236), "• API latency reduced by 38%", font=f_body, fill=GRAY)
            draw.text((698, 268), "• Rollout checklist ready", font=f_body, fill=GRAY)
            draw_rounded_card(draw, (700, 312, W - 76, 520), 10, (22, 33, 54), outline=(56, 78, 110))
            draw.text((730, 392), "[ Clean Shared Screen — Zero Notes Exposed ]", font=f_h3, fill=GREEN)
            draw.text((730, 430), "Participants only see your shared slides or app.", font=f_body, fill=GRAY)
            draw.text((704, 578), "[OK] CueDesk window excluded from display capture", font=f_body_b, fill=GREEN)

            draw.text((34, 672), "Note: Always share your display or target app (never pick CueDesk in a window picker), and verify via CueDesk's Live Capture Self-Test.", font=f_small, fill=AMBER)

        else:
            # SCENE 5: Outro — V1 & V2 Versions
            draw_cuedesk_icon_paste(img, icon_rgba, W // 2 - 48, 130, 96)
            draw = ImageDraw.Draw(img)
            t1 = "CueDesk — V1 & V2 Available"
            bb1 = draw.textbbox((0, 0), t1, font=f_h1)
            draw.text(((W - (bb1[2] - bb1[0])) // 2, 250), t1, font=f_h1, fill=WHITE)

            draw_rounded_card(draw, (240, 340, 610, 480), 14, BG_CHARCOAL, outline=BORDER, width=2)
            draw.text((270, 365), "CueDesk V1 (v1.0.0 — Original)", font=f_h3, fill=WHITE)
            draw.text((270, 405), "• Classic dark charcoal Studio", font=f_body, fill=GRAY)
            draw.text((270, 433), "• Preserved on main & runtime toggle", font=f_body, fill=GRAY)

            draw_rounded_card(draw, (670, 340, 1040, 480), 14, BG_CHARCOAL, outline=ELECTRIC, width=2)
            draw.text((700, 365), "CueDesk V2 (v2.0.0 — Midnight Blue)", font=f_h3, fill=ELECTRIC)
            draw.text((700, 405), "• 3-Column Editor, Live Preview & Studio", font=f_body, fill=WHITE)
            draw.text((700, 433), "• Includes V1 fallback switcher built in", font=f_body, fill=GREEN)

            foot = "Your desktop speaking assistant. · github.com/Anuragtiwari-agt/CueDesk"
            bbf = draw.textbbox((0, 0), foot, font=f_body)
            draw.text(((W - (bbf[2] - bbf[0])) // 2, 540), foot, font=f_body, fill=GRAY)

        bgr = cv2.cvtColor(np.array(img.convert("RGB")), cv2.COLOR_RGB2BGR)
        writer.write(bgr)

        if f % 2 == 0:
            gif_frames.append(img.convert("RGB").resize((854, 480), Image.Resampling.LANCZOS))

    writer.release()

    # Save optimized looping GIF for GitHub README inline playback
    gif_frames[0].save(
        gif_path,
        save_all=True,
        append_images=gif_frames[1:],
        duration=83,
        loop=0,
        optimize=True,
    )
    print(f"Generated: {mp4_path} ({mp4_path.stat().st_size} bytes)")
    print(f"Generated: {gif_path} ({gif_path.stat().st_size} bytes)")


def main():
    generate_header_svg()
    generate_footer_svg()
    render_demo_frames()


if __name__ == "__main__":
    main()
