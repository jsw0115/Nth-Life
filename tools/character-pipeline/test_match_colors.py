"""match_colors.py 검사. 실행: ~/AI/sprite-tools-venv/bin/python -m unittest test_match_colors"""
import unittest

from PIL import Image, ImageStat

import match_colors


def two_tone(a, b):
    img = Image.new("RGB", (20, 20), a)
    img.paste(b, (0, 10, 20, 20))
    return img


class MatchColorsTest(unittest.TestCase):
    def setUp(self):
        self.reference = two_tone((120, 86, 73), (90, 60, 50)).convert("RGBA")
        self.mask = Image.new("L", (20, 20), 0)
        self.mask.paste(255, (0, 0, 10, 20))  # 왼쪽 절반만 다시 그린 곳

    def test_inside_mask_takes_reference_colour_and_generated_brightness(self):
        generated = two_tone((130, 70, 60), (100, 44, 37))  # 붉게 치우친 생성 결과
        result = match_colors.match(generated, self.reference, self.mask).convert("YCbCr")
        ref = self.reference.convert("RGB").convert("YCbCr")
        gen = generated.convert("YCbCr")
        got_y, got_cb, got_cr = ImageStat.Stat(result.crop((0, 0, 10, 20))).mean
        _, ref_cb, ref_cr = ImageStat.Stat(ref.crop((0, 0, 10, 20))).mean
        gen_y = ImageStat.Stat(gen.crop((0, 0, 10, 20))).mean[0]
        for got, want in ((got_y, gen_y), (got_cb, ref_cb), (got_cr, ref_cr)):
            self.assertAlmostEqual(got, want, delta=2)

    def test_outside_mask_unchanged(self):
        generated = two_tone((130, 70, 60), (100, 44, 37))
        result = match_colors.match(generated, self.reference, self.mask)
        self.assertEqual(result.crop((10, 0, 20, 20)).tobytes(), generated.crop((10, 0, 20, 20)).tobytes())


if __name__ == "__main__":
    unittest.main()
