"""remove_key.py 검사 (SpriteCutout.RemoveKey와 같은 규칙).

실행: ~/AI/sprite-tools-venv/bin/python -m unittest test_remove_key
"""
import unittest

from PIL import Image

from remove_key import remove_key

SKIN, STRONG, WEAK = (240, 200, 180), (200, 100, 190), (150, 90, 140)  # 키 값 음수, 90, 50


class RemoveKeyTest(unittest.TestCase):
    def setUp(self):
        self.img = Image.new("RGB", (9, 9), (255, 0, 255))
        self.img.paste(SKIN, (2, 2, 7, 7))

    def pixel(self, x, y):
        return remove_key(self.img).getpixel((x, y))

    def test_background_becomes_transparent(self):
        self.assertEqual(self.pixel(0, 0)[3], 0)

    def test_skin_kept(self):
        self.assertEqual(self.pixel(4, 4), SKIN + (255,))

    def test_strong_tint_despilled_anywhere(self):
        self.img.putpixel((4, 4), STRONG)  # 배경에서 2px보다 멂
        self.assertEqual(self.pixel(4, 4), (110, 100, 100, 255 * 165 // 255))

    def test_weak_tint_only_next_to_background(self):
        self.img.putpixel((2, 4), WEAK)  # 배경 바로 옆
        self.img.putpixel((4, 4), WEAK)  # 배경에서 2px보다 멂
        self.assertEqual(self.pixel(2, 4), (100, 90, 90, 255 * 205 // 255))
        self.assertEqual(self.pixel(4, 4), WEAK + (255,))


if __name__ == "__main__":
    unittest.main()
