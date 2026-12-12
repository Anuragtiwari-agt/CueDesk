"""Generate CueDesk brand logo, icon suite, tray icon, and Inno Setup installer assets."""

from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "assets" / "branding"
OUT.mkdir(parents=True, exist_ok=True)

# Brand palette
CHARCOAL_DARK = (18, 21, 28, 255)      # #12151C
CHARCOAL_MID = (28, 33, 43, 255)       # #1C212B
BORDER_SUBTLE = (51, 61, 80, 255)      # #333D50
ELECTRIC_BLUE = (37, 99, 235, 255)     # #2563EB
CYAN_GLOW = (56, 189, 248, 255)        # #38BDF8
WHITE = (248, 250, 252, 255)           # #F8FAFC
SLATE_LIGHT = (203, 213, 225, 255)     # #CBD5E1
SLATE_MUTED = (100, 116, 139, 255)     # #64748B
TRANSPARENT = (0, 0, 0, 0)


def lerp_color(c1, c2, t):
    return tuple(int(c1[i] + (c2[i] - c1[i]) * t) for i in range(4))


def draw_vertical_gradient_rounded_rect(size, rect, radius, top_color, bottom_color):
    img = Image.new("RGBA", (size, size), TRANSPARENT)
    mask = Image.new("L", (size, size), 0)
    ImageDraw.Draw(mask).rounded_rectangle(rect, radius=radius, fill=255)

    grad = Image.new("RGBA", (size, size), TRANSPARENT)
    gdraw = ImageDraw.Draw(grad)
    x0, y0, x1, y1 = rect
    height = max(1, y1 - y0)
    for y in range(y0, y1 + 1):
        t = (y - y0) / height
        col = lerp_color(top_color, bottom_color, t)
        gdraw.line([(x0, y), (x1, y)], fill=col)

    img.paste(grad, (0, 0), mask)
    return img


