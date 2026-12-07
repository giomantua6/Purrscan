import hashlib
import json
import pathlib
import struct
import tempfile
import unittest
import zipfile
import zlib
from import_examples import import_examples, valid_training_png


class ImportTests(unittest.TestCase):
    def test_roundtrip_and_reject_bad_exports(self):
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            def chunk(kind, data):
                return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data) & 0xffffffff)
            image = (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', 224, 224, 8, 2, 0, 0, 0))
                     + chunk(b'IDAT', zlib.compress(bytes(224 * 673))) + chunk(b'IEND', b''))
            self.assertTrue(valid_training_png(image))
            self.assertFalse(valid_training_png(image[:24]))
            self.assertFalse(valid_training_png(image[:-1] + b'x'))
            key = hashlib.sha256(image).hexdigest()
            record = dict(imageSha256=key, imageFile='image.png', breed='cat_a', userConfirmed=True)

            def export(name, breed='cat_a', corrupt=False, unsafe=False):
                path = root / name
                with zipfile.ZipFile(path, 'w') as archive:
                    archive.writestr('breed_labels.json', json.dumps({'labels': ['cat_a', 'cat_b']}))
                    archive.writestr(f'confirmed/{key}/image.png', image + (b'bad' if corrupt else b''))
                    archive.writestr(f'confirmed/{key}/metadata.json', json.dumps(dict(record, breed=breed)))
                    if unsafe:
                        archive.writestr('../outside.png', image)
                return path

            destination = root / 'data'
            good = export('good.zip')
            self.assertEqual(import_examples(good, destination, ['cat_a', 'cat_b'])['added'], 1)
            self.assertEqual(import_examples(good, destination, ['cat_a', 'cat_b'])['duplicates_skipped'], 1)
            correction = export('corrected.zip', breed='cat_b')
            with self.assertRaises(ValueError):
                import_examples(correction, destination, ['cat_a', 'cat_b'])
            self.assertEqual(import_examples(correction, destination, ['cat_a', 'cat_b'], True)['corrected'], 1)
            for path in [export('bad.zip', corrupt=True), export('unsafe.zip', unsafe=True)]:
                with self.assertRaises(ValueError):
                    import_examples(path, root / 'untouched', ['cat_a', 'cat_b'])
                self.assertFalse((root / 'untouched').exists())
            with self.assertRaises(ValueError):
                import_examples(good, destination, ['cat_b', 'cat_a'])


if __name__ == '__main__':
    unittest.main()
