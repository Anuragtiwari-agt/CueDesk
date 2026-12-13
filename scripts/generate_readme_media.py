"""Generate CueDesk animated README SVGs and high-DPI Teams/Google Meet demo video (H.264 MP4 + palette GIF)."""

from __future__ import annotations

import argparse
import math
import subprocess
from pathlib import Path

import imageio_ffmpeg
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parent.parent
README_ASSETS = ROOT / "assets" / "readme"
DEMO_ASSETS = ROOT / "assets" / "demo"
BRANDING = ROOT / "assets" / "branding"

README_ASSETS.mkdir(parents=True, exist_ok=True)
DEMO_ASSETS.mkdir(parents=True, exist_ok=True)

# 2x Supersampling scale for crisp anti-aliased rendering (2560x1440 -> 1280x720)
S = 2
W = 1280 * S
H = 720 * S

# Midnight Blue V2 & Semantic Palette
BG_DEEP = (10, 15, 28)          # #0A0F1C
BG_NAVY = (16, 24, 39)          # #101827
BG_CHARCOAL = (23, 28, 37)      # #171C25
BG_PANEL = (19, 25, 36)         # #131924
BG_INSET = (12, 17, 29)         # #0C111D
BORDER = (41, 52, 74)           # #29344A
BORDER_LIGHT = (58, 74, 104)
ELECTRIC = (57, 135, 255)       # #3987FF
CYAN = (56, 189, 248)           # #38BDF8
GREEN = (53, 201, 138)          # #35C98A
GREEN_BG = (16, 48, 36)
WHITE = (248, 250, 252)
GRAY = (166, 176, 191)          # #A6B0BF
MUTED = (100, 116, 139)
RED = (239, 68, 68)
RED_BG = (127, 29, 29)
AMBER = (245, 158, 11)
PURPLE = (139, 92, 246)


def load_font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    px = int(size * S)
    candidates = (
        ["C:/Windows/Fonts/segoeuib.ttf", "C:/Windows/Fonts/arialbd.ttf"]
        if bold
        else ["C:/Windows/Fonts/segoeui.ttf", "C:/Windows/Fonts/arial.ttf"]
    )
    for path in candidates:
        if Path(path).exists():
            return ImageFont.truetype(path, px)
    return ImageFont.load_default()


def load_mono_font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    px = int(size * S)
    candidates = (
        ["C:/Windows/Fonts/consolab.ttf", "C:/Windows/Fonts/segoeuib.ttf"]
        if bold
        else ["C:/Windows/Fonts/consola.ttf", "C:/Windows/Fonts/segoeui.ttf"]
    )
    for path in candidates:
        if Path(path).exists():
            return ImageFont.truetype(path, px)
    return load_font(size, bold=bold)


def ease_in_out(x: float) -> float:
    x = max(0.0, min(1.0, x))
    return 3 * x * x - 2 * x * x * x if False else (4 * x * x * x if x < 0.5 else 1 - pow(-2 * x + 2, 3) / 2)


def ease_out(x: float) -> float:
    x = max(0.0, min(1.0, x))
    return 1.0 - (1.0 - x) ** 3


def lerp(a: float, b: float, t: float) -> float:
    return a + (b - a) * t


def lerp_color(c1: tuple[int, int, int], c2: tuple[int, int, int], t: float) -> tuple[int, int, int]:
    t = max(0.0, min(1.0, t))
    return (
        int(lerp(c1[0], c2[0], t)),
        int(lerp(c1[1], c2[1], t)),
        int(lerp(c1[2], c2[2], t)),
    )


