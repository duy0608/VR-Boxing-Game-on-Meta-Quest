"""Restore the two supplied character models and their embedded color textures.

    python Tools/Install-CharacterModels.py ../model

Uses only the Python standard library. The original Mixamo files stay private.
"""

import shutil
import struct
import sys
from pathlib import Path


def nodes(data, start, end):
    # FBX 7.5+ uses 64-bit record offsets. The supplied models are FBX 7.7.
    while start + 25 <= end:
        offset, count, size, length = struct.unpack_from("<QQQB", data, start)
        if not offset:
            return
        position = start + 25 + length
        if not position + size <= offset <= end:
            raise ValueError("Invalid FBX node")
        yield data[start + 25:position].decode("ascii"), position, position + size, offset
        start = offset


def embedded_diffuse(source, name):
    data = source.read_bytes()
    if not data.startswith(b"Kaydara FBX Binary  ") or struct.unpack_from("<I", data, 23)[0] < 7500:
        raise ValueError(f"Unsupported FBX format: {source.name}")
    for label, _, children, end in nodes(data, 27, len(data)):
        if label != "Objects":
            continue
        for label, _, children, end in nodes(data, children, end):
            if label != "Video":
                continue
            entries = {key: pos for key, pos, _, _ in nodes(data, children, end)}
            if not {"Filename", "Content"} <= entries.keys():
                continue
            pos = entries["Filename"]
            length = struct.unpack_from("<I", data, pos + 1)[0]
            filename = data[pos + 5:pos + 5 + length].decode("utf-8").replace("\\", "/")
            if filename.rsplit("/", 1)[-1] != name:
                continue
            pos = entries["Content"]
            length = struct.unpack_from("<I", data, pos + 1)[0]
            content = data[pos + 5:pos + 5 + length]
            if not content.startswith(b"\x89PNG\r\n\x1a\n"):
                raise ValueError(f"Invalid embedded PNG: {name}")
            return content
    raise ValueError(f"Missing texture {name} in {source.name}")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        raise SystemExit(__doc__)
    source_folder = Path(sys.argv[1]).resolve()
    root = Path(__file__).resolve().parents[1] / "Assets/VRBoxing/Integration/Models/Resources/VRBoxingModels"
    textures = root / "FighterTextures"
    models = [("AImodel.fbx", "Ch43_1001_Diffuse.png"), ("player.fbx", "Ch38_1001_Diffuse.png")]
    # Validate both files before replacing any local project assets.
    payloads = [(source_folder / fbx, png, embedded_diffuse(source_folder / fbx, png)) for fbx, png in models]
    textures.mkdir(exist_ok=True)
    for source, png, content in payloads:
        destination = root / source.name
        if source != destination:
            shutil.copyfile(source, destination)
        (textures / png).write_bytes(content)
        print(f"Installed {source.name} and {png}")
