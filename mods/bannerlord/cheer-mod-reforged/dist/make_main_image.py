from PIL import Image, ImageFilter, ImageEnhance, ImageDraw
from pathlib import Path

src = Path(r"C:\Users\kernt\Mods M&B\Cheer_mod\dist\capture_CheerMod.png")
lockup_path = Path(
    r"C:\Users\kernt\.cursor\projects\c-Users-kernt-Mods-M-B-Cheer-mod\assets\CheerModReforged_title_2line.jpg"
)
outs = [
    Path(r"C:\Users\kernt\Mods M&B\Cheer_mod\dist\CheerModReforged_main.jpg"),
    Path(r"C:\Users\kernt\Downloads\CheerModReforged_main.jpg"),
    Path(r"C:\Users\kernt\Mods M&B\Cheer_mod\dist\CheerModReforged_main.png"),
]

base = Image.open(src).convert("RGBA")
bw, bh = base.size
print(f"Base: {bw}x{bh}")

# Title lockup: key black -> transparent
lock = Image.open(lockup_path).convert("RGBA")
datas = []
for r, g, b, a in lock.getdata():
    lum = 0.2126 * r + 0.7152 * g + 0.0722 * b
    if lum < 38:
        datas.append((255, 255, 255, 0))
    else:
        alpha = min(255, int((lum - 38) * 1.6))
        datas.append((255, 255, 255, alpha))
lock.putdata(datas)

bbox = lock.getbbox()
if not bbox:
    raise SystemExit("Empty lockup after keying")
pad = 16
bbox = (
    max(0, bbox[0] - pad),
    max(0, bbox[1] - pad),
    min(lock.width, bbox[2] + pad),
    min(lock.height, bbox[3] + pad),
)
lock = lock.crop(bbox)

# Soft corner vignette ONLY as overlay (does not bake into source file)
vignette = Image.new("RGBA", (bw, bh), (0, 0, 0, 0))
vd = ImageDraw.Draw(vignette)
# radial-ish darkening in top-right for title readability
cx, cy = int(bw * 0.82), int(bh * 0.18)
max_r = int(bw * 0.38)
for i in range(max_r, 0, -max(1, max_r // 80)):
    t = i / max_r
    alpha = int(95 * (1.0 - t) ** 1.6)
    vd.ellipse([cx - i, cy - i, cx + i, cy + i], fill=(0, 0, 0, alpha))
vignette = vignette.filter(ImageFilter.GaussianBlur(radius=max(20, int(bw * 0.012))))

# Strong multi-layer shadow / glow under glyphs
alpha = lock.split()[-1]
shadow = Image.new("RGBA", lock.size, (0, 0, 0, 0))
shadow.putalpha(alpha.point(lambda v: min(200, int(v * 0.85)) if v > 0 else 0))
shadow = shadow.filter(ImageFilter.GaussianBlur(radius=max(14, int(bw * 0.008))))

glow = Image.new("RGBA", lock.size, (0, 0, 0, 0))
glow.putalpha(alpha.point(lambda v: min(90, int(v * 0.35)) if v > 0 else 0))
glow = glow.filter(ImageFilter.GaussianBlur(radius=max(28, int(bw * 0.016))))
# white soft glow plate
glow_rgb = Image.new("RGBA", lock.size, (255, 255, 255, 0))
glow_rgb.putalpha(glow.split()[-1])

# Bigger title presence
target_w = int(bw * 0.52)
ratio = target_w / lock.width
target_h = max(1, int(lock.height * ratio))
lock_r = lock.resize((target_w, target_h), Image.Resampling.LANCZOS)
shadow_r = shadow.resize((target_w, target_h), Image.Resampling.LANCZOS)
glow_r = glow_rgb.resize((target_w, target_h), Image.Resampling.LANCZOS)
lock_r = ImageEnhance.Contrast(lock_r).enhance(1.12)
lock_r = ImageEnhance.Brightness(lock_r).enhance(1.05)

margin_r = int(bw * 0.028)
margin_t = int(bh * 0.045)
x = bw - margin_r - target_w
y = margin_t

out = base.copy()
out.alpha_composite(vignette)
out.alpha_composite(glow_r, (x, y))
out.alpha_composite(shadow_r, (x + int(bw * 0.003), y + int(bh * 0.005)))
out.alpha_composite(lock_r, (x, y))

rgb = out.convert("RGB")
for p in outs:
    p.parent.mkdir(parents=True, exist_ok=True)
    if p.suffix.lower() == ".png":
        rgb.save(p, "PNG", optimize=True)
    else:
        rgb.save(p, "JPEG", quality=93, optimize=True)
    print(f"Wrote {p} ({p.stat().st_size} bytes)")
