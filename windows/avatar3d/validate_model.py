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
print(f"VRM validated: {p.stat().st_size:,} bytes")
