"""ComfyUI 서버에 API 형식 워크플로를 보내 한 장씩 만들고 generated/<캐릭터>/<동작>/frame_NNNN.png로 저장해요.

저메모리 원칙: 512x512, batch 1, 한 번에 한 장 (START_HERE_CLAUDE.md 2장). 표준 라이브러리만 써요.
예: python3 comfy_generate.py --ckpt <모델파일> --character male_elementary --animation walk --prompt "..."
img2img: --init-image <PNG> --denoise 0.5. 이때만 Pillow가 필요해서 ~/AI/sprite-tools-venv/bin/python으로 실행해요.
"""
import argparse
import io
import json
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid
from pathlib import Path

HERE = Path(__file__).resolve().parent
OUT_ROOT = HERE.parents[1] / "art_source" / "character_pipeline" / "generated"


def call(server, path, body=None):
    data = json.dumps(body).encode() if body is not None else None
    req = urllib.request.Request(server + path, data=data, headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=30) as res:
        raw = res.read()
    return raw if path.startswith("/view") else json.loads(raw or b"{}")


def upload(server, path, flatten=True):
    from PIL import Image

    img = Image.open(path).convert("RGBA")
    flat = Image.new("RGB", img.size, (255, 0, 255))  # LoadImage는 알파를 버려서 아트 가이드 5장의 자홍색 위에 얹어요
    flat.paste(img, mask=img)
    png = io.BytesIO()
    (flat if flatten else img.convert("RGB")).save(png, "PNG")
    name = f"{Path(path).stem}_magenta.png" if flatten else Path(path).name
    b = uuid.uuid4().hex
    head = (f'--{b}\r\nContent-Disposition: form-data; name="subfolder"\r\n\r\nnthlife\r\n'
            f'--{b}\r\nContent-Disposition: form-data; name="image"; filename="{name}"\r\n'
            "Content-Type: image/png\r\n\r\n")
    body = head.encode() + png.getvalue() + f"\r\n--{b}--\r\n".encode()
    req = urllib.request.Request(server + "/upload/image", data=body,
                                 headers={"Content-Type": f"multipart/form-data; boundary={b}"})
    with urllib.request.urlopen(req, timeout=30) as res:
        r = json.loads(res.read())
    return f"{r['subfolder']}/{r['name']}" if r.get("subfolder") else r["name"]


def build(cfg, args):
    n = cfg["nodes"]
    if args.init_image:
        wf = json.loads((HERE / cfg["img2img_workflow"]).read_text(encoding="utf-8"))
        wf[n["init_image"]["id"]]["inputs"]["image"] = upload(cfg["server"], args.init_image)
        wf[n["sampler"]["id"]]["inputs"]["denoise"] = args.denoise
    else:
        wf = json.loads((HERE / cfg["workflow"]).read_text(encoding="utf-8"))
        latent = wf[n["latent"]["id"]]["inputs"]
        latent.update({k: cfg["low_memory"][k] for k in ("width", "height", "batch_size")})
    wf[n["checkpoint"]["id"]]["inputs"]["ckpt_name"] = args.ckpt
    wf[n["positive"]["id"]]["inputs"]["text"] = args.prompt
    wf[n["negative"]["id"]]["inputs"]["text"] = args.negative
    wf[n["sampler"]["id"]]["inputs"]["seed"] = args.seed
    wf[n["save"]["id"]]["inputs"]["filename_prefix"] = f"nthlife/{args.character}_{args.animation}"
    if args.control_image:
        add_control(wf, n, args, cfg["server"])
    if args.mask:
        add_mask(wf, n, args, cfg["server"])
    return wf


def add_mask(wf, n, args, server):
    # 흰 부분만 다시 그리고, 나머지는 입력 그림 픽셀을 그대로 붙여요 (얼굴이 바뀌지 않게).
    wf["15"] = {"class_type": "LoadImageMask", "inputs": {"image": upload(server, args.mask, False), "channel": "red"}}
    wf["16"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["11", 0], "mask": ["15", 0]}}
    wf["17"] = {"class_type": "ImageCompositeMasked", "inputs": {
        "destination": [n["init_image"]["id"], 0], "source": ["8", 0], "x": 0, "y": 0,
        "resize_source": False, "mask": ["15", 0]}}
    wf[n["sampler"]["id"]]["inputs"]["latent_image"] = ["16", 0]
    wf[n["save"]["id"]]["inputs"]["images"] = ["17", 0]


def add_control(wf, n, args, server):
    # ControlNet 1개만 써요 (인수인계 2장: 여러 개 동시 금지). KSampler의 조건을 14번을 거치게 바꿔요.
    wf["12"] = {"class_type": "ControlNetLoader", "inputs": {"control_net_name": args.controlnet}}
    wf["13"] = {"class_type": "LoadImage", "inputs": {"image": upload(server, args.control_image, False)}}
    wf["14"] = {"class_type": "ControlNetApplyAdvanced", "inputs": {
        "positive": [n["positive"]["id"], 0], "negative": [n["negative"]["id"], 0], "control_net": ["12", 0],
        "image": ["13", 0], "strength": args.control_strength, "start_percent": 0.0, "end_percent": 1.0}}
    sampler = wf[n["sampler"]["id"]]["inputs"]
    sampler["positive"], sampler["negative"] = ["14", 0], ["14", 1]


def wait_images(server, prompt_id, timeout_s):
    end = time.time() + timeout_s
    while time.time() < end:
        hist = call(server, f"/history/{prompt_id}")
        if prompt_id in hist:
            outs = hist[prompt_id].get("outputs", {})
            return [img for o in outs.values() for img in o.get("images", [])]
        time.sleep(2)
    raise TimeoutError(f"{timeout_s}초 안에 끝나지 않았어요: {prompt_id}")


def next_free(folder):
    folder.mkdir(parents=True, exist_ok=True)
    i = 1
    while (folder / f"frame_{i:04d}.png").exists():
        i += 1
    return folder / f"frame_{i:04d}.png"


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--ckpt", required=True)
    p.add_argument("--character", required=True)
    p.add_argument("--animation", required=True)
    p.add_argument("--prompt", required=True)
    p.add_argument("--negative", default="text, logo, watermark, blurry, extra limbs")
    p.add_argument("--seed", type=int, default=1)
    p.add_argument("--timeout", type=int, default=600)
    p.add_argument("--init-image")
    p.add_argument("--denoise", type=float, default=0.5)
    p.add_argument("--control-image")
    p.add_argument("--controlnet", default="control_v11p_sd15_openpose_fp16.safetensors")
    p.add_argument("--control-strength", type=float, default=1.0)
    p.add_argument("--mask")
    args = p.parse_args()
    if args.mask and not args.init_image:
        p.error("--mask는 --init-image와 함께 써요")
    cfg = json.loads((HERE / "comfy_config.json").read_text(encoding="utf-8"))
    server = cfg["server"]
    try:
        res = call(server, "/prompt", {"prompt": build(cfg, args), "client_id": str(uuid.uuid4())})
    except urllib.error.HTTPError as e:  # 검증 실패(모델 없음 등)는 400으로 와요
        raise SystemExit(f"/prompt 거부 {e.code}: {e.read().decode()[:800]}")
    for img in wait_images(server, res["prompt_id"], args.timeout):
        target = next_free(OUT_ROOT / args.character / args.animation)
        target.write_bytes(call(server, "/view?" + urllib.parse.urlencode(img)))
        print(target)


if __name__ == "__main__":
    main()
