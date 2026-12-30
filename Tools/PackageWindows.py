"""Package the v3.0 Mono client with the original Windows player and cooked assets.
Use Build Integrated Windows in Unity for changes to scenes, serialization or models.
"""
import argparse
import hashlib
from pathlib import Path, PurePosixPath
import re
from zipfile import ZipFile, ZIP_DEFLATED

BASE_SHA = "a79668d92e7bfea236b71e2d9835ff9d2ada26b33fe9b27392235570019ef85b"
PRODUCT = "Ximi-VR-Boxing"
VERSION = "3.0"
OLD = b"Khoa-VR-Boxing"
NEW = PRODUCT.encode("ascii")


def require(ok, message):
    if not ok:
        raise ValueError(message)


def update_settings(data):
    # Same-width serialized strings preserve the offsets of every other player setting.
    original_length = len(data)
    name = len(OLD).to_bytes(4, 'little') + OLD
    new_name = len(NEW).to_bytes(4, 'little') + NEW
    require(len(NEW) == len(OLD) and data.count(name) + data.count(new_name) == 1,
            "Unexpected Unity product name in globalgamemanagers")
    data = data.replace(name, new_name, 1)
    # The three adjacent length-prefixed version fields belong to PlayerSettings.
    # Require the known layout from this specific Unity player; never replace random digits.
    versions = list(re.finditer(rb'(?:\x03\x00\x00\x00[123]\.0\x00){3}', data))
    print("Player version strings:", [m.group(0)[4::8] for m in versions])
    require(len(versions) == 1, "Unexpected Windows version layout")
    version = b'\x03\x00\x00\x00' + VERSION.encode("ascii") + b'\x00'
    first, last = versions[0].span()
    data = data[:first] + version * 3 + data[last:]
    require(len(data) == original_length and new_name in data and name not in data,
            "Invalid player settings")
    return data


def package(base, assembly, output):
    require(hashlib.sha256(base.read_bytes()).hexdigest() == BASE_SHA, "Unexpected v2.0 base")
    new_dll = assembly.read_bytes()
    require(new_dll[:2] == b'MZ' and 'wss://ximi-vr-boxing.onrender.com/ws'.encode('utf-16le') in new_dll,
            "Missing the compiled v3.0 runtime or endpoint")
    output.mkdir(parents=True, exist_ok=True)
    destination = output / f'{PRODUCT}-v{VERSION}-Windows-x64.zip'
    with ZipFile(base) as src, ZipFile(destination, 'w', ZIP_DEFLATED, compresslevel=6) as result:
        settings = [PurePosixPath(n) for n in src.namelist() if n.endswith('_Data/app.info')]
        require(len(settings) == 1, 'Expected one Unity player')
        data_dir = settings[0].parent.name
        old_exe = data_dir[:-5] + ".exe"
        root = settings[0].parent.parent
        print("Unity base:", root, old_exe)
        for item in src.infolist():
            source = PurePosixPath(item.filename)
            if item.is_dir() or not source.is_relative_to(root):
                continue
            relative = source.relative_to(root)
            require('..' not in relative.parts and not source.is_absolute(), 'Invalid path')
            top = relative.parts[0]
            if top == data_dir:
                path = PurePosixPath(PRODUCT + '_Data', *relative.parts[1:])
            elif top == old_exe:
                path = PurePosixPath(PRODUCT + '.exe')
            elif top in ('UnityPlayer.dll', 'UnityCrashHandler64.exe', 'MonoBleedingEdge',
                         'D3D12', 'sqlite3.dll', 'WinPixEventRuntime.dll', 'baselib.dll'):
                path = relative
            else:
                print('Skipping non-player file:', relative)
                continue
            data = src.read(item)
            if path.name == 'globalgamemanagers':
                data = update_settings(data)
            elif path.name == 'app.info':
                require(data.splitlines()[:1] == [b'DefaultCompany'], 'Unexpected company')
                data = b'DefaultCompany\n' + NEW
            elif path.name == 'Assembly-CSharp.dll':
                require(new_dll != data, 'Stale code')
                data = new_dll
            elif path.name in ('Assembly-CSharp.pdb', 'Assembly-CSharp.dll.mdb'):
                continue
            result.writestr(PRODUCT + '/' + str(path), data)
    with ZipFile(destination) as bundle:
        names = bundle.namelist()
        require(bundle.testzip() is None and len(names) == len(set(names)), 'Damaged ZIP')
        for path in [PRODUCT+'.exe','UnityPlayer.dll',PRODUCT+'_Data/globalgamemanagers',
                     PRODUCT+'_Data/Managed/Assembly-CSharp.dll',PRODUCT+'_Data/app.info']:
            require(PRODUCT+'/'+path in names, 'Missing '+path)
        require(any(n.lower().endswith('/sqlite3.dll') for n in names), 'Missing SQLite')
        require(bundle.read(PRODUCT+'/'+PRODUCT+'_Data/Managed/Assembly-CSharp.dll') == new_dll, 'Wrong assembly')
        print('Windows package:', len(names), 'files,', destination.stat().st_size, 'bytes')
    checksum = hashlib.sha256(destination.read_bytes()).hexdigest()
    (output / 'SHA256SUMS.txt').write_text(f'{checksum}  {destination.name}\n', encoding='ascii')
    print('SHA256', checksum)


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('base', type=Path)
    parser.add_argument('assembly', type=Path)
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    package(args.base,args.assembly,args.output)
    readme = (Path(__file__).resolve().parents[1] / 'README.md').read_text(encoding='utf-8')
    notes = readme.split('## Nhật ký thay đổi', 1)[1].split('### [v2.0', 1)[0].strip()
    require(notes.startswith('### v3.0') and 'Ximi-VR-Boxing.exe' in notes, 'Missing v3.0 release notes')
    (args.output / 'CHANGELOG.md').write_text(notes + '\n', encoding='utf-8')