def render_icon(target_size: int, padding_ratio: float = 0.06) -> Image.Image:
    """Render the CueDesk icon at 4x supersampling and downsample with LANCZOS."""
    scale = 4
    s = target_size * scale
    canvas = Image.new("RGBA", (s, s), TRANSPARENT)

    pad = int(s * padding_ratio)
    bx0, by0, bx1, by1 = pad, pad, s - pad, s - pad
    bw = bx1 - bx0
    rad = int(bw * 0.24)

    # Base dark charcoal squircle with subtle depth gradient
    badge = draw_vertical_gradient_rounded_rect(
        s, (bx0, by0, bx1, by1), rad, CHARCOAL_MID, CHARCOAL_DARK
    )
    canvas = Image.alpha_composite(canvas, badge)

    # Subtle border around badge
    border_layer = Image.new("RGBA", (s, s), TRANSPARENT)
    bdraw = ImageDraw.Draw(border_layer)
    stroke_w = max(2, int(bw * 0.025))
    bdraw.rounded_rectangle(
        (bx0, by0, bx1, by1), radius=rad, outline=BORDER_SUBTLE, width=stroke_w
    )
    canvas = Image.alpha_composite(canvas, border_layer)

    # Soft electric-blue ambient glow behind active cue
    glow = Image.new("RGBA", (s, s), TRANSPARENT)
    gdraw = ImageDraw.Draw(glow)
    cx, cy = s // 2, s // 2
    glow_r = int(bw * 0.34)
    gdraw.ellipse(
        (cx - glow_r, cy - int(glow_r * 0.7), cx + glow_r, cy + int(glow_r * 0.7)),
        fill=(37, 99, 235, 58),
    )
    glow = glow.filter(ImageFilter.GaussianBlur(radius=max(2, int(bw * 0.11))))
    # Mask glow inside badge
    badge_mask = Image.new("L", (s, s), 0)
    ImageDraw.Draw(badge_mask).rounded_rectangle((bx0, by0, bx1, by1), radius=rad, fill=255)
    glow_clipped = Image.new("RGBA", (s, s), TRANSPARENT)
    glow_clipped.paste(glow, (0, 0), badge_mask)
    canvas = Image.alpha_composite(canvas, glow_clipped)

    # Inner document / teleprompter viewport outline
    draw = ImageDraw.Draw(canvas)
    doc_x0 = bx0 + int(bw * 0.17)
    doc_y0 = by0 + int(bw * 0.20)
    doc_x1 = bx1 - int(bw * 0.17)
    doc_y1 = by1 - int(bw * 0.20)
    doc_w = doc_x1 - doc_x0
    doc_h = doc_y1 - doc_y0
    doc_rad = int(bw * 0.10)
    doc_stroke = max(2, int(bw * 0.038))

    # Crisp white prompt frame with subtle translucent fill (alpha-composited so badge stays opaque)
    frame_layer = Image.new("RGBA", (s, s), TRANSPARENT)
    fdraw = ImageDraw.Draw(frame_layer)
    fdraw.rounded_rectangle(
        (doc_x0, doc_y0, doc_x1, doc_y1),
        radius=doc_rad,
        fill=(255, 255, 255, 14),
        outline=WHITE,
        width=doc_stroke,
    )
    canvas = Image.alpha_composite(canvas, frame_layer)
    draw = ImageDraw.Draw(canvas)

    # Top header bar inside frame (subtle teleprompter window cue)
    line_left = doc_x0 + int(doc_w * 0.16)
    line_right = doc_x1 - int(doc_w * 0.22)
    bar_h = max(3, int(doc_h * 0.115))
    bar_r = bar_h // 2

    # 1) Top muted line (already spoken)
    y1 = doc_y0 + int(doc_h * 0.24)
    draw.rounded_rectangle(
        (line_left, y1, line_left + int((line_right - line_left) * 0.72), y1 + bar_h),
        radius=bar_r,
        fill=SLATE_MUTED,
    )

    # 2) Middle ACTIVE speaking line (Electric Blue -> Cyan gradient + speaking chevron)
    y2 = doc_y0 + int(doc_h * 0.46)
    active_h = max(4, int(doc_h * 0.145))
    active_r = active_h // 2
    active_x0 = line_left + int(doc_w * 0.13)
    active_x1 = doc_x1 - int(doc_w * 0.14)

    # Speaking chevron / prompt pointer to the left of active line
    chev_x0 = line_left - int(doc_w * 0.01)
    chev_x1 = active_x0 - int(doc_w * 0.045)
    chev_cy = y2 + active_h / 2
    chev_hh = active_h * 0.68
    draw.polygon(
        [
            (chev_x0, chev_cy - chev_hh),
            (chev_x1, chev_cy),
            (chev_x0, chev_cy + chev_hh),
        ],
        fill=CYAN_GLOW,
    )

    # Horizontal gradient for active cue bar
    active_bar = Image.new("RGBA", (s, s), TRANSPARENT)
    ab_mask = Image.new("L", (s, s), 0)
    ImageDraw.Draw(ab_mask).rounded_rectangle(
        (active_x0, y2, active_x1, y2 + active_h), radius=active_r, fill=255
    )
    ab_grad = Image.new("RGBA", (s, s), TRANSPARENT)
    ab_draw = ImageDraw.Draw(ab_grad)
    aw = max(1, active_x1 - active_x0)
    for x in range(active_x0, active_x1 + 1):
        t = (x - active_x0) / aw
        ab_draw.line([(x, y2), (x, y2 + active_h)], fill=lerp_color(ELECTRIC_BLUE, CYAN_GLOW, t))
    active_bar.paste(ab_grad, (0, 0), ab_mask)
    canvas = Image.alpha_composite(canvas, active_bar)

    # 3) Bottom upcoming line (crisp white)
    draw = ImageDraw.Draw(canvas)
    y3 = doc_y0 + int(doc_h * 0.69)
    draw.rounded_rectangle(
        (line_left, y3, line_left + int((line_right - line_left) * 0.86), y3 + bar_h),
        radius=bar_r,
        fill=SLATE_LIGHT,
    )

    # Subtle vertical scroll indicator pill on right inner edge (alpha-composited)
    rail_layer = Image.new("RGBA", (s, s), TRANSPARENT)
    rdraw = ImageDraw.Draw(rail_layer)
    rail_x0 = doc_x1 - int(doc_w * 0.11)
    rail_x1 = rail_x0 + max(2, int(doc_w * 0.045))
    rail_y0 = doc_y0 + int(doc_h * 0.24)
    rail_y1 = doc_y0 + int(doc_h * 0.80)
    rdraw.rounded_rectangle(
        (rail_x0, rail_y0, rail_x1, rail_y1),
        radius=max(1, (rail_x1 - rail_x0) // 2),
        fill=(100, 116, 139, 95),
    )
    thumb_y0 = doc_y0 + int(doc_h * 0.39)
    thumb_y1 = doc_y0 + int(doc_h * 0.61)
    rdraw.rounded_rectangle(
        (rail_x0, thumb_y0, rail_x1, thumb_y1),
        radius=max(1, (rail_x1 - rail_x0) // 2),
        fill=CYAN_GLOW,
    )
    canvas = Image.alpha_composite(canvas, rail_layer)

    return canvas.resize((target_size, target_size), Image.Resampling.LANCZOS)


def generate_svgs():
    icon_svg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256" width="256" height="256">
  <defs>
    <linearGradient id="bgGrad" x1="0%" y1="0%" x2="0%" y2="100%">
      <stop offset="0%" stop-color="#1C212B"/>
      <stop offset="100%" stop-color="#12151C"/>
    </linearGradient>
    <linearGradient id="cueGrad" x1="0%" y1="0%" x2="100%" y2="0%">
      <stop offset="0%" stop-color="#2563EB"/>
      <stop offset="100%" stop-color="#38BDF8"/>
    </linearGradient>
    <radialGradient id="glowGrad" cx="50%" cy="50%" r="45%">
      <stop offset="0%" stop-color="#2563EB" stop-opacity="0.28"/>
      <stop offset="100%" stop-color="#2563EB" stop-opacity="0"/>
    </radialGradient>
  </defs>
  <rect x="16" y="16" width="224" height="224" rx="54" fill="url(#bgGrad)" stroke="#333D50" stroke-width="5"/>
  <circle cx="128" cy="128" r="76" fill="url(#glowGrad)"/>
  <rect x="54" y="60" width="148" height="136" rx="22" fill="#FFFFFF" fill-opacity="0.04" stroke="#F8FAFC" stroke-width="8.5"/>
  <rect x="78" y="92" width="66" height="15" rx="7.5" fill="#64748B"/>
  <polygon points="76,118 93,129.5 76,141" fill="#38BDF8"/>
  <rect x="99" y="120" width="76" height="19" rx="9.5" fill="url(#cueGrad)"/>
  <rect x="78" y="153" width="79" height="15" rx="7.5" fill="#CBD5E1"/>
  <rect x="179" y="92" width="7" height="76" rx="3.5" fill="#64748B" fill-opacity="0.4"/>
  <rect x="179" y="113" width="7" height="30" rx="3.5" fill="#38BDF8"/>
</svg>
"""
    (OUT / "cuedesk-icon.svg").write_text(icon_svg, encoding="utf-8")

    lockup_svg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 760 220" width="760" height="220">
  <defs>
    <linearGradient id="bgGrad" x1="0%" y1="0%" x2="0%" y2="100%">
      <stop offset="0%" stop-color="#1C212B"/>
      <stop offset="100%" stop-color="#12151C"/>
    </linearGradient>
    <linearGradient id="cueGrad" x1="0%" y1="0%" x2="100%" y2="0%">
      <stop offset="0%" stop-color="#2563EB"/>
      <stop offset="100%" stop-color="#38BDF8"/>
    </linearGradient>
  </defs>
  <g transform="translate(20, 14) scale(0.75)">
    <rect x="16" y="16" width="224" height="224" rx="54" fill="url(#bgGrad)" stroke="#333D50" stroke-width="5"/>
    <rect x="54" y="60" width="148" height="136" rx="22" fill="#FFFFFF" fill-opacity="0.04" stroke="#F8FAFC" stroke-width="8.5"/>
    <rect x="78" y="92" width="66" height="15" rx="7.5" fill="#64748B"/>
    <polygon points="76,118 93,129.5 76,141" fill="#38BDF8"/>
    <rect x="99" y="120" width="76" height="19" rx="9.5" fill="url(#cueGrad)"/>
    <rect x="78" y="153" width="79" height="15" rx="7.5" fill="#CBD5E1"/>
    <rect x="179" y="92" width="7" height="76" rx="3.5" fill="#64748B" fill-opacity="0.4"/>
    <rect x="179" y="113" width="7" height="30" rx="3.5" fill="#38BDF8"/>
  </g>
  <text x="236" y="112" font-family="Segoe UI, Inter, Arial, sans-serif" font-size="68" font-weight="700" fill="#F8FAFC" letter-spacing="-1">Cue<tspan fill="#38BDF8">Desk</tspan></text>
  <text x="238" y="154" font-family="Segoe UI, Inter, Arial, sans-serif" font-size="24" font-weight="400" fill="#94A3B8">Your desktop speaking assistant.</text>
</svg>
"""
    (OUT / "cuedesk-logo.svg").write_text(lockup_svg, encoding="utf-8")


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


def generate_png_lockup(icon_img: Image.Image):
    w, h = 880, 256
    lockup = Image.new("RGBA", (w, h), TRANSPARENT)
    icon_resized = icon_img.resize((200, 200), Image.Resampling.LANCZOS)
    lockup.paste(icon_resized, (20, 28), icon_resized)

    draw = ImageDraw.Draw(lockup)
    title_font = load_font(78, bold=True)
    sub_font = load_font(26, bold=False)

    cue_text = "Cue"
    desk_text = "Desk"
    x0, y0 = 248, 56
    draw.text((x0, y0), cue_text, font=title_font, fill=WHITE)
    cue_bbox = draw.textbbox((x0, y0), cue_text, font=title_font)
    draw.text((cue_bbox[2] + 2, y0), desk_text, font=title_font, fill=CYAN_GLOW)
    draw.text((x0 + 2, y0 + 96), "Your desktop speaking assistant.", font=sub_font, fill=(148, 163, 184, 255))

    lockup.save(OUT / "cuedesk-logo.png", "PNG")


def generate_installer_bmps(icon_img: Image.Image):
    # Inno Setup WizardImageFile: 164x314 BMP (24-bit RGB)
    w, h = 164, 314
    wizard = Image.new("RGB", (w, h), (15, 18, 25))
    draw = ImageDraw.Draw(wizard)
    for y in range(h):
        t = y / (h - 1)
        col = (
            int(15 + (24 - 15) * t),
            int(18 + (31 - 18) * t),
            int(25 + (46 - 25) * t),
        )
        draw.line([(0, y), (w, y)], fill=col)

    # Subtle electric blue accent bar on right edge
    draw.rectangle((w - 3, 0, w, h), fill=(37, 99, 235))

    badge = icon_img.resize((104, 104), Image.Resampling.LANCZOS)
    wizard_rgba = wizard.convert("RGBA")
    wizard_rgba.paste(badge, ((w - 104) // 2, 64), badge)

    wdraw = ImageDraw.Draw(wizard_rgba)
    f_title = load_font(22, bold=True)
    f_sub = load_font(12, bold=False)
    for text, y, font, col in [
        ("CueDesk", 184, f_title, WHITE),
        ("Your desktop", 216, f_sub, (148, 163, 184, 255)),
        ("speaking assistant.", 232, f_sub, (56, 189, 248, 255)),
    ]:
        bbox = wdraw.textbbox((0, 0), text, font=font)
        tw = bbox[2] - bbox[0]
        wdraw.text(((w - tw) // 2, y), text, font=font, fill=col)
    wizard_rgba.convert("RGB").save(OUT / "installer-wizard.bmp", "BMP")

    # Inno Setup WizardSmallImageFile: 55x58 BMP
    sw, sh = 55, 58
    small = Image.new("RGBA", (sw, sh), (245, 247, 250, 255))
    small_icon = icon_img.resize((46, 46), Image.Resampling.LANCZOS)
    small.paste(small_icon, ((sw - 46) // 2, (sh - 46) // 2), small_icon)
    small.convert("RGB").save(OUT / "installer-header.bmp", "BMP")


def main():
    generate_svgs()

    icon_256 = render_icon(256, padding_ratio=0.06)
    icon_256.save(OUT / "cuedesk-256.png", "PNG")

    tray_48 = render_icon(48, padding_ratio=0.04)
    tray_48.save(OUT / "cuedesk-tray-48.png", "PNG")

    # Multi-resolution Windows ICO for app exe & installer
    ico_sizes = [16, 24, 32, 48, 64, 128, 256]
    frames = [render_icon(sz, padding_ratio=0.05 if sz >= 32 else 0.02) for sz in ico_sizes]
    frames[-1].save(
        OUT / "cuedesk.ico",
        format="ICO",
        sizes=[(sz, sz) for sz in ico_sizes],
        append_images=frames[:-1],
    )

    # Dedicated tray ICO (16, 24, 32, 48)
    tray_sizes = [16, 24, 32, 48]
    tray_frames = [render_icon(sz, padding_ratio=0.03) for sz in tray_sizes]
    tray_frames[-1].save(
        OUT / "cuedesk-tray.ico",
        format="ICO",
        sizes=[(sz, sz) for sz in tray_sizes],
        append_images=tray_frames[:-1],
    )

    generate_png_lockup(icon_256)
    generate_installer_bmps(icon_256)
    print("Generated all CueDesk branding assets in:", OUT)


if __name__ == "__main__":
    main()