def generate_header_svg() -> None:
    svg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 340" width="1200" height="340">
  <defs>
    <linearGradient id="hdrBg" x1="0%" y1="0%" x2="100%" y2="100%">
      <stop offset="0%" stop-color="#080D18"/>
      <stop offset="50%" stop-color="#0F172A"/>
      <stop offset="100%" stop-color="#161D2B"/>
    </linearGradient>
    <linearGradient id="blueAccent" x1="0%" y1="0%" x2="100%" y2="0%">
      <stop offset="0%" stop-color="#3987FF"/>
      <stop offset="100%" stop-color="#38BDF8"/>
    </linearGradient>
    <linearGradient id="iconCard" x1="0%" y1="0%" x2="0%" y2="100%">
      <stop offset="0%" stop-color="#1E2534"/>
      <stop offset="100%" stop-color="#111622"/>
    </linearGradient>
    <linearGradient id="tpCardBg" x1="0%" y1="0%" x2="0%" y2="100%">
      <stop offset="0%" stop-color="#131C2E"/>
      <stop offset="100%" stop-color="#0B111E"/>
    </linearGradient>
    <linearGradient id="tpFadeTop" x1="0%" y1="0%" x2="0%" y2="100%">
      <stop offset="0%" stop-color="#0E1525" stop-opacity="1"/>
      <stop offset="100%" stop-color="#0E1525" stop-opacity="0"/>
    </linearGradient>
    <linearGradient id="tpFadeBot" x1="0%" y1="0%" x2="0%" y2="100%">
      <stop offset="0%" stop-color="#0B111E" stop-opacity="0"/>
      <stop offset="100%" stop-color="#0B111E" stop-opacity="1"/>
    </linearGradient>
    <radialGradient id="glowBlue" cx="20%" cy="46%" r="44%">
      <stop offset="0%" stop-color="#3987FF" stop-opacity="0.26"/>
      <stop offset="100%" stop-color="#3987FF" stop-opacity="0"/>
    </radialGradient>
    <radialGradient id="glowGreen" cx="84%" cy="22%" r="36%">
      <stop offset="0%" stop-color="#35C98A" stop-opacity="0.16"/>
      <stop offset="100%" stop-color="#35C98A" stop-opacity="0"/>
    </radialGradient>
    <pattern id="subtleGrid" width="32" height="32" patternUnits="userSpaceOnUse">
      <path d="M 32 0 L 0 0 0 32" fill="none" stroke="#1E293B" stroke-width="0.7" stroke-opacity="0.45"/>
    </pattern>
    <clipPath id="tpScrollClip">
      <rect x="752" y="108" width="388" height="148" rx="10"/>
    </clipPath>
  </defs>

  <!-- Outer Card -->
  <rect x="4" y="4" width="1192" height="332" rx="22" fill="url(#hdrBg)" stroke="#243148" stroke-width="2"/>
  <rect x="4" y="4" width="1192" height="332" rx="22" fill="url(#subtleGrid)"/>
  <rect x="4" y="4" width="1192" height="332" rx="22" fill="url(#glowBlue)">
    <animate attributeName="opacity" values="0.75;1;0.75" dur="4.5s" repeatCount="indefinite"/>
  </rect>
  <rect x="4" y="4" width="1192" height="332" rx="22" fill="url(#glowGreen)"/>

  <!-- Top Traveling Highlight Line -->
  <rect x="60" y="4" width="220" height="2.5" rx="1.25" fill="url(#blueAccent)" opacity="0.85">
    <animate attributeName="x" values="60;920;60" dur="8s" repeatCount="indefinite"/>
  </rect>

  <!-- Official CueDesk App Icon -->
  <g transform="translate(54, 58) scale(0.68)">
    <rect x="16" y="16" width="224" height="224" rx="54" fill="url(#iconCard)" stroke="#344056" stroke-width="5"/>
    <rect x="54" y="60" width="148" height="136" rx="22" fill="#FFFFFF" fill-opacity="0.04" stroke="#F8FAFC" stroke-width="8.5"/>
    <rect x="78" y="92" width="66" height="15" rx="7.5" fill="#64748B"/>
    <g>
      <animateTransform attributeName="transform" type="translate" values="0,0;5,0;0,0" dur="2.6s" repeatCount="indefinite"/>
      <polygon points="76,118 93,129.5 76,141" fill="#38BDF8"/>
      <rect x="99" y="120" width="76" height="19" rx="9.5" fill="url(#blueAccent)">
        <animate attributeName="opacity" values="0.78;1;0.78" dur="2.6s" repeatCount="indefinite"/>
      </rect>
    </g>
    <rect x="78" y="153" width="79" height="15" rx="7.5" fill="#CBD5E1"/>
    <rect x="179" y="92" width="7" height="76" rx="3.5" fill="#64748B" fill-opacity="0.4"/>
    <rect x="179" y="102" width="7" height="30" rx="3.5" fill="#38BDF8">
      <animate attributeName="y" values="98;134;98" dur="3.6s" repeatCount="indefinite"/>
    </rect>
  </g>

  <!-- Brand Wordmark & Slogan -->
  <text x="248" y="128" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Helvetica, Arial, sans-serif" font-size="60" font-weight="800" fill="#F8FAFC" letter-spacing="-1">Cue<tspan fill="#3987FF">Desk</tspan></text>
  <text x="250" y="166" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Helvetica, Arial, sans-serif" font-size="21" font-weight="500" fill="#A6B0BF">Your desktop speaking assistant for private, natural delivery.</text>

  <!-- Feature Pills (Row 1) -->
  <g transform="translate(250, 194)">
    <rect x="0" y="0" width="188" height="32" rx="8" fill="#102E23" stroke="#35C98A" stroke-width="1.2"/>
    <circle cx="17" cy="16" r="4.5" fill="#35C98A">
      <animate attributeName="opacity" values="1;0.3;1" dur="1.8s" repeatCount="indefinite"/>
    </circle>
    <text x="30" y="21" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="12.5" font-weight="700" fill="#35C98A">Private Screen Mode</text>

    <rect x="198" y="0" width="142" height="32" rx="8" fill="#162642" stroke="#3987FF" stroke-width="1.2"/>
    <text x="214" y="21" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="12.5" font-weight="700" fill="#F8FAFC">v2.0.0 Studio</text>

    <rect x="350" y="0" width="118" height="32" rx="8" fill="#171E2C" stroke="#2D394F" stroke-width="1.2"/>
    <text x="366" y="21" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="12.5" font-weight="600" fill="#A6B0BF">.NET 10 WPF</text>
  </g>

  <!-- Secondary Capability Row -->
  <g transform="translate(250, 240)">
    <text x="0" y="16" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="13" fill="#64748B">
      100% Local-First · WDA_EXCLUDEFROMCAPTURE · Multi-Monitor · V1 &amp; V2 Studios
    </text>
  </g>

  <!-- Subtle Animated Audio/Cadence Wave -->
  <path d="M 48 296 Q 210 278 370 296 T 690 296" fill="none" stroke="url(#blueAccent)" stroke-width="1.8" stroke-opacity="0.35" stroke-dasharray="14 10">
    <animate attributeName="stroke-dashoffset" values="0;-96" dur="3.5s" repeatCount="indefinite"/>
  </path>

  <!-- RIGHT HERO: Live Animated Floating Teleprompter Preview -->
  <g>
    <rect x="734" y="42" width="424" height="256" rx="16" fill="url(#tpCardBg)" stroke="#2F4263" stroke-width="1.5"/>
    <!-- Floating Window Titlebar -->
    <rect x="744" y="52" width="404" height="40" rx="10" fill="#182236"/>
    <circle cx="764" cy="72" r="5" fill="#35C98A">
      <animate attributeName="opacity" values="1;0.35;1" dur="1.6s" repeatCount="indefinite"/>
    </circle>
    <text x="777" y="76" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="12" font-weight="700" fill="#35C98A">PRIVATE ON</text>
    <text x="866" y="76" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="12" font-weight="600" fill="#94A3B8">Sprint Review · 135 WPM</text>
    <rect x="1084" y="61" width="54" height="22" rx="6" fill="#2563EB"/>
    <text x="1111" y="76" text-anchor="middle" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="11" font-weight="700" fill="#FFFFFF">LIVE</text>

    <!-- Active Reading Guide Highlight Band -->
    <rect x="752" y="156" width="388" height="34" rx="8" fill="#1D355D" fill-opacity="0.65" stroke="#3987FF" stroke-opacity="0.5" stroke-width="1"/>
    <polygon points="758,167 768,173 758,179" fill="#38BDF8"/>

    <!-- Scrolling Teleprompter Script Lines -->
    <g clip-path="url(#tpScrollClip)">
      <g>
        <animateTransform attributeName="transform" type="translate" values="0,12;0,-120;0,12" dur="9s" repeatCount="indefinite"/>
        <text x="778" y="132" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="13.5" font-weight="700" fill="#38BDF8"># Yesterday</text>
        <text x="778" y="158" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="14" fill="#E2E8F0">Shipped API auth refactor and merged PR #418.</text>
        <text x="778" y="190" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="13.5" font-weight="700" fill="#38BDF8"># Today</text>
        <text x="778" y="216" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="14" font-weight="600" fill="#FFFFFF">Demoing Q4 latency wins (-38% p95) on this call.</text>
        <text x="778" y="242" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="14" fill="#CBD5E1">Pairing with QA on the release checklist at 2 PM.</text>
        <text x="778" y="274" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="13.5" font-weight="700" fill="#38BDF8"># Blockers</text>
        <text x="778" y="300" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="14" fill="#CBD5E1">Waiting on final staging sign-off from security.</text>
      </g>
      <!-- Top & Bottom Soft Fade Masks -->
      <rect x="752" y="108" width="388" height="24" fill="url(#tpFadeTop)"/>
      <rect x="752" y="232" width="388" height="24" fill="url(#tpFadeBot)"/>
    </g>

    <!-- Progress Bar Footer inside Mini Teleprompter -->
    <rect x="752" y="272" width="388" height="6" rx="3" fill="#1E293B"/>
    <rect x="752" y="272" width="120" height="6" rx="3" fill="url(#blueAccent)">
      <animate attributeName="width" values="55;340;55" dur="9s" repeatCount="indefinite"/>
    </rect>
  </g>
