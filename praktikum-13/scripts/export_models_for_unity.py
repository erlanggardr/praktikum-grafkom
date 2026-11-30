#!/usr/bin/env python3
"""
Ekspor model Praktikum 10 ke praktikum-13/unity/Assets/Models/ sebagai FBX.

Dari root yang memuat kedua praktikum:
  blender -b praktikum-10/P10_YOLO_SciFiCrate.blend --python-exit-code 1 -P praktikum-13/scripts/export_models_for_unity.py

Jika sumber berada di folder lain, berikan path DamagedHelmet.glb setelah --.
"""
from pathlib import Path
import sys

import bpy

P13_DIR = Path(__file__).resolve().parents[1]
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
helmet_glb = Path(args[0]).resolve() if args else (
    P13_DIR.parent / "praktikum-10/assets/models/DamagedHelmet.glb"
)
if not helmet_glb.is_file():
    raise FileNotFoundError(helmet_glb)

crate = bpy.context.scene.objects.get("SciFi_Crate")
if crate is None or crate.type != "MESH":
    raise RuntimeError("Model SciFi_Crate tidak ditemukan di scene Blender aktif.")

out_dir = P13_DIR / "unity/Assets/Models"
out_dir.mkdir(parents=True, exist_ok=True)

# Ekspor crate saja agar lantai dan objek inspeksi tidak masuk ke prefab Unity.
bpy.ops.object.select_all(action="DESELECT")
crate.select_set(True)
bpy.context.view_layer.objects.active = crate
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
crate_fbx = out_dir / "SciFi_Crate.fbx"
bpy.ops.export_scene.fbx(
    filepath=str(crate_fbx),
    use_selection=True,
    apply_scale_options="FBX_SCALE_UNITS",
    bake_space_transform=True,
    use_mesh_modifiers=True,
    use_triangles=True,
    mesh_smooth_type="FACE",
    path_mode="AUTO",
)
print(f"[YOLO P13] Exported: {crate_fbx}")

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(helmet_glb))
bpy.ops.object.select_all(action="SELECT")
helmet_fbx = out_dir / "DamagedHelmet.fbx"
bpy.ops.export_scene.fbx(
    filepath=str(helmet_fbx),
    use_selection=True,
    apply_scale_options="FBX_SCALE_UNITS",
    bake_space_transform=True,
    mesh_smooth_type="FACE",
)
print(f"[YOLO P13] Exported: {helmet_fbx}")
