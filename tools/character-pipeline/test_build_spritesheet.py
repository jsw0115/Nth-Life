"""build_spritesheet.py 검사. 실행: ~/AI/sprite-tools-venv/bin/python -m unittest test_build_spritesheet"""
import json
import tempfile
import unittest
from pathlib import Path

from PIL import Image

import build_spritesheet


def frame(path, opaque=True):
    img = Image.new("RGBA", (20, 30), (0, 0, 0, 0))
    if opaque:
        img.paste((200, 100, 50, 255), (5, 5, 15, 28))
    img.save(path)


class BuildSpritesheetTest(unittest.TestCase):
    def setUp(self):
        self.tmp = Path(tempfile.mkdtemp())
        self.src = self.tmp / "hero" / "walk"
        self.src.mkdir(parents=True)

    def run_tool(self):
        return build_spritesheet.main([str(self.src), "--out", str(self.tmp / "out"), "--columns", "2", "--fps", "6"])

    def test_good_frames_make_sheet_and_json(self):
        for i in range(1, 4):
            frame(self.src / f"frame_{i:04d}.png")
        self.assertEqual(self.run_tool(), 0)
        meta = json.loads((self.tmp / "out" / "walk_sheet.json").read_text(encoding="utf-8"))
        self.assertEqual((meta["columns"], meta["rows"], meta["fps"]), (2, 2, 6))
        self.assertEqual([f["file"] for f in meta["frames"]], ["frame_0001.png", "frame_0002.png", "frame_0003.png"])
        self.assertEqual(Image.open(self.tmp / "out" / "walk_sheet.png").size, (40, 60))

    def test_empty_frame_fails(self):
        frame(self.src / "frame_0001.png")
        frame(self.src / "frame_0002.png", opaque=False)
        self.assertEqual(self.run_tool(), 1)
        self.assertFalse((self.tmp / "out").exists())

    def test_missing_number_fails(self):
        frame(self.src / "frame_0001.png")
        frame(self.src / "frame_0003.png")
        self.assertEqual(self.run_tool(), 1)


if __name__ == "__main__":
    unittest.main()
