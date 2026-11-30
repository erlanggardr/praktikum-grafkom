#!/usr/bin/env python3
"""
Reproducible Unity URP Channel-Packer:
Menggabungkan peta Metallic (channel R) dan inversi Roughness -> Smoothness (channel A)
dari praktikum-10/textures/ ke praktikum-13/unity/Assets/Textures/.

Usage:
  python3 praktikum-13/scripts/pack_urp_textures.py
"""
import os
import numpy as np
from PIL import Image

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
P13_DIR = os.path.dirname(SCRIPT_DIR)
REPO_ROOT = os.path.dirname(P13_DIR)
SRC_DIR = os.path.join(REPO_ROOT, "praktikum-10", "textures")
OUT_DIR = os.path.join(P13_DIR, "unity", "Assets", "Textures")
os.makedirs(OUT_DIR, exist_ok=True)

for prefix in ("crate", "helmet"):
    met_path = os.path.join(SRC_DIR, f"{prefix}_metallic.png")
    rgh_path = os.path.join(SRC_DIR, f"{prefix}_roughness.png")
    if not (os.path.exists(met_path) and os.path.exists(rgh_path)):
        print(f"[SKIP] Missing source maps for {prefix}")
        continue

    met = np.array(Image.open(met_path).convert("L").resize((1024, 1024), Image.Resampling.LANCZOS), dtype=np.uint8)
    rgh = np.array(Image.open(rgh_path).convert("L").resize((1024, 1024), Image.Resampling.LANCZOS), dtype=np.uint8)
    smooth = (255 - rgh).astype(np.uint8)
    zero = np.zeros_like(met)
    packed = np.stack([met, zero, zero, smooth], axis=-1)
    out_path = os.path.join(OUT_DIR, f"{prefix}_metallic_smoothness.png")
    Image.fromarray(packed, mode="RGBA").save(out_path, optimize=True)
    print(f"[OK] Saved Unity URP MetallicSmoothness -> {out_path}")
