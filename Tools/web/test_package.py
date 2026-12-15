"""Run with python -B -m unittest discover -s Tools/web. No Unity install needed."""
import hashlib
import json
import re
import unittest
from pathlib import Path
from tempfile import TemporaryDirectory
from unittest.mock import patch
from zipfile import ZipFile

import package


class WebReleaseTests(unittest.TestCase):
    def setUp(self):
        folder = TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        root = Path(folder.name)
        self.source, self.output = root / "cloud.zip", root / "itch.zip"
        self.files = {
            "index.html": b"old Unity template",
            "Build/Game.loader.js": b"loader",
            "Build/Game.framework.js.unityweb": b"framework",
            "Build/Game.data.unityweb": bytes(range(32)),
            "Build/Game.wasm.unityweb": bytes(range(41)),
            package.LICENSE: b"font license",
        }
        artwork = root / "art.png"
        artwork.write_bytes(b"\x89PNG\r\n\x1a\n")
        settings = patch.multiple(package, PART_SIZE=16, PAINTING=artwork)
        settings.start()
        self.addCleanup(settings.stop)

    def build(self, prefix=""):
        with ZipFile(self.source, "w") as archive:
            for name, data in self.files.items():
                archive.writestr(prefix + name, data)
        package.package(self.source, self.output)
        with ZipFile(self.output) as upload:
            page = upload.read("index.html").decode()
            return json.loads(re.search(r"const player = (.*);", page).group(1))

    def test_nested_release_round_trip(self):
        player = self.build("Cloud/WebGL/")
        with ZipFile(self.output) as upload:
            self.assertEqual(upload.read(package.LICENSE), self.files[package.LICENSE])
            self.assertEqual(len(upload.namelist()), len(set(upload.namelist())))
            for key, ext in (("dataUrl", "data"), ("codeUrl", "wasm")):
                self.assertNotIn(key, player["config"])
                content = bytearray()
                for path, size, digest in player["parts"][key]:
                    part = upload.read(path)
                    self.assertTrue(0 < len(part) <= package.PART_SIZE)
                    self.assertEqual(len(part), size)
                    self.assertEqual(hashlib.sha256(part).hexdigest(), digest)
                    content.extend(part)
                self.assertEqual(content, self.files[f"Build/Game.{ext}.unityweb"])

    def test_header_encoded_and_small_files_keep_original_urls(self):
        self.files["Build/Game.data.br"] = self.files.pop("Build/Game.data.unityweb")
        self.files["Build/Game.wasm.unityweb"] = b"tiny"
        player = self.build()
        self.assertNotIn("parts", player)
        self.assertEqual(player["config"]["dataUrl"], "Build/Game.data.br")
        self.assertEqual(player["config"]["codeUrl"], "Build/Game.wasm.unityweb")

    def test_invalid_update_preserves_working_release(self):
        self.build()
        good = self.output.read_bytes()
        for path in ("Build/../other", "Build/duplicate.wasm", "Build/bad:path"):
            with self.subTest(path=path), self.assertRaises(ValueError):
                self.files[path] = b"invalid"
                self.build()
            self.files.pop(path)
            self.assertEqual(self.output.read_bytes(), good)
        del self.files[package.LICENSE]
        with self.assertRaises(ValueError):
            self.build()
        self.assertEqual(self.output.read_bytes(), good)
