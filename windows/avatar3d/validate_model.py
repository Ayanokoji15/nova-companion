import json
import struct
import sys
from pathlib import Path
p = Path(sys.argv[1])
assert 20 < p.stat().st_size <= 100 * 1024 * 1024, "Unexpected VRM size"
with p.open("rb") as f:
    magic, version, total = struct.unpack("<4sII", f.read(12))
    assert magic == b"glTF" and version == 2 and total == p.stat().st_size
    size, chunk = struct.unpack("<I4s", f.read(8))
    assert chunk == b"JSON" and 0 < size < min(total, 20 * 1024 * 1024)
    doc = json.loads(f.read(size))
ext = doc.get("extensions", {})
assert "VRM" in ext or "VRMC_vrm" in ext, "VRM extension missing"
assert doc.get("meshes") and doc.get("skins"), "Missing rigged mesh"
for item in doc.get("buffers", []) + doc.get("images", []):
    assert "uri" not in item or item["uri"].startswith("data:"), "External dependency not allowed"
if "--nova-v2" in sys.argv[2:]:
    vrm = ext.get("VRM", {})
    meta = vrm.get("meta", {})
    assert meta.get("title") == "NOVA — Lavender edition" and meta.get("version") == "0.2-preview", "Wrong bundled avatar"
    assert meta.get("otherLicenseUrl") == "https://vroid.pixiv.help/hc/en-us/articles/4402394424089", "Missing source license"
    bones = {b["bone"] for b in vrm.get("humanoid", {}).get("humanBones", [])}
    required = {"hips", "spine", "chest", "neck", "head", "leftUpperArm", "rightUpperArm", "leftLowerArm", "rightLowerArm", "leftHand", "rightHand", "leftUpperLeg", "rightUpperLeg", "leftLowerLeg", "rightLowerLeg", "leftFoot", "rightFoot"}
    assert required <= bones and len(bones) >= 54, "Missing humanoid rig"
    groups = {g.get("presetName"): g for g in vrm.get("blendShapeMaster", {}).get("blendShapeGroups", [])}
    for name in ("blink", "blink_l", "blink_r", "a", "i", "u", "e", "o", "joy", "sorrow", "angry", "fun"):
        binds = groups.get(name, {}).get("binds", [])
        assert binds, f"Missing facial expression: {name}"
        for bind in binds:
            mesh, index = bind["mesh"], bind["index"]
            assert 0 <= mesh < len(doc["meshes"]) and index >= 0
            assert any(index < len(p.get("targets", [])) for p in doc["meshes"][mesh]["primitives"]), f"Broken morph {name}"
    assert vrm.get("secondaryAnimation", {}).get("boneGroups"), "Missing hair physics"
    with p.open("rb") as f:
        f.seek(20 + size)
        bin_size, bin_type = struct.unpack("<I4s", f.read(8))
        assert bin_type == b"BIN\x00" and 28 + size + bin_size == total
    assert doc["buffers"][0]["byteLength"] == bin_size
    assert all(v.get("byteOffset", 0) + v["byteLength"] <= bin_size for v in doc.get("bufferViews", []))
    print(f"NOVA V2 validated: {len(bones)} humanoid bones, {len(vrm['blendShapeMaster']['blendShapeGroups'])} expression groups, spring bones")
print(f"VRM validated: {p.stat().st_size:,} bytes")
