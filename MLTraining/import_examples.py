"""Import an explicitly exported phone dataset. Does not train or deploy a model."""
import argparse
import hashlib
import json
import pathlib
import re
import shutil
import struct
import tempfile
import zipfile
import zlib


def valid_training_png(image):
    """Check the full normalized RGB PNG, including CRCs and decoded scanline size."""
    if image[:8] != b'\x89PNG\r\n\x1a\n':
        return False
    offset, compressed, first, ended = 8, bytearray(), True, False
    try:
        while offset < len(image):
            length = struct.unpack('>I', image[offset:offset + 4])[0]
            kind = image[offset + 4:offset + 8]
            end = offset + 8 + length
            if end + 4 > len(image):
                return False
            data = image[offset + 8:end]
            if zlib.crc32(kind + data) & 0xffffffff != struct.unpack('>I', image[end:end + 4])[0]:
                return False
            if first:
                if kind != b'IHDR' or data != struct.pack('>IIBBBBB', 224, 224, 8, 2, 0, 0, 0):
                    return False
                first = False
            elif kind == b'IHDR':
                return False
            if kind == b'IDAT':
                compressed.extend(data)
            offset = end + 4
            if kind == b'IEND':
                ended = length == 0 and offset == len(image)
                break
        decoder = zlib.decompressobj()
        size = 224 * (224 * 3 + 1)
        pixels = decoder.decompress(compressed, size + 1)
        return ended and decoder.eof and not decoder.unused_data and len(pixels) == size and all(pixels[y * 673] <= 4 for y in range(224))
    except (struct.error, zlib.error):
        return False


def import_examples(archive_path, destination, labels, allow_relabel=False):
    destination = pathlib.Path(destination)
    records = []
    # Validate the entire archive before creating or changing any record.
    with zipfile.ZipFile(archive_path) as archive:
        entries = archive.infolist()
        names = [entry.filename for entry in entries]
        if len(names) != len(set(names)) or len(names) > 15002:
            raise ValueError('Duplicate entries or too many examples.')
        if sum(entry.file_size for entry in entries) > 512 * 1024 * 1024:
            raise ValueError('Export exceeds 512 MB. Split into smaller exports.')
        ids = set()
        for entry in entries:
            name = entry.filename
            if name in ('README.txt', 'breed_labels.json'):
                if entry.file_size > 65536:
                    raise ValueError('Oversized manifest.')
                continue
            match = re.fullmatch(r'confirmed/([a-f0-9]{64})/(image\.png|metadata\.json)', name)
            if not match or entry.file_size > 4 * 1024 * 1024:
                raise ValueError('Unexpected or oversized archive entry: ' + name)
            ids.add(match[1])
        exported = json.loads(archive.read('breed_labels.json'))
        if exported.get('labels') != list(labels):
            raise ValueError('Breed labels do not match this model. Do not change class order.')
        if not ids:
            raise ValueError('Export has no examples.')
        for key in sorted(ids):
            image = archive.read(f'confirmed/{key}/image.png')
            record = json.loads(archive.read(f'confirmed/{key}/metadata.json'))
            if (hashlib.sha256(image).hexdigest() != key or record.get('imageSha256') != key
                    or record.get('imageFile') != 'image.png' or record.get('breed') not in labels
                    or record.get('userConfirmed') is not True):
                raise ValueError('Invalid image hash or label: ' + key)
            if not valid_training_png(image):
                raise ValueError('Expected a normalized 224 x 224 PNG: ' + key)
            target = destination / key
            if target.is_symlink():
                raise ValueError('Destination must not be a symbolic link.')
            if target.exists():
                existing = json.loads((target / 'metadata.json').read_text(encoding='utf-8-sig'))
                if hashlib.sha256((target / 'image.png').read_bytes()).hexdigest() != key:
                    raise ValueError('Existing image is damaged: ' + key)
                if existing.get('breed') != record['breed'] and not allow_relabel:
                    raise ValueError('Conflicting label for ' + key + '. Review it, then use --allow-relabel if the imported label is correct.')
            records.append((key, image, record))
    destination.mkdir(parents=True, exist_ok=True)
    added = updated = skipped = 0
    for key, image, record in records:
        target = destination / key
        if target.exists():
            existing = json.loads((target / 'metadata.json').read_text(encoding='utf-8-sig'))
            if existing['breed'] == record['breed']:
                skipped += 1
                continue
            record['previousBreed'] = existing.get('previousBreed') or existing['breed']
            record['labelSource'] = 'manual-correction'
            temporary = target / 'metadata.import.tmp'
            try:
                temporary.write_text(json.dumps(record, indent=2), encoding='utf-8')
                temporary.replace(target / 'metadata.json')
            finally:
                temporary.unlink(missing_ok=True)
            updated += 1
        else:
            temporary = pathlib.Path(tempfile.mkdtemp(prefix='.import-', dir=destination))
            try:
                (temporary / 'image.png').write_bytes(image)
                (temporary / 'metadata.json').write_text(json.dumps(record, indent=2), encoding='utf-8')
                temporary.rename(target)
            finally:
                if temporary.exists():
                    shutil.rmtree(temporary)
            added += 1
    return {'added': added, 'corrected': updated, 'duplicates_skipped': skipped}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('archive', type=pathlib.Path)
    parser.add_argument('--config', type=pathlib.Path, default=pathlib.Path(__file__).with_name('local_config.json'))
    parser.add_argument('--allow-relabel', action='store_true', help='Accept reviewed conflicting labels from this export.')
    args = parser.parse_args()
    config = json.loads(args.config.read_text(encoding='utf-8-sig'))
    labels = json.loads(pathlib.Path(config['labels']).read_text(encoding='utf-8-sig'))
    if isinstance(labels, dict):
        labels = labels['labels']
    result = import_examples(args.archive, config['feedback_dir'], labels, args.allow_relabel)
    print(json.dumps(result, indent=2))
    print('Data imported. Review labels before running retrain_local.py. Installed model unchanged.')


if __name__ == '__main__':
    main()
