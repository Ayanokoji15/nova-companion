"""Convert a rigged Ara GLB to a candidate VRM 1.0; fail if essential mappings are absent."""
import json
import re
import struct
import sys
from pathlib import Path

source, output = map(Path, sys.argv[1:3])
raw = source.read_bytes()
magic, version, total = struct.unpack_from("<4sII", raw)
assert magic == b"glTF" and version == 2 and total == len(raw)
length, chunk = struct.unpack_from("<I4s", raw, 12)
assert chunk == b"JSON"
doc = json.loads(raw[20:20 + length])
nodes = doc["nodes"]
joints = {j for skin in doc["skins"] for j in skin["joints"]}
def norm(name):
    name = re.sub(r"[^a-z0-9]", "", name.lower())
    return re.sub(r"^mixamorig\d*", "", name)
by_name = {}
for i in joints:
    name = norm(nodes[i].get("name", ""))
    by_name.setdefault(name, []).append(i)
mapping = {
    "hips": ("hips", "pelvis"), "spine": ("spine",),
    "chest": ("spine1", "chest"), "upperChest": ("spine2", "upperchest"),
    "neck": ("neck",), "head": ("head",), "jaw": ("jaw",),
    "leftEye": ("lefteye",), "rightEye": ("righteye",),
}
for side in ("left", "right"):
    for vrm, aliases in {
        "Shoulder": ("shoulder",), "UpperArm": ("arm", "upperarm"),
        "LowerArm": ("forearm", "lowerarm"), "Hand": ("hand",),
        "UpperLeg": ("upleg", "upperleg"), "LowerLeg": ("leg", "lowerleg"),
        "Foot": ("foot",), "Toes": ("toebase", "toes"),
    }.items():
        mapping[side + vrm] = tuple(side + a for a in aliases)
bones = {}
for key, aliases in mapping.items():
    candidates = [i for a in aliases for i in by_name.get(a, [])]
    if len(candidates) == 1:
        bones[key] = {"node": candidates[0]}
required = {"hips", "spine", "head"}
for side in ("left", "right"):
    required.update(side + b for b in ("UpperArm", "LowerArm", "Hand", "UpperLeg", "LowerLeg", "Foot"))
missing = required - bones.keys()
assert not missing, f"Missing required bones: {missing}; available: {list(by_name)}"
# Confirm assigned bones are descendants of the correct parent.
parents = {child: i for i, node in enumerate(nodes) for child in node.get("children", [])}
def descendant(i, parent):
    seen = set()
    while i in parents and i not in seen:
        seen.add(i)
        i = parents[i]
        if i == parent:
            return True
    return False
for child, parent in [("spine", "hips"), ("head", "spine")] + [
    (side + child, side + parent)
    for side in ("left", "right")
    for child, parent in [("LowerArm", "UpperArm"), ("Hand", "LowerArm"), ("LowerLeg", "UpperLeg"), ("Foot", "LowerLeg")]
]:
    assert descendant(bones[child]["node"], bones[parent]["node"]), f"Invalid hierarchy {child}"
expressions = {}
targets = {
    "blink": ["eyeBlinkLeft", "eyeBlinkRight"],
    "blinkLeft": ["eyeBlinkLeft"], "blinkRight": ["eyeBlinkRight"],
    "happy": ["mouthSmile"], "aa": ["viseme_aa"], "ih": ["viseme_I"],
    "ou": ["viseme_U"], "ee": ["viseme_E"], "oh": ["viseme_O"],
    "sad": ["mouthFrown"], "surprised": ["jawOpen"],
}
for preset, names in targets.items():
    binds = []
    for node_index, node in enumerate(nodes):
        if "mesh" not in node:
            continue
        mesh = doc["meshes"][node["mesh"]]
        labels = mesh.get("extras", {}).get("targetNames", [])
        for index, label in enumerate(labels):
            if label in names and all(index < len(p.get("targets", [])) for p in mesh["primitives"]):
                binds.append({"node": node_index, "index": index, "weight": 1.0})
    if binds:
        expressions[preset] = {"morphTargetBinds": binds}
assert {"blink", "aa", "happy"} <= expressions.keys(), f"Essential expressions missing: {list(expressions)}"
for item in doc.get("buffers", []) + doc.get("images", []):
    assert "uri" not in item or item["uri"].startswith("data:"), "External resource not allowed"
# Use original geometry/textures, not a generated portrait.
doc.setdefault("extensionsUsed", []).append("VRMC_vrm")
doc.setdefault("extensions", {})["VRMC_vrm"] = {
    "specVersion": "1.0",
    "meta": {
        "name": "Nova Feminina - candidata", "version": "0.1",
        "authors": ["Nova Companion", "Ara 3D Gen / MakeHuman"],
        "licenseUrl": "https://vrm.dev/licenses/1.0/",
        "avatarPermission": "everyone",
        "commercialUsage": "corporation",
        "creditNotation": "unnecessary",
        "allowRedistribution": True,
        "modification": "allowModificationRedistribution",
        "otherLicenseUrl": "https://creativecommons.org/publicdomain/zero/1.0/",
    },
    "humanoid": {"humanBones": bones},
    "expressions": {"preset": expressions},
}
encoded = json.dumps(doc, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
encoded += b" " * (-len(encoded) % 4)
tail = raw[20 + length:]
result = struct.pack("<4sII", b"glTF", 2, 20 + len(encoded) + len(tail)) + struct.pack("<I4s", len(encoded), b"JSON") + encoded + tail
assert len(result) <= 100 * 1024 * 1024
output.parent.mkdir(parents=True, exist_ok=True)
output.write_bytes(result)
print(f"{len(bones)} mapped bones, expressions: {', '.join(expressions)}; {len(result):,} bytes")