</svg>
"""
    (README_ASSETS / "cuedesk-header.svg").write_text(svg, encoding="utf-8")


def generate_privacy_flow_svg() -> None:
    svg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 260" width="1200" height="260">
  <defs>
    <linearGradient id="pBg" x1="0%" y1="0%" x2="100%" y2="100%">
      <stop offset="0%" stop-color="#0B111E"/>
      <stop offset="100%" stop-color="#131B2B"/>
    </linearGradient>
    <linearGradient id="pBlue" x1="0%" y1="0%" x2="100%" y2="0%">
      <stop offset="0%" stop-color="#3987FF"/>
      <stop offset="100%" stop-color="#38BDF8"/>
    </linearGradient>
    <linearGradient id="pGreen" x1="0%" y1="0%" x2="100%" y2="0%">
      <stop offset="0%" stop-color="#10B981"/>
      <stop offset="100%" stop-color="#35C98A"/>
    </linearGradient>
  </defs>

  <rect x="4" y="4" width="1192" height="252" rx="18" fill="url(#pBg)" stroke="#243148" stroke-width="1.5"/>

  <!-- LEFT: YOUR PHYSICAL MONITOR -->
  <rect x="28" y="26" width="390" height="208" rx="14" fill="#131A29" stroke="#3987FF" stroke-width="1.5"/>
  <rect x="42" y="38" width="362" height="28" rx="7" fill="#1B2A47"/>
  <text x="56" y="57" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="12.5" font-weight="700" fill="#F8FAFC">YOUR PHYSICAL MONITOR</text>
  <rect x="46" y="76" width="354" height="142" rx="10" fill="#0D1422" stroke="#253249"/>
  <text x="62" y="100" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="12" font-weight="600" fill="#94A3B8">Shared Slides / IDE / Browser</text>
  <!-- Visible CueDesk Overlay -->
  <rect x="64" y="114" width="318" height="90" rx="10" fill="#121E33" stroke="#35C98A" stroke-width="1.5"/>
  <circle cx="80" cy="132" r="4" fill="#35C98A">
    <animate attributeName="opacity" values="1;0.3;1" dur="1.6s" repeatCount="indefinite"/>
  </circle>
  <text x="92" y="136" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="11.5" font-weight="700" fill="#35C98A">CUEDESK · PRIVATE ON</text>
  <text x="78" y="160" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="12.5" font-weight="600" fill="#FFFFFF">100% readable to your eyes</text>
  <text x="78" y="182" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="11.5" fill="#94A3B8">Always-on-top &amp; smoothly scrolling</text>

  <!-- Animated Flow Connectors -->
  <line x1="426" y1="130" x2="486" y2="130" stroke="#3987FF" stroke-width="2.5" stroke-dasharray="8 6">
    <animate attributeName="stroke-dashoffset" values="0;-28" dur="1.4s" repeatCount="indefinite"/>
  </line>
  <line x1="714" y1="130" x2="774" y2="130" stroke="#35C98A" stroke-width="2.5" stroke-dasharray="8 6">
    <animate attributeName="stroke-dashoffset" values="0;-28" dur="1.4s" repeatCount="indefinite"/>
  </line>

  <!-- CENTER: WINDOWS DWM FILTER -->
  <rect x="492" y="42" width="216" height="176" rx="14" fill="#111A2B" stroke="#2C3E5E" stroke-width="1.5"/>
  <circle cx="600" cy="96" r="28" fill="#132B24" stroke="#35C98A" stroke-width="1.5">
    <animate attributeName="r" values="27;31;27" dur="2.6s" repeatCount="indefinite"/>
  </circle>
  <!-- Shield Vector -->
  <path d="M600 78 L616 85 V97 C616 107 608 114 600 117 C592 114 584 107 584 97 V85 Z" fill="none" stroke="#35C98A" stroke-width="2.4" stroke-linejoin="round"/>
  <path d="M593 97 L598 102 L608 91" fill="none" stroke="#35C98A" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"/>
  <text x="600" y="148" text-anchor="middle" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="12.5" font-weight="700" fill="#F8FAFC">Windows DWM API</text>
  <text x="600" y="168" text-anchor="middle" font-family="Consolas, monospace" font-size="11" fill="#38BDF8">WDA_EXCLUDEFROMCAPTURE</text>
  <text x="600" y="190" text-anchor="middle" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="11" fill="#94A3B8">Win10 (19041+) &amp; Win11</text>

  <!-- RIGHT: WHAT PARTICIPANTS SEE -->
  <rect x="782" y="26" width="390" height="208" rx="14" fill="#131A29" stroke="#35C98A" stroke-width="1.5"/>
  <rect x="796" y="38" width="362" height="28" rx="7" fill="#102E23"/>
  <text x="810" y="57" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="12.5" font-weight="700" fill="#35C98A">TEAMS / MEET / ZOOM / OBS CAPTURE</text>
  <rect x="800" y="76" width="354" height="142" rx="10" fill="#0D1422" stroke="#253249"/>
  <text x="816" y="100" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="12" font-weight="600" fill="#94A3B8">Shared Slides / IDE / Browser</text>
  <rect x="818" y="114" width="318" height="90" rx="10" fill="#132238" stroke="#274060" stroke-dasharray="6 4"/>
  <text x="977" y="154" text-anchor="middle" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="13" font-weight="700" fill="#35C98A">CueDesk Excluded from Capture</text>
  <text x="977" y="176" text-anchor="middle" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="11.5" fill="#94A3B8">Participants see only your clean workspace</text>
</svg>
"""
    (README_ASSETS / "cuedesk-privacy-flow.svg").write_text(svg, encoding="utf-8")


def generate_footer_svg() -> None:
    svg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 116" width="1200" height="116">
  <defs>
    <linearGradient id="ftrBg" x1="0%" y1="0%" x2="100%" y2="0%">
      <stop offset="0%" stop-color="#090F1B"/>
      <stop offset="50%" stop-color="#101827"/>
      <stop offset="100%" stop-color="#090F1B"/>
    </linearGradient>
    <linearGradient id="ftrShimmer" x1="0%" y1="0%" x2="100%" y2="0%">
      <stop offset="0%" stop-color="#3987FF" stop-opacity="0"/>
      <stop offset="50%" stop-color="#38BDF8" stop-opacity="1"/>
      <stop offset="100%" stop-color="#3987FF" stop-opacity="0"/>
    </linearGradient>
  </defs>
  <rect x="4" y="4" width="1192" height="108" rx="16" fill="url(#ftrBg)" stroke="#243148" stroke-width="1.5"/>
  <rect x="80" y="6" width="280" height="2.5" rx="1.25" fill="url(#ftrShimmer)">
    <animate attributeName="x" values="80;840;80" dur="6.5s" repeatCount="indefinite"/>
  </rect>
  <text x="600" y="52" text-anchor="middle" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Helvetica, Arial, sans-serif" font-size="21" font-weight="700" fill="#F8FAFC">Cue<tspan fill="#3987FF">Desk</tspan> — Your desktop speaking assistant.</text>
  <text x="600" y="82" text-anchor="middle" font-family="-apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif" font-size="13.5" fill="#94A3B8">100% Local-First · V2.0.0 Midnight Blue &amp; V1.0.0 Original · Windows 10 (2004+) &amp; Windows 11</text>
