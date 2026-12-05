"""poses/<이름>.json의 관절 좌표를 OpenPose 색 규칙의 뼈대 PNG로 그려요 (ControlNet openpose 입력).

전처리 커스텀 노드·annotator 모델 없이 쓰려고 직접 그려요. 이미 있는 PNG는 덮어쓰지 않아요.
예: ~/AI/sprite-tools-venv/bin/python make_pose_skeleton.py poses/chibi_walk.json
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw

OUT_ROOT = Path(__file__).resolve().parents[2] / "art_source" / "character_pipeline" / "poses"
# OpenPose(COCO 18점) 표준 연결과 색
LIMBS = [(1, 2), (1, 5), (2, 3), (3, 4), (5, 6), (6, 7), (1, 8), (8, 9), (9, 10), (1, 11), (11, 12),
         (12, 13), (1, 0), (0, 14), (14, 16), (0, 15), (15, 17)]
COLORS = [(255, 0, 0), (255, 85, 0), (255, 170, 0), (255, 255, 0), (170, 255, 0), (85, 255, 0), (0, 255, 0),
          (0, 255, 85), (0, 255, 170), (0, 255, 255), (0, 170, 255), (0, 85, 255), (0, 0, 255), (85, 0, 255),
          (170, 0, 255), (255, 0, 255), (255, 0, 170), (255, 0, 85)]


def draw(points, size):
    assert len(points) == 18, f"관절은 18개여야 해요: {len(points)}"
    img = Image.new("RGB", size, (0, 0, 0))
    d = ImageDraw.Draw(img)
    for i, (a, b) in enumerate(LIMBS):
        if points[a] and points[b]:
            d.line([tuple(points[a]), tuple(points[b])], fill=tuple(int(c * 0.6) for c in COLORS[i]), width=8)
    for i, p in enumerate(points):
        if p:
            d.ellipse([p[0] - 5, p[1] - 5, p[0] + 5, p[1] + 5], fill=COLORS[i])
    return img


def main(json_path):
    spec = json.loads(Path(json_path).read_text(encoding="utf-8"))
    folder = OUT_ROOT / Path(json_path).stem
    folder.mkdir(parents=True, exist_ok=True)
    for i, points in enumerate(spec["frames"], 1):
        target = folder / f"pose_{i:04d}.png"
        if target.exists():
            print(f"건너뜀(이미 있음): {target}")
            continue
        draw(points, tuple(spec["size"])).save(target)
        print(target)


if __name__ == "__main__":
    main(sys.argv[1])
