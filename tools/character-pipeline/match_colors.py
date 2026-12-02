"""마스크로 다시 그린 부분의 색을 원래 그림 색에 맞춰요 (다리만 다시 그리면 색이 붉어지는 문제, 3-7).

마스크 안의 캐릭터 픽셀(참조 그림 알파 > 128)에서 밝기(Y)는 생성 그림, 색(Cb·Cr)은 참조 그림 것을 써요.
생성 그림이 참조 그림과 자리가 같을 때(낮은 denoise)만 맞아요. 마스크 밖은 그대로예요.
(채널 평균·표준편차를 한꺼번에 맞추는 방식은 반바지만 붉어진 것을 못 고쳐서 버렸어요, 상태 문서 3-8.)
이미 있는 출력 파일은 덮어쓰지 않아요.
예: ~/AI/sprite-tools-venv/bin/python match_colors.py <생성 PNG> --reference <입력 PNG> --mask <마스크 PNG> --out <PNG>
"""
import argparse
from pathlib import Path

from PIL import Image, ImageChops


def match(generated, reference, mask):
    y = generated.convert("YCbCr").getchannel("Y")
    _, cb, cr = reference.convert("RGB").convert("YCbCr").split()
    recoloured = Image.merge("YCbCr", (y, cb, cr)).convert("RGB")
    body = reference.getchannel("A").point(lambda v: 255 if v > 128 else 0)
    return Image.composite(recoloured, generated, ImageChops.multiply(mask, body))


def main(argv=None):
    p = argparse.ArgumentParser()
    p.add_argument("generated")
    p.add_argument("--reference", required=True)
    p.add_argument("--mask", required=True)
    p.add_argument("--out", required=True)
    args = p.parse_args(argv)
    out = Path(args.out)
    if out.exists():
        raise SystemExit(f"이미 있어요(덮어쓰지 않음): {out}")
    generated = Image.open(args.generated).convert("RGB")
    result = match(generated, Image.open(args.reference).convert("RGBA"), Image.open(args.mask).convert("L"))
    out.parent.mkdir(parents=True, exist_ok=True)
    result.save(out)
    print(out)


if __name__ == "__main__":
    main()
