"""캐릭터 PNG에서 선화(검은 바탕 흰 선)를 뽑아 ControlNet lineart 입력으로 만들어요.

우리 그림은 진한 갈색 외곽선(아트 가이드 2장)이라 어두운 픽셀을 선으로 보고, 머리카락처럼 넓게 어두운 곳은
안쪽을 지워 테두리만 남겨요. 전처리 커스텀 노드·annotator 모델이 필요 없어요.
--flip-below Y: Y 아래(다리)를 엉덩이 가운데 기준으로 좌우 뒤집은 색 그림·선화도 만들어요.
사람이 다리를 고쳐 그리는 일을 시험하려고 대신 쓰는 편집이에요 (신발 방향도 뒤집혀요).
같이 다리 부분만 다시 그리게 할 마스크(흰색 = 다시 그림)도 만들어요 (comfy_generate.py --mask).
이미 있는 파일은 덮어쓰지 않아요.
예: ~/AI/sprite-tools-venv/bin/python make_lineart.py <캐릭터 PNG> --flip-below 600
"""
import argparse
from pathlib import Path

from PIL import Image, ImageChops, ImageFilter

ROOT = Path(__file__).resolve().parents[2] / "art_source" / "character_pipeline"
DARK = 70  # 이보다 어두우면 선 (2026-12-02 male_elementary로 70·95를 비교해 고름)
CORE = 9  # 이 폭보다 두꺼운 어두운 덩어리는 안쪽을 지워요
MASK_ABOVE = 20  # 다리 마스크를 이음매보다 이만큼 위에서 시작 (제안)
MASK_FEATHER = 6  # 마스크 가장자리 흐림 반지름 (제안)


def lineart(rgba):
    white = Image.new("RGB", rgba.size, "white")
    white.paste(rgba, mask=rgba)
    dark = white.convert("L").point(lambda v: 255 if v < DARK else 0)
    return ImageChops.subtract(dark, dark.filter(ImageFilter.MinFilter(CORE)))


def flip_legs(img, below):
    alpha = img.getchannel("A")
    xs = [x for x in range(img.width) if any(alpha.getpixel((x, y)) > 128 for y in range(below, below + 40))]
    center = (min(xs) + max(xs)) // 2
    half = min(center, img.width - center)
    box = (center - half, below, center + half, img.height)
    out = img.copy()
    out.paste(img.crop(box).transpose(Image.FLIP_LEFT_RIGHT), box[:2])
    return out


def leg_mask(img, below):
    # 흰색 = 다시 그릴 곳. 이음매(below) 조금 위부터, 캐릭터 둘레만(배경은 그대로), 가장자리는 흐리게.
    band = Image.new("L", img.size, 0)
    band.paste(255, (0, below - MASK_ABOVE, img.width, img.height))
    body = img.getchannel("A").point(lambda v: 255 if v > 0 else 0).filter(ImageFilter.MaxFilter(15))
    return ImageChops.multiply(band, body).filter(ImageFilter.GaussianBlur(MASK_FEATHER))


def save_new(img, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    if path.exists():
        print(f"건너뜀(이미 있음): {path}")
        return
    img.save(path)
    print(path)


def main():
    p = argparse.ArgumentParser()
    p.add_argument("source")
    p.add_argument("--flip-below", type=int)
    args = p.parse_args()
    src = Image.open(args.source).convert("RGBA")
    stem = Path(args.source).stem
    save_new(lineart(src), ROOT / "lineart" / f"{stem}.png")
    if args.flip_below is not None:
        edited = flip_legs(src, args.flip_below)
        save_new(edited, ROOT / "edited" / f"{stem}_legflip.png")
        save_new(lineart(edited), ROOT / "lineart" / f"{stem}_legflip.png")
        save_new(leg_mask(edited, args.flip_below), ROOT / "edited" / f"{stem}_legflip_mask.png")


if __name__ == "__main__":
    main()
