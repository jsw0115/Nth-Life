"""파이프라인 시험용 프레임을 실제 캐릭터 한 장에서 변형해 만들어요 (새 그림이 아니에요).

Idle 4장: 아래 가운데를 고정한 숨쉬기 눌림. Walk 6장: 아래 가운데를 축으로 좌우 기울임 + 눌림.
결과는 generated/<캐릭터>/<동작>/frame_NNNN.png. 이미 있는 파일은 덮어쓰지 않고 멈춰요.
예: ~/AI/sprite-tools-venv/bin/python make_test_frames.py ../../Assets/_Project/Art/Characters/male_elementary.png
"""
import sys
from pathlib import Path

from PIL import Image

OUT_ROOT = Path(__file__).resolve().parents[2] / "art_source" / "character_pipeline" / "generated"
POSES = {
    "idle": [(0, 1.0), (0, 0.985), (0, 0.97), (0, 0.985)],
    "walk": [(0, 1.0), (2, 0.98), (3, 0.97), (0, 1.0), (-2, 0.98), (-3, 0.97)],
}


def pose(src, angle, squash):
    w, h = src.size
    body = src.resize((w, round(h * squash)), Image.LANCZOS)
    canvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    canvas.paste(body, (0, h - body.height), body)
    return canvas.rotate(angle, resample=Image.BICUBIC, center=(w / 2, h - 1))


def main(src_path):
    src = Image.open(src_path).convert("RGBA")
    character = Path(src_path).stem
    for anim, frames in POSES.items():
        folder = OUT_ROOT / character / anim
        if folder.exists() and any(folder.glob("frame_*.png")):
            print(f"건너뜀(이미 있음): {folder}")
            continue
        folder.mkdir(parents=True, exist_ok=True)
        for i, (angle, squash) in enumerate(frames, 1):
            pose(src, angle, squash).save(folder / f"frame_{i:04d}.png")
        print(f"{folder}: {len(frames)}장")


if __name__ == "__main__":
    main(sys.argv[1])
