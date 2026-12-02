"""자홍색 배경을 투명하게 해요. Assets/_Project/Scripts/UI/Editor/SpriteCutout.cs의 RemoveKey와 같은 규칙이에요.

키 값 = min(R, B) - G. 140 이상은 배경(투명), 80 초과이거나 40 초과이면서 2px 안에 배경이 있으면 자홍색 기를 빼요
(R·B에서 키 값을 빼고 알파도 그만큼 줄임). 규칙을 바꾸면 SpriteCutout.cs도 같이 바꿔요.
이미 있는 출력 파일은 덮어쓰지 않아요.
예: ~/AI/sprite-tools-venv/bin/python remove_key.py <자홍색 배경 PNG> --out <투명 PNG>
"""
import argparse
from pathlib import Path

from PIL import Image, ImageChops, ImageFilter

KEY_HIGH, KEY_LOW, KEY_SPILL, EDGE_RADIUS = 140, 40, 80, 2


def remove_key(img):
    rgba = img.convert("RGBA")
    r, g, b, _ = rgba.split()
    keyness = ImageChops.subtract(ImageChops.darker(r, b), g)  # 음수는 0 (40 이하는 어차피 그대로)
    near = keyness.point(lambda k: 255 if k >= KEY_HIGH else 0).filter(ImageFilter.MaxFilter(EDGE_RADIUS * 2 + 1))
    out = []
    pixels = zip(rgba.get_flattened_data(), keyness.get_flattened_data(), near.get_flattened_data())
    for (pr, pg, pb, pa), k, n in pixels:
        if k >= KEY_HIGH:
            out.append((0, 0, 0, 0))
        elif k > KEY_SPILL or (k > KEY_LOW and n):
            out.append((pr - k, pg, pb - k, pa * (255 - k) // 255))
        else:
            out.append((pr, pg, pb, pa))
    result = Image.new("RGBA", rgba.size)
    result.putdata(out)
    return result


def main(argv=None):
    p = argparse.ArgumentParser()
    p.add_argument("source")
    p.add_argument("--out", required=True)
    args = p.parse_args(argv)
    out = Path(args.out)
    if out.exists():
        raise SystemExit(f"이미 있어요(덮어쓰지 않음): {out}")
    out.parent.mkdir(parents=True, exist_ok=True)
    remove_key(Image.open(args.source)).save(out)
    print(out)


if __name__ == "__main__":
    main()
