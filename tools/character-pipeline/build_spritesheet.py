"""프레임 폴더를 검사하고 고정 셀 Sprite Sheet PNG와 JSON 메타데이터를 만들어요 (START_HERE_CLAUDE.md Stage D).

검사: frame_NNNN.png 이름, 같은 크기, RGBA, 빈 프레임, 가장자리 잘림, 바닥 기준선 흔들림.
오류가 있으면 시트를 만들지 않고 종료 코드 1. 경고(기준선 흔들림)는 JSON에 남겨요.
예: ~/AI/sprite-tools-venv/bin/python build_spritesheet.py <approved/캐릭터/동작> --out <sheets/캐릭터> --fps 6
"""
import argparse
import json
import math
import re
import sys
from pathlib import Path

from PIL import Image

FRAME_NAME = re.compile(r"^frame_(\d{4})\.png$")


def load_frames(folder):
    files = sorted(p for p in Path(folder).glob("*.png") if FRAME_NAME.match(p.name))
    return [(p, Image.open(p)) for p in files]


def check(frames, baseline_tolerance):
    errors, warnings = [], []
    if not frames:
        return ["frame_NNNN.png 파일이 없어요"], warnings
    size = frames[0][1].size
    for i, (path, img) in enumerate(frames, 1):
        if int(FRAME_NAME.match(path.name).group(1)) != i:
            errors.append(f"{path.name}: 번호가 {i}이어야 해요 (빠진 번호)")
        if img.mode != "RGBA":
            errors.append(f"{path.name}: RGBA가 아니에요 ({img.mode})")
        if img.size != size:
            errors.append(f"{path.name}: 크기 {img.size}가 첫 프레임 {size}와 달라요")
        box = img.getchannel("A").getbbox() if img.mode == "RGBA" else None
        if box is None:
            errors.append(f"{path.name}: 빈 프레임")
        elif box[0] == 0 or box[1] == 0 or box[2] == img.width:
            warnings.append(f"{path.name}: 그림이 위·왼쪽·오른쪽 가장자리에 닿아요 (잘림 의심)")
    baselines = [img.getchannel("A").getbbox()[3] for _, img in frames if not errors]
    if baselines and max(baselines) - min(baselines) > baseline_tolerance:
        warnings.append(f"바닥 기준선이 {min(baselines)}~{max(baselines)}px로 흔들려요")
    return errors, warnings


def build(frames, columns, padding):
    cw, ch = frames[0][1].size
    rows = math.ceil(len(frames) / columns)
    sheet = Image.new("RGBA", (columns * (cw + padding) - padding, rows * (ch + padding) - padding))
    cells = []
    for i, (path, img) in enumerate(frames):
        x, y = (i % columns) * (cw + padding), (i // columns) * (ch + padding)
        sheet.paste(img, (x, y))
        box = img.getchannel("A").getbbox()
        cells.append({"index": i, "file": path.name, "x": x, "y": y, "bbox": list(box), "baseline": box[3]})
    return sheet, {"cell": {"w": cw, "h": ch}, "padding": padding, "columns": columns, "rows": rows, "frames": cells}


def main(argv=None):
    p = argparse.ArgumentParser()
    p.add_argument("frames_dir")
    p.add_argument("--out", required=True)
    p.add_argument("--fps", type=int, default=8)
    p.add_argument("--no-loop", action="store_true")
    p.add_argument("--columns", type=int, default=4)
    p.add_argument("--padding", type=int, default=0)
    p.add_argument("--baseline-tolerance", type=int, default=4)
    args = p.parse_args(argv)
    folder = Path(args.frames_dir)
    frames = load_frames(folder)
    errors, warnings = check(frames, args.baseline_tolerance)
    for line in errors + warnings:
        print(("오류: " if line in errors else "경고: ") + line)
    if errors:
        return 1
    sheet, meta = build(frames, min(args.columns, len(frames)), args.padding)
    anim, character = folder.name, folder.parent.name
    meta = {"character": character, "animation": anim, "fps": args.fps, "loop": not args.no_loop,
            **meta, "warnings": warnings}
    out = Path(args.out)
    out.mkdir(parents=True, exist_ok=True)
    sheet.save(out / f"{anim}_sheet.png")
    (out / f"{anim}_sheet.json").write_text(json.dumps(meta, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"{out / f'{anim}_sheet.png'}: {len(frames)}프레임, {meta['columns']}열 x {meta['rows']}행")
    return 0


if __name__ == "__main__":
    sys.exit(main())