</svg>
"""
    (README_ASSETS / "cuedesk-footer.svg").write_text(svg, encoding="utf-8")


# ---------- High-DPI 2x Supersampled Video & GIF Renderer ----------

def make_base_canvas() -> Image.Image:
    """Create a rich Midnight Navy gradient backdrop with subtle technical grid."""
    y = np.linspace(0.0, 1.0, H, dtype=np.float32)[:, None]
    x = np.linspace(0.0, 1.0, W, dtype=np.float32)[None, :]
    r = (10 + 10 * x + 6 * y).clip(0, 255)
    g = (15 + 10 * x + 9 * y).clip(0, 255)
    b = (28 + 14 * x + 11 * y).clip(0, 255)

    # Soft top-left blue radial ambient glow
    dist = np.sqrt(((x - 0.22) * 1.4) ** 2 + (y - 0.35) ** 2)
    glow = np.clip(1.0 - dist / 0.75, 0.0, 1.0) ** 2
    r = np.clip(r + glow * 16, 0, 255)
    g = np.clip(g + glow * 34, 0, 255)
    b = np.clip(b + glow * 72, 0, 255)

    arr = np.stack([r, g, b, np.full_like(r, 255.0)], axis=-1).astype(np.uint8)
    img = Image.fromarray(arr, mode="RGBA")
    draw = ImageDraw.Draw(img)
    step = 48 * S
    for gx in range(0, W, step):
        draw.line([(gx, 0), (gx, H)], fill=(30, 41, 59, 45), width=1)
    for gy in range(0, H, step):
        draw.line([(0, gy), (W, gy)], fill=(30, 41, 59, 45), width=1)
    return img


def shadow_card(
    canvas: Image.Image,
    box: tuple[int, int, int, int],
    radius: int,
    fill: tuple[int, int, int] | tuple[int, int, int, int],
    outline: tuple[int, int, int] | None = None,
    width: int = 1,
    shadow_alpha: int = 120,
    shadow_blur: int = 18,
) -> None:
    x1, y1, x2, y2 = [int(v * S) for v in box]
    r = int(radius * S)
    pad = int((shadow_blur + 12) * S)

    if shadow_alpha > 0:
        sx1, sy1 = max(0, x1 - pad), max(0, y1 - pad)
        sx2, sy2 = min(W, x2 + pad), min(H, y2 + pad)
        sh = Image.new("RGBA", (sx2 - sx1, sy2 - sy1), (0, 0, 0, 0))
        sd = ImageDraw.Draw(sh)
        sd.rounded_rectangle(
            (x1 - sx1, y1 - sy1 + int(6 * S), x2 - sx1, y2 - sy1 + int(6 * S)),
            radius=r,
            fill=(0, 0, 0, shadow_alpha),
        )
        sh = sh.filter(ImageFilter.GaussianBlur(radius=int(shadow_blur * S)))
        canvas.alpha_composite(sh, (sx1, sy1))

    overlay = Image.new("RGBA", (x2 - x1 + 4, y2 - y1 + 4), (0, 0, 0, 0))
    od = ImageDraw.Draw(overlay)
    fcol = fill if len(fill) == 4 else fill + (255,)
    ocol = (outline + (255,)) if outline else None
    od.rounded_rectangle((0, 0, x2 - x1, y2 - y1), radius=r, fill=fcol, outline=ocol, width=int(width * S))
    canvas.alpha_composite(overlay, (x1, y1))


def rounded_box(
    draw: ImageDraw.ImageDraw,
    box: tuple[float, float, float, float],
    radius: float,
    fill: tuple[int, int, int] | tuple[int, int, int, int],
    outline: tuple[int, int, int] | None = None,
    width: float = 1.0,
) -> None:
    coords = (int(box[0] * S), int(box[1] * S), int(box[2] * S), int(box[3] * S))
    draw.rounded_rectangle(coords, radius=int(radius * S), fill=fill, outline=outline, width=max(1, int(width * S)))


def draw_text(
    draw: ImageDraw.ImageDraw,
    xy: tuple[float, float],
    text: str,
    font: ImageFont.FreeTypeFont | ImageFont.ImageFont,
    fill: tuple[int, int, int] | tuple[int, int, int, int],
) -> None:
    draw.text((int(xy[0] * S), int(xy[1] * S)), text, font=font, fill=fill)


def draw_centered_text(
    draw: ImageDraw.ImageDraw,
    cx: float,
    y: float,
    text: str,
    font: ImageFont.FreeTypeFont | ImageFont.ImageFont,
    fill: tuple[int, int, int],
) -> None:
    bb = draw.textbbox((0, 0), text, font=font)
    tw = bb[2] - bb[0]
    draw.text((int(cx * S - tw / 2), int(y * S)), text, font=font, fill=fill)


def paste_icon(canvas: Image.Image, icon_rgba: Image.Image, x: float, y: float, size: float) -> None:
    px = int(size * S)
    ic = icon_rgba.resize((px, px), Image.Resampling.LANCZOS)
    canvas.alpha_composite(ic, (int(x * S), int(y * S)))


def draw_check_circle(draw: ImageDraw.ImageDraw, cx: float, cy: float, r: float, bg: tuple[int, int, int], fg: tuple[int, int, int]) -> None:
    x0, y0 = (cx - r) * S, (cy - r) * S
    x1, y1 = (cx + r) * S, (cy + r) * S
    draw.ellipse((x0, y0, x1, y1), fill=bg)
    pts = [
        ((cx - r * 0.42) * S, (cy + r * 0.02) * S),
        ((cx - r * 0.10) * S, (cy + r * 0.34) * S),
        ((cx + r * 0.45) * S, (cy - r * 0.30) * S),
    ]
    draw.line(pts, fill=fg, width=max(2, int(2.6 * S)), joint="curve")


def draw_shield_icon(draw: ImageDraw.ImageDraw, cx: float, cy: float, size: float, stroke: tuple[int, int, int], fill: tuple[int, int, int]) -> None:
    hs = size * 0.46
    pts = [
        (cx * S, (cy - hs) * S),
        ((cx + hs) * S, (cy - hs * 0.52) * S),
        ((cx + hs) * S, (cy + hs * 0.18) * S),
        (cx * S, (cy + hs) * S),
        ((cx - hs) * S, (cy + hs * 0.18) * S),
        ((cx - hs) * S, (cy - hs * 0.52) * S),
    ]
    draw.polygon(pts, fill=fill, outline=stroke)
    draw_check_circle(draw, cx, cy + 1, size * 0.24, fill, stroke)


def draw_cursor(draw: ImageDraw.ImageDraw, x: float, y: float, pressed: bool = False) -> None:
    sc = 0.88 if pressed else 1.0
    pts = [
        (x * S, y * S),
        (x * S, (y + 20 * sc) * S),
        ((x + 5.5 * sc) * S, (y + 15.5 * sc) * S),
        ((x + 9.5 * sc) * S, (y + 23 * sc) * S),
        ((x + 12.5 * sc) * S, (y + 21.5 * sc) * S),
        ((x + 8.5 * sc) * S, (y + 14 * sc) * S),
        ((x + 15 * sc) * S, (y + 14 * sc) * S),
    ]
    draw.polygon(pts, fill=WHITE, outline=(15, 23, 42))


def draw_clipped_teleprompter_text(
    canvas: Image.Image,
    box: tuple[int, int, int, int],
    lines: list[tuple[str, bool, bool]],
    scroll_px: float,
    guide_y: float,
    f_heading: ImageFont.FreeTypeFont | ImageFont.ImageFont,
    f_body: ImageFont.FreeTypeFont | ImageFont.ImageFont,
    f_body_b: ImageFont.FreeTypeFont | ImageFont.ImageFont,
    line_step: float = 40.0,
) -> None:
    """Render scrolling script lines clipped inside `box` with soft top/bottom fade masks."""
    x1, y1, x2, y2 = [int(v * S) for v in box]
    bw, bh = x2 - x1, y2 - y1
    layer = Image.new("RGBA", (bw, bh), (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)

    # Reading guide highlight band inside viewport
    gy_local = int((guide_y - box[1]) * S)
    band_h = int(34 * S)
    ld.rounded_rectangle(
        (int(10 * S), gy_local, bw - int(10 * S), gy_local + band_h),
        radius=int(8 * S),
        fill=(32, 62, 112, 165),
        outline=(57, 135, 255, 160),
        width=max(1, int(1.2 * S)),
    )
    # Little cyan pointer triangle on guide
    ld.polygon(
        [
            (int(20 * S), gy_local + int(10 * S)),
            (int(30 * S), gy_local + int(17 * S)),
            (int(20 * S), gy_local + int(24 * S)),
        ],
        fill=CYAN,
    )

    y_cur = (46.0 - scroll_px) * S
    for text, is_h, is_emph in lines:
        font = f_heading if is_h else (f_body_b if is_emph else f_body)
        in_guide = abs(y_cur - gy_local) < int(18 * S)
        col = CYAN if is_h else (WHITE if in_guide or is_emph else (203, 213, 225))
        ld.text((int(42 * S), int(y_cur)), text, font=font, fill=col)
        y_cur += line_step * S

    # Soft vertical edge fade mask (top & bottom 16% fade out cleanly)
    fade_px = int(28 * S)
    alpha = np.full((bh, bw), 255, dtype=np.uint8)
    for row in range(fade_px):
        alpha[row, :] = int(255 * (row / fade_px))
        alpha[bh - 1 - row, :] = int(255 * (row / fade_px))

    layer_arr = np.array(layer)
    layer_arr[:, :, 3] = ((layer_arr[:, :, 3].astype(np.uint16) * alpha.astype(np.uint16)) // 255).astype(np.uint8)
    faded = Image.fromarray(layer_arr, mode="RGBA")
    canvas.alpha_composite(faded, (x1, y1))


def render_scene_1_intro(
    base: Image.Image,
    icon_rgba: Image.Image,
    t_local: float,
    fonts: dict,
) -> Image.Image:
    img = base.copy()
    draw = ImageDraw.Draw(img)
    p = ease_out(min(1.0, t_local / 0.85))

    # Central card glow
    shadow_card(img, (210, 110, 1070, 610), 26, (15, 22, 38, 225), outline=BORDER_LIGHT, width=1.5, shadow_alpha=150)
    draw = ImageDraw.Draw(img)

    icon_size = 112 + 8 * p
    paste_icon(img, icon_rgba, 640 - icon_size / 2, 162 - (1 - p) * 14, icon_size)
    draw = ImageDraw.Draw(img)

    # Wordmark "CueDesk" with dual color
    w_cue = draw.textbbox((0, 0), "Cue", font=fonts["h1"])[2]
    w_desk = draw.textbbox((0, 0), "Desk", font=fonts["h1"])[2]
    total_w = (w_cue + w_desk) / S
    tx = 640 - total_w / 2
    draw_text(draw, (tx, 304), "Cue", fonts["h1"], WHITE)
    draw_text(draw, (tx + w_cue / S, 304), "Desk", fonts["h1"], ELECTRIC)

    draw_centered_text(draw, 640, 372, "Your desktop speaking assistant.", fonts["h2"], GRAY)
    draw_centered_text(
        draw,
        640,
        420,
        "Private teleprompter notes during Teams, Google Meet & Zoom screen sharing",
        fonts["body"],
        MUTED,
    )

    # Animated Shield Badge
    pulse = 0.5 + 0.5 * math.sin(t_local * 5.0)
    badge_col = lerp_color((16, 48, 36), (22, 68, 48), pulse)
    rounded_box(draw, (425, 482, 855, 534), 12, badge_col, outline=GREEN, width=1.5)
    draw_shield_icon(draw, 456, 508, 24, GREEN, GREEN_BG)
    draw_text(draw, (482, 497), "WDA_EXCLUDEFROMCAPTURE · Active", fonts["body_b"], GREEN)
    return img


def render_scene_2_studio(
    base: Image.Image,
    icon_rgba: Image.Image,
    t_local: float,
    fonts: dict,
    script_lines: list[tuple[str, bool, bool]],
) -> Image.Image:
    img = base.copy()
    draw = ImageDraw.Draw(img)
    p = min(1.0, t_local / 4.3)

    # Top Studio Header Bar
    shadow_card(img, (22, 18, 1258, 82), 14, (14, 20, 34), outline=BORDER, width=1.2, shadow_alpha=90)
    paste_icon(img, icon_rgba, 38, 32, 36)
    draw = ImageDraw.Draw(img)
    draw_text(draw, (86, 28), "Teleprompter Studio V2 — Midnight Blue", fonts["h3"], WHITE)
    draw_text(draw, (86, 54), "Step 1 · Edit your script, preview live cadence & click Apply", fonts["small"], GRAY)

    # Top Center Tabs
    tabs = [("Editor & Preview", True), ("Themes", False), ("Presets", False)]
    tx = 640
    for lbl, active in tabs:
        tw = 132 if active else 90
        rounded_box(draw, (tx, 34, tx + tw, 66), 8, (27, 45, 79) if active else BG_INSET, outline=ELECTRIC if active else BORDER, width=1.2)
        draw_centered_text(draw, tx + tw / 2, 41, lbl, fonts["small_b"], WHITE if active else GRAY)
        tx += tw + 10

    # Apply Button (clicked by cursor at p ~ 0.68)
    clicked = p >= 0.70
    btn_fill = GREEN if clicked else ELECTRIC
    rounded_box(draw, (1046, 31, 1240, 69), 9, btn_fill)
    if clicked:
        draw_check_circle(draw, 1070, 50, 9, (255, 255, 255), GREEN)
        draw_text(draw, (1088, 41), "Applied to Teleprompter", fonts["small_b"], (10, 20, 16))
    else:
        draw_text(draw, (1070, 41), "Apply to Teleprompter", fonts["small_b"], WHITE)

    # Column 1: Script Editor
    shadow_card(img, (22, 96, 404, 628), 14, BG_CHARCOAL, outline=BORDER, width=1.2, shadow_alpha=100)
    draw = ImageDraw.Draw(img)
    draw_text(draw, (40, 112), "SCRIPT EDITOR", fonts["small_b"], ELECTRIC)
    rounded_box(draw, (38, 138, 388, 172), 8, BG_INSET, outline=BORDER)
    draw_text(draw, (50, 147), "B   I   U   •   1.   Link   |   + Yesterday   + Today", fonts["small"], GRAY)

    ey = 192
    for ln, is_h, is_emph in script_lines[:8]:
        f = fonts["small_b"] if (is_h or is_emph) else fonts["small"]
        c = CYAN if is_h else (WHITE if is_emph else (210, 220, 234))
        draw_text(draw, (42, ey), ln[:40], f, c)
        ey += 30
    rounded_box(draw, (38, 580, 388, 614), 8, (14, 34, 28), outline=(34, 96, 68))
    draw_text(draw, (52, 589), "142 words · Est. 1m 05s · Auto-saved", fonts["small_b"], GREEN)

    # Column 2: Live Preview
    shadow_card(img, (418, 96, 902, 628), 14, BG_CHARCOAL, outline=BORDER, width=1.2, shadow_alpha=100)
    draw = ImageDraw.Draw(img)
    draw_text(draw, (436, 112), "LIVE TELEPROMPTER PREVIEW", fonts["small_b"], ELECTRIC)
    draw_text(draw, (780, 112), "42 px/s · 135 WPM", fonts["small"], GRAY)
    rounded_box(draw, (436, 138, 884, 574), 14, BG_INSET, outline=ELECTRIC, width=1.6)

    scroll_px = ease_in_out(p) * 140.0
    draw_clipped_teleprompter_text(
        img,
        (438, 140, 882, 572),
        script_lines,
        scroll_px=scroll_px,
        guide_y=278,
        f_heading=fonts["body_b"],
        f_body=fonts["body"],
        f_body_b=fonts["body_b"],
        line_step=40.0,
    )
    draw = ImageDraw.Draw(img)
    rounded_box(draw, (438, 592, 882, 600), 4, (30, 41, 59))
    rounded_box(draw, (438, 592, 438 + 444 * (0.20 + 0.55 * p), 600), 4, ELECTRIC)

    # Column 3: 4-Tab Appearance Panel
    shadow_card(img, (916, 96, 1258, 628), 14, BG_CHARCOAL, outline=BORDER, width=1.2, shadow_alpha=100)
    draw = ImageDraw.Draw(img)
    draw_text(draw, (934, 112), "APPEARANCE STUDIO", fonts["small_b"], ELECTRIC)
    app_tabs = ["Type", "Back", "Window", "Layout"]
    ax = 934
    for idx, tname in enumerate(app_tabs):
        act = idx == 0
        rounded_box(draw, (ax, 138, ax + 72, 168), 7, (27, 45, 79) if act else BG_INSET, outline=ELECTRIC if act else BORDER)
        draw_centered_text(draw, ax + 36, 145, tname, fonts["small_b"], WHITE if act else GRAY)
        ax += 78

    props = [
        ("Font Family", "Segoe UI Variable"),
        ("Font Size", "28 pt  ·  1.45 Line Height"),
        ("Background", "Glass Blur (88% Opacity)"),
        ("Paragraph Pause", "650 ms"),
        ("Private Screen Mode", "Auto-Enabled (WDA)"),
    ]
    py = 190
    for k, v in props:
        draw_text(draw, (936, py), k, fonts["small"], GRAY)
        rounded_box(draw, (936, py + 22, 1240, py + 54), 8, BG_INSET, outline=BORDER)
        draw_text(draw, (948, py + 29), v, fonts["small_b"], GREEN if "Auto" in v else WHITE)
        py += 74

    # Bottom Control Bar
    shadow_card(img, (22, 642, 1258, 704), 14, (14, 20, 34), outline=BORDER, width=1.2, shadow_alpha=90)
    draw = ImageDraw.Draw(img)
    rounded_box(draw, (38, 654, 232, 692), 8, BG_INSET, outline=BORDER)
    draw_text(draw, (52, 665), "Preset: Daily Stand-up", fonts["small_b"], WHITE)

    draw_text(draw, (458, 665), "Speed: 135 WPM", fonts["small_b"], GRAY)
    rounded_box(draw, (600, 654, 678, 692), 8, ELECTRIC)
    draw_centered_text(draw, 639, 665, "Start", fonts["small_b"], WHITE)
    rounded_box(draw, (688, 654, 766, 692), 8, BG_INSET, outline=BORDER)
    draw_centered_text(draw, 727, 665, "Pause", fonts["small_b"], WHITE)
    rounded_box(draw, (776, 654, 862, 692), 8, BG_INSET, outline=BORDER)
    draw_centered_text(draw, 819, 665, "Restart", fonts["small_b"], WHITE)

    rounded_box(draw, (1018, 654, 1240, 692), 8, GREEN_BG, outline=GREEN)
    draw_check_circle(draw, 1038, 673, 8, GREEN, (12, 24, 18))
    draw_text(draw, (1054, 665), "Private Screen Mode: ON", fonts["small_b"], GREEN)

    # Animated Cursor gliding to Apply button
    c_prog = ease_in_out(min(1.0, max(0.0, (p - 0.18) / 0.45)))
    cx = lerp(740, 1142, c_prog)
    cy = lerp(360, 50, c_prog)
    is_clicking = 0.63 <= p <= 0.72
    draw_cursor(draw, cx, cy, pressed=is_clicking)
    return img


def render_scene_3_meeting(
    base: Image.Image,
    icon_rgba: Image.Image,
    t_local: float,
    fonts: dict,
    script_lines: list[tuple[str, bool, bool]],
) -> Image.Image:
    img = base.copy()
    p = min(1.0, t_local / 4.6)

    # Meeting App Shell (Microsoft Teams / Google Meet)
    shadow_card(img, (22, 18, 1258, 702), 18, (18, 23, 34), outline=BORDER, width=1.5, shadow_alpha=140)
    draw = ImageDraw.Draw(img)

    # Top Meeting Bar
    rounded_box(draw, (34, 28, 1246, 72), 10, (13, 18, 28))
    draw_text(draw, (52, 41), "Microsoft Teams / Google Meet  ·  Q4 Engineering Sprint Review", fonts["body_b"], WHITE)
    rounded_box(draw, (944, 34, 1234, 66), 8, RED_BG, outline=RED, width=1.2)
    dot_a = int(170 + 85 * math.sin(t_local * 6.0))
    draw.ellipse((int(958 * S), int(45 * S), int(968 * S), int(55 * S)), fill=(248, 113, 113, dot_a))
    draw_text(draw, (978, 41), "Sharing Entire Display · 12:48", fonts["small_b"], WHITE)

    # Left: Shared Presentation Window
    shadow_card(img, (38, 86, 916, 624), 14, (14, 21, 38), outline=(49, 64, 92), width=1.4, shadow_alpha=80)
    draw = ImageDraw.Draw(img)
    draw_text(draw, (64, 108), "Q4 Platform Architecture & Latency Benchmarks", fonts["h2"], WHITE)
    draw_text(draw, (64, 146), "Live Presenter View · API Gateway & Telemetry Rollout", fonts["small"], GRAY)

    # Two clean metric cards + mini bar chart inside shared screen
    rounded_box(draw, (64, 184, 466, 396), 12, (24, 34, 56), outline=(56, 74, 106))
    draw_text(draw, (86, 204), "API Gateway p95 Latency", fonts["body_b"], CYAN)
    draw_text(draw, (86, 240), "-38%", fonts["h1"], GREEN)
    draw_text(draw, (224, 260), "99.94% SLA", fonts["body_b"], WHITE)
    # Mini Bar Chart
    bars = [0.85, 0.72, 0.58, 0.44, 0.34]
    bx = 88
    for idx, bh in enumerate(bars):
        col = GREEN if idx >= 3 else ELECTRIC
        rounded_box(draw, (bx, 376 - bh * 62, bx + 48, 376), 5, col)
        bx += 64

    rounded_box(draw, (488, 184, 890, 396), 12, (24, 34, 56), outline=(56, 74, 106))
    draw_text(draw, (510, 204), "Sprint Delivery Checklist", fonts["body_b"], CYAN)
    checklist = [
        ("Auth refactor merged (PR #418)", True),
        ("Telemetry summary + unit tests", True),
        ("Canary rollout QA at 2:00 PM", False),
    ]
    cy = 248
    for item, done in checklist:
        draw_check_circle(draw, 522, cy + 10, 9, GREEN_BG if done else (34, 46, 72), GREEN if done else GRAY)
        draw_text(draw, (542, cy), item, fonts["body"], WHITE if done else GRAY)
        cy += 42

    # Code / Architecture strip at bottom of shared slide
    rounded_box(draw, (64, 418, 890, 602), 12, (11, 17, 30), outline=(44, 58, 84))
    draw_text(draw, (86, 438), "Service Health · Live Metrics", fonts["small_b"], ELECTRIC)
    draw_text(draw, (86, 472), "Cold Start: 174 ms  |  Throughput: 14.2k req/s  |  Error Rate: 0.01%", fonts["mono"], WHITE)
    draw_text(draw, (86, 512), "Status: Ready for stakeholder sign-off", fonts["body_b"], GREEN)

    # Right: Participant Video Tiles
    participants = [
        ("Alex (PM)", "AP", (37, 99, 235), False),
        ("Priya (Lead)", "PR", (16, 185, 129), False),
        ("You (Presenting)", "YOU", (57, 135, 255), True),
    ]
    py = 86
    for pname, initials, pcol, speaking in participants:
        outline_col = GREEN if speaking else BORDER
        rounded_box(img_d := draw, (934, py, 1242, py + 168), 12, (25, 32, 46), outline=outline_col, width=1.6 if speaking else 1.0)
        cx, cy_av = 1088, py + 70
        img_d.ellipse(((cx - 34) * S, (cy_av - 34) * S, (cx + 34) * S, (cy_av + 34) * S), fill=pcol)
        draw_centered_text(img_d, cx, cy_av - 11, initials, fonts["body_b"], WHITE)
        draw_text(img_d, (952, py + 132), pname, fonts["small_b"], WHITE)
        py += 184

    # Bottom Meeting Controls Bar
    rounded_box(draw, (38, 638, 1242, 688), 10, (13, 18, 28))
    draw_centered_text(draw, 640, 654, "Mic On   ·   Camera On   ·   Sharing Display   ·   Participants (12)", fonts["small_b"], GRAY)

    # FLOATING CUEDESK TELEPROMPTER OVERLAY (slides in smoothly at top-center)
    enter = ease_out(min(1.0, t_local / 0.55))
    y_shift = -26 * (1.0 - enter)
    tp_box = (176, int(78 + y_shift), 936, int(382 + y_shift))
    shadow_card(img, tp_box, 16, (12, 18, 32, 240), outline=ELECTRIC, width=2.0, shadow_alpha=175, shadow_blur=24)
    draw = ImageDraw.Draw(img)

    # Teleprompter Toolbar
    rounded_box(draw, (tp_box[0] + 12, tp_box[1] + 10, tp_box[2] - 12, tp_box[1] + 52), 10, (20, 29, 46))
    paste_icon(img, icon_rgba, tp_box[0] + 22, tp_box[1] + 18, 24)
    draw = ImageDraw.Draw(img)
    draw_text(draw, (tp_box[0] + 54, tp_box[1] + 21), "CueDesk Teleprompter", fonts["small_b"], WHITE)
    rounded_box(draw, (tp_box[0] + 242, tp_box[1] + 17, tp_box[0] + 368, tp_box[1] + 45), 7, GREEN_BG, outline=GREEN)
    draw_check_circle(draw, tp_box[0] + 258, tp_box[1] + 31, 7, GREEN, (12, 24, 18))
    draw_text(draw, (tp_box[0] + 271, tp_box[1] + 22), "PRIVATE ON", fonts["small_b"], GREEN)
    draw_text(draw, (tp_box[2] - 210, tp_box[1] + 22), "Pause  |  Restart  |  135 WPM", fonts["small"], GRAY)

    scroll_px = ease_in_out(p) * 148.0
    draw_clipped_teleprompter_text(
        img,
        (tp_box[0] + 12, tp_box[1] + 56, tp_box[2] - 12, tp_box[3] - 36),
        script_lines,
        scroll_px=scroll_px,
        guide_y=tp_box[1] + 136,
        f_heading=fonts["tp_b"],
        f_body=fonts["tp"],
        f_body_b=fonts["tp_b"],
        line_step=44.0,
    )
    draw = ImageDraw.Draw(img)
    draw_text(draw, (tp_box[0] + 20, tp_box[3] - 28), "Section 2/4 · # Today", fonts["small_b"], CYAN)
    draw_text(draw, (tp_box[2] - 108, tp_box[3] - 28), "0m 42s left", fonts["small_b"], GRAY)
    return img


def render_scene_4_split_proof(
    base: Image.Image,
    icon_rgba: Image.Image,
    t_local: float,
    fonts: dict,
    script_lines: list[tuple[str, bool, bool]],
) -> Image.Image:
    img = base.copy()
    draw = ImageDraw.Draw(img)
    p = min(1.0, t_local / 3.4)

    draw_text(draw, (36, 22), "Private Screen Mode — Real-Time Capture Exclusion", fonts["h2"], WHITE)
    draw_text(draw, (36, 58), "Visible on your physical monitor while excluded from Windows Display Capture (Win10 2004+ / Win11)", fonts["body"], GRAY)

    # LEFT PANEL: What You See
    shadow_card(img, (28, 102, 622, 636), 16, BG_CHARCOAL, outline=ELECTRIC, width=1.8, shadow_alpha=120)
    draw = ImageDraw.Draw(img)
    rounded_box(draw, (44, 116, 606, 156), 9, (25, 46, 84))
    draw_text(draw, (60, 126), "WHAT YOU SEE (Physical Monitor)", fonts["body_b"], WHITE)

    rounded_box(draw, (46, 172, 604, 578), 12, (13, 20, 35), outline=(48, 63, 90))
    draw_text(draw, (68, 192), "Shared Screen: Architecture Slides", fonts["h3"], WHITE)
    draw_text(draw, (68, 232), "• API Gateway p95 latency reduced 38%", fonts["body"], GRAY)
    draw_text(draw, (68, 264), "• Canary rollout & QA checklist ready", fonts["body"], GRAY)

    # CueDesk Visible on Left
    shadow_card(img, (68, 304, 582, 548), 14, (14, 21, 36, 244), outline=GREEN, width=1.8, shadow_alpha=90)
    draw = ImageDraw.Draw(img)
    rounded_box(draw, (82, 316, 206, 344), 7, GREEN_BG, outline=GREEN)
    draw_check_circle(draw, 97, 330, 7, GREEN, (12, 24, 18))
    draw_text(draw, (110, 321), "PRIVATE ON", fonts["small_b"], GREEN)
    draw_text(draw, (220, 321), "CueDesk Teleprompter", fonts["small_b"], WHITE)

    draw_clipped_teleprompter_text(
        img,
        (78, 352, 572, 536),
        script_lines[2:],
        scroll_px=ease_in_out(p) * 58.0,
        guide_y=402,
        f_heading=fonts["body_b"],
        f_body=fonts["body"],
        f_body_b=fonts["body_b"],
        line_step=38.0,
    )
    draw = ImageDraw.Draw(img)
    draw_check_circle(draw, 62, 606, 11, GREEN_BG, GREEN)
    draw_text(draw, (82, 595), "Teleprompter remains crisp & readable to you", fonts["body_b"], GREEN)

    # RIGHT PANEL: What Participants See
    shadow_card(img, (658, 102, 1252, 636), 16, BG_CHARCOAL, outline=GREEN, width=1.8, shadow_alpha=120)
    draw = ImageDraw.Draw(img)
    rounded_box(draw, (674, 116, 1236, 156), 9, GREEN_BG, outline=GREEN)
    draw_text(draw, (690, 126), "WHAT TEAMS / MEET PARTICIPANTS SEE", fonts["body_b"], GREEN)

    rounded_box(draw, (676, 172, 1234, 578), 12, (13, 20, 35), outline=(48, 63, 90))
    draw_text(draw, (698, 192), "Shared Screen: Architecture Slides", fonts["h3"], WHITE)
    draw_text(draw, (698, 232), "• API Gateway p95 latency reduced 38%", fonts["body"], GRAY)
    draw_text(draw, (698, 264), "• Canary rollout & QA checklist ready", fonts["body"], GRAY)

    # Clean excluded zone with shield icon
    rounded_box(draw, (698, 304, 1212, 548), 14, (17, 27, 45), outline=(52, 74, 108), width=1.4)
    draw_shield_icon(draw, 955, 386, 56, GREEN, GREEN_BG)
    draw_centered_text(draw, 955, 434, "Clean Shared Screen — Zero Notes Exposed", fonts["h3"], GREEN)
    draw_centered_text(draw, 955, 470, "Participants only see your slides, IDE, or browser.", fonts["body"], GRAY)

    draw_check_circle(draw, 692, 606, 11, GREEN_BG, GREEN)
    draw_text(draw, (712, 595), "CueDesk window excluded from display capture", fonts["body_b"], GREEN)

    # Footer Note
    draw_text(
        draw,
        (36, 666),
        "Tip: Share your Entire Display or target app (never pick CueDesk in a window picker), and verify via Private Screen Mode → Run Capture Test.",
        fonts["small"],
        AMBER,
    )
    return img


def render_scene_5_outro(
    base: Image.Image,
    icon_rgba: Image.Image,
    t_local: float,
    fonts: dict,
) -> Image.Image:
    img = base.copy()
    paste_icon(img, icon_rgba, 640 - 48, 108, 96)
    draw = ImageDraw.Draw(img)
    draw_centered_text(draw, 640, 224, "CueDesk — Ready for Every Call", fonts["h1"], WHITE)
    draw_centered_text(draw, 640, 288, "Both V2.0.0 Midnight Blue & V1.0.0 Original Included", fonts["body"], GRAY)

    # V2 Card
    shadow_card(img, (190, 344, 620, 526), 16, BG_CHARCOAL, outline=ELECTRIC, width=2.0, shadow_alpha=120)
    draw = ImageDraw.Draw(img)
    rounded_box(draw, (214, 366, 304, 394), 7, (25, 48, 88), outline=ELECTRIC)
    draw_centered_text(draw, 259, 372, "LATEST", fonts["small_b"], CYAN)
    draw_text(draw, (318, 368), "CueDesk v2.0.0", fonts["h3"], WHITE)
    draw_text(draw, (216, 414), "• Teleprompter Studio V2 (Midnight Blue)", fonts["body"], WHITE)
    draw_text(draw, (216, 446), "• 3-Column Editor, Preview & 4-Tab Studio", fonts["body"], GRAY)
    draw_text(draw, (216, 478), "• Includes built-in V1 switcher + backup", fonts["body_b"], GREEN)

    # V1 Card
    shadow_card(img, (660, 344, 1090, 526), 16, BG_CHARCOAL, outline=BORDER_LIGHT, width=1.5, shadow_alpha=120)
    draw = ImageDraw.Draw(img)
    rounded_box(draw, (684, 366, 782, 394), 7, BG_INSET, outline=BORDER_LIGHT)
    draw_centered_text(draw, 733, 372, "BASELINE", fonts["small_b"], GRAY)
    draw_text(draw, (796, 368), "CueDesk v1.0.0", fonts["h3"], WHITE)
    draw_text(draw, (686, 414), "• Original Midnight Dark Desktop Studio", fonts["body"], GRAY)
    draw_text(draw, (686, 446), "• 10 Built-in App Themes + Custom Editor", fonts["body"], GRAY)
    draw_text(draw, (686, 478), "• Windows 10 (2004+) & Windows 11 x64", fonts["body"], GRAY)

    draw_centered_text(draw, 640, 588, "github.com/Anuragtiwari-agt/CueDesk", fonts["body_b"], CYAN)
    return img


def render_demo_video(save_preview_dir: Path | None = None) -> None:
    FPS = 24
    # Scene timings (seconds)
    S1_END = 2.4
    S2_END = 6.7
    S3_END = 11.3
    S4_END = 14.7
    TOTAL_SEC = 16.8
    FADE_SEC = 0.35

    TOTAL_FRAMES = int(FPS * TOTAL_SEC)
    icon_rgba = Image.open(BRANDING / "cuedesk-256.png").convert("RGBA")

    fonts = {
        "h1": load_font(42, bold=True),
        "h2": load_font(26, bold=True),
        "h3": load_font(19, bold=True),
        "body": load_font(15, bold=False),
        "body_b": load_font(15, bold=True),
        "small": load_font(13, bold=False),
        "small_b": load_font(13, bold=True),
        "tp": load_font(20, bold=False),
        "tp_b": load_font(20, bold=True),
        "mono": load_mono_font(14, bold=False),
    }

    script_lines = [
        ("# Yesterday", True, False),
        ("Shipped API auth refactor (PR #418).", False, False),
        ("# Today", True, False),
        ("Presenting Q4 -38% p95 latency gains.", False, True),
        ("Pairing with QA on release at 2 PM.", False, False),
        ("# Blockers", True, False),
        ("Awaiting staging security sign-off.", False, False),
        ("# Next Steps", True, False),
        ("Publish CueDesk v2.0.0 release notes.", False, False),
    ]

    base = make_base_canvas()

    def render_at(t: float) -> Image.Image:
        def scene_img(idx: int, tt: float) -> Image.Image:
            if idx == 1:
                return render_scene_1_intro(base, icon_rgba, tt, fonts)
            if idx == 2:
                return render_scene_2_studio(base, icon_rgba, tt - S1_END, fonts, script_lines)
            if idx == 3:
                return render_scene_3_meeting(base, icon_rgba, tt - S2_END, fonts, script_lines)
            if idx == 4:
                return render_scene_4_split_proof(base, icon_rgba, tt - S3_END, fonts, script_lines)
            return render_scene_5_outro(base, icon_rgba, tt - S4_END, fonts)

        boundaries = [(S1_END, 1, 2), (S2_END, 2, 3), (S3_END, 3, 4), (S4_END, 4, 5)]
        for b_t, a_idx, b_idx in boundaries:
            if b_t - FADE_SEC <= t < b_t:
                alpha = ease_in_out((t - (b_t - FADE_SEC)) / FADE_SEC)
                return Image.blend(scene_img(a_idx, t), scene_img(b_idx, b_t), alpha)

        if t < S1_END:
            return scene_img(1, t)
        if t < S2_END:
            return scene_img(2, t)
        if t < S3_END:
            return scene_img(3, t)
        if t < S4_END:
            return scene_img(4, t)
        return scene_img(5, t)

    mp4_path = DEMO_ASSETS / "cuedesk-teams-meet-demo.mp4"
    gif_path = DEMO_ASSETS / "cuedesk-teams-meet-demo.gif"
    ffmpeg_exe = imageio_ffmpeg.get_ffmpeg_exe()

    # Pipe 1280x720 RGB frames straight into H.264 ffmpeg for crisp browser-compatible MP4
    cmd_mp4 = [
        ffmpeg_exe,
        "-y",
        "-f", "rawvideo",
        "-vcodec", "rawvideo",
        "-s", "1280x720",
        "-pix_fmt", "rgb24",
        "-r", str(FPS),
        "-i", "-",
        "-c:v", "libx264",
        "-preset", "medium",
        "-crf", "19",
        "-pix_fmt", "yuv420p",
        "-movflags", "+faststart",
        str(mp4_path),
    ]

    proc = subprocess.Popen(cmd_mp4, stdin=subprocess.PIPE, stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)
    assert proc.stdin is not None

    preview_times = {1.2: "scene1_intro.png", 5.6: "scene2_studio.png", 9.0: "scene3_meeting.png", 13.0: "scene4_privacy.png", 15.8: "scene5_outro.png"}
    saved_previews: set[float] = set()

    for f in range(TOTAL_FRAMES):
        t = f / FPS
        hi_res = render_at(t)
        frame_720 = hi_res.convert("RGB").resize((1280, 720), Image.Resampling.LANCZOS)
        proc.stdin.write(frame_720.tobytes())

        if save_preview_dir is not None:
            for pt, pname in preview_times.items():
                if pt not in saved_previews and abs(t - pt) < (0.6 / FPS):
                    save_preview_dir.mkdir(parents=True, exist_ok=True)
                    frame_720.save(save_preview_dir / pname)
                    saved_previews.add(pt)

    proc.stdin.close()
    stderr = proc.stderr.read().decode("utf-8", errors="ignore") if proc.stderr else ""
    ret = proc.wait()
    if ret != 0:
        raise RuntimeError(f"ffmpeg MP4 encode failed ({ret}): {stderr}")

    # Convert the crisp MP4 into a 2-pass palette-optimized 840x472 @ 15fps GIF (<5 MB for GitHub Camo)
    palette_png = DEMO_ASSETS / "_palette.png"
    vf_scale = "fps=15,scale=840:-1:flags=lanczos"
    subprocess.run(
        [ffmpeg_exe, "-y", "-i", str(mp4_path), "-vf", f"{vf_scale},palettegen=max_colors=128:stats_mode=diff", str(palette_png)],
        check=True,
        stdout=subprocess.DEVNULL,
        stderr=subprocess.DEVNULL,
    )
    subprocess.run(
        [
            ffmpeg_exe,
            "-y",
            "-i", str(mp4_path),
            "-i", str(palette_png),
            "-lavfi", f"{vf_scale} [x]; [x][1:v] paletteuse=dither=bayer:bayer_scale=3:diff_mode=rectangle",
            str(gif_path),
        ],
        check=True,
        stdout=subprocess.DEVNULL,
        stderr=subprocess.DEVNULL,
    )
    palette_png.unlink(missing_ok=True)

    print(f"Generated: {mp4_path} ({mp4_path.stat().st_size:,} bytes)")
    print(f"Generated: {gif_path} ({gif_path.stat().st_size:,} bytes)")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview-dir", type=Path, default=None, help="Optional directory to save sample keyframe PNGs")
    args = parser.parse_args()

    generate_header_svg()
    generate_privacy_flow_svg()
    generate_footer_svg()
    render_demo_video(save_preview_dir=args.preview_dir)


if __name__ == "__main__":
    main()
