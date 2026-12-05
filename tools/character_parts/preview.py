"""parts.json과 outfits.json으로 캐릭터를 조립해 한 장에 그려 봐요 (Unity 없이 모습 확인용).

조립 규칙(관절 위치, 단계 비율, 그리는 순서)은 Assets/_Project/Scripts/UI/Kit/CharacterRig.cs와 같아야 해요.
예: ~/AI/sprite-tools-venv/bin/python -I preview.py parts.json ../../Assets/_Project/Data/Outfits/outfits.json out.png
"""
import json
import math
import sys

from PIL import Image, ImageChops, ImageDraw

SS = 4  # 캔버스 1단위 = 4픽셀
BACK_SHADE = (0.93, 0.93, 0.94)


def hex_rgb(value):
    value = value.lstrip("#")
    return tuple(int(value[i:i + 2], 16) for i in (0, 2, 4))


def render_part(part, size):
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    for shape in part["shapes"]:
        layer = Image.new("RGBA", size, (0, 0, 0, 0))
        draw = ImageDraw.Draw(layer)
        p = shape["points"]
        fill = hex_rgb(shape["fill"]) + (255,)
        ink = hex_rgb(shape["ink"]) + (255,) if shape.get("stroke") else None
        width = max(1, round(shape.get("stroke", 0) * SS))
        if shape["kind"] == "circle":
            x, y, r = (v * SS for v in p)
            draw.ellipse([x - r, y - r, x + r, y + r], fill=fill)
            if ink:
                draw.ellipse([x - r - width / 2, y - r - width / 2, x + r + width / 2, y + r + width / 2],
                             outline=ink, width=width)
        else:
            points = [(p[i] * SS, p[i + 1] * SS) for i in range(0, len(p), 2)]
            draw.polygon(points, fill=fill)
            if ink:
                draw.line(points + [points[0]], fill=ink, width=width, joint="curve")
        alpha = shape.get("alpha", 0) or 1
        if alpha < 1:
            layer.putalpha(layer.getchannel("A").point(lambda a: int(a * alpha)))
        img.alpha_composite(layer)
    return img


def tint(img, color, shade=(1, 1, 1)):
    r, g, b = hex_rgb(color) if color else (255, 255, 255)
    solid = Image.new("RGBA", img.size, (int(r * shade[0]), int(g * shade[1]), int(b * shade[2]), 255))
    out = ImageChops.multiply(img, solid)
    out.putalpha(img.getchannel("A"))
    return out


def rotate(point, degrees):
    """화면 기준 반시계(+) 회전. 좌표는 아래가 +y예요."""
    c, s = math.cos(math.radians(degrees)), math.sin(math.radians(degrees))
    return point[0] * c + point[1] * s, -point[0] * s + point[1] * c


def place(pivot, joint, scale, degrees, point):
    """부품 좌표의 점이 화면 어디에 오는지 (pivot을 joint에 두고 scale, 회전)."""
    local = ((point[0] - pivot[0]) * scale[0], (point[1] - pivot[1]) * scale[1])
    dx, dy = rotate(local, degrees)
    return joint[0] + dx, joint[1] + dy


def draw_part(canvas, img, pivot, joint, scale, degrees):
    c, s = math.cos(math.radians(degrees)), math.sin(math.radians(degrees))
    px, py = pivot[0] * SS, pivot[1] * SS
    jx, jy = joint[0] * SS, joint[1] * SS
    a, b = c / scale[0], -s / scale[0]
    d, e = s / scale[1], c / scale[1]
    data = (a, b, px - (a * jx + b * jy), d, e, py - (d * jx + e * jy))
    canvas.alpha_composite(img.transform(canvas.size, Image.AFFINE, data, resample=Image.BICUBIC))


def layers(look, outfit, catalog):
    """그리는 순서대로 (부품 이름, 물들일 칸, 몸 위치, 뒤쪽 여부)."""
    style = next(h for h in catalog["hairstyles"] if h["id"] == look["hair"])
    long_sleeve = outfit.get("top") in ("hoodie", "shirt", "knit")
    sleeves = ["sleeve_long" if long_sleeve else "sleeve_short"]
    if outfit.get("outer") in ("blazer", "coat", "cardigan"):
        sleeves.append("sleeve_outer")
    legs = {"pants": ["leg_pants"], "jeans": ["leg_jeans"], "shorts": ["leg_skin", "leg_shorts"],
            "skirt": ["leg_skin"]}[outfit["bottom"]]
    hips = "hips_skirt" if outfit["bottom"] == "skirt" else "hips_pants"
    props = outfit.get("props", [])
    out = []
    if style["back"]:
        out.append((style["back"], "hair", "head", False))
    if "backpack" in props:
        out.append(("backpack", None, "torso", False))
    arm = ["arm_skin"] + sleeves + ["hand"]
    out += [(p, None, "leg_back", True) for p in legs] + [("shoe_" + outfit["shoes"], "shoes", "shoe_back", True)]
    out += [(p, None, "leg_front", False) for p in legs] + [("shoe_" + outfit["shoes"], "shoes", "shoe_front", False)]
    out += [(hips, "bottom", "torso", False), ("neck", "skin", "torso", False), ("top_" + outfit["top"], "top", "torso", False)]
    if outfit["top"] == "hoodie":
        out.append(("hoodie_strings", None, "torso", False))
    if outfit.get("outer"):
        out.append(("outer_" + outfit["outer"], "outer", "torso", False))
    if outfit.get("accent"):
        out.append(("accent_" + outfit["accent"], "accent", "torso", False))
    out += [(p, None, "torso", False) for p in ("stethoscope", "badge") if p in props]
    if "backpack" in props:
        out.append(("backpack_straps", None, "torso", False))
    out += [(p, None, "arm_back", True) for p in arm]
    out += [("head", "skin", "head", False), ("face", None, "head", False), ("eyes", None, "eyes", False),
            ("brows", "hair", "head", False), (style["front"], "hair", "head", False)]
    out += [(p, None, "head", False) for p in ("glasses", "beret") if p in props or (p == "glasses" and look.get("glasses"))]
    out += [(p, None, "arm_front", False) for p in arm]
    if outfit.get("held"):
        out.append((outfit["held"], None, "arm_front", False))
    return out


def channel_color(name, channel, part, look, outfit):
    channel = channel or part["channel"]
    if channel == "skin":
        return look["skin"]
    if channel == "hair":
        return look["hair_color"]
    if channel == "fixed":
        return None
    return outfit["colors"].get(channel) or outfit["colors"].get("top")


def joints(rig, stage, pose):
    s = next(x for x in rig["stages"] if x["name"] == stage)
    torso, legs, head = s["torso"], s["legs"], s["head"]
    hip_y = rig["ankle"] - (rig["ankle"] - rig["hip"]) * legs - pose.get("bob", 0)
    hip = (60, hip_y)
    t_pivot = (60, rig["hip"])
    t_rot = pose.get("torso", 0)
    t_scale = (torso, torso * pose.get("breath", 1))

    def on_torso(point):
        return place(t_pivot, hip, t_scale, t_rot, point)

    j = {"torso": (t_pivot, hip, t_scale, t_rot)}
    for side, sign, leg_key, lift_key in (("back", -1, "leg_b", "lift_b"), ("front", 1, "leg_f", "lift_f")):
        leg_joint = (60 + sign * rig["hip_dx"] * torso, hip_y)
        leg_scale = (torso, legs * (1 - pose.get(lift_key, 0)))
        rot = pose.get(leg_key, 0)
        j["leg_" + side] = (t_pivot, leg_joint, leg_scale, rot)
        ankle = place(t_pivot, leg_joint, leg_scale, rot, (60, rig["ankle"]))
        j["shoe_" + side] = ((60, rig["ankle"]), ankle, (torso, torso), rot)
        shoulder = on_torso((60 + sign * rig["shoulder_dx"], rig["shoulder"]))
        rest = sign * rig["arm_rest"]
        j["arm_" + side] = ((60, rig["shoulder"]), shoulder, (torso, torso), t_rot + rest + pose.get("arm_" + side[0], 0))
    neck = on_torso((60, rig["neck"]))
    h_rot = t_rot + pose.get("head", 0)
    j["head"] = ((60, rig["neck"]), neck, (head, head), h_rot)
    eye = place((60, rig["neck"]), neck, (head, head), h_rot, (60, 57))
    j["eyes"] = ((60, 57), eye, (head, head * pose.get("blink", 1)), h_rot)
    return j


def character(parts, rendered, catalog, rig, look, outfit, stage, pose, size):
    canvas = Image.new("RGBA", size, (0, 0, 0, 0))
    where = joints(rig, stage, pose)
    for name, channel, slot, back in layers(look, outfit, catalog):
        part = parts[name]
        img = tint(rendered[name], channel_color(name, channel, part, look, outfit), BACK_SHADE if back else (1, 1, 1))
        pivot, joint, scale, rot = where[slot]
        draw_part(canvas, img, pivot, joint, scale, rot)
    return canvas


def main(argv):
    data = json.load(open(argv[1], encoding="utf-8"))
    catalog = json.load(open(argv[2], encoding="utf-8"))
    out = argv[3]
    size = (data["width"] * SS, data["height"] * SS)
    parts = {p["name"]: p for p in data["parts"]}
    rendered = {name: render_part(p, size) for name, p in parts.items()}
    outfits = {o["id"]: o for o in catalog["outfits"]}
    looks = [
        ("elementary", {"skin": "#F1CBAF", "hair": "short", "hair_color": "#3F2E25"}, "kid_play", {}),
        ("elementary", {"skin": "#E5B693", "hair": "pony", "hair_color": "#2E241F"}, "kid_play_skirt", {}),
        ("middle", {"skin": "#F7DCC9", "hair": "side", "hair_color": "#2E241F"}, "middle_uniform", {}),
        ("middle", {"skin": "#F1CBAF", "hair": "bob", "hair_color": "#5A4030"}, "middle_uniform_skirt", {}),
        ("high", {"skin": "#E5B693", "hair": "curly", "hair_color": "#3F2E25"}, "science_uniform", {}),
        ("high", {"skin": "#F7DCC9", "hair": "long", "hair_color": "#2E241F"}, "foreign_uniform_skirt", {}),
        ("worker", {"skin": "#F1CBAF", "hair": "short", "hair_color": "#2B2B30"}, "job_developer", {}),
        ("worker", {"skin": "#D19C76", "hair": "long", "hair_color": "#3F2E25"}, "job_office", {}),
        ("worker", {"skin": "#F7DCC9", "hair": "side", "hair_color": "#5A4030"}, "shop_doctor", {}),
        ("high", {"skin": "#F1CBAF", "hair": "bob", "hair_color": "#2E241F"}, "arts_uniform", {}),
        ("senior", {"skin": "#E5B693", "hair": "senior", "hair_color": "#B9B4AE"}, "senior_cardigan", {}),
        ("senior", {"skin": "#F1CBAF", "hair": "bun", "hair_color": "#D6D2CC", "glasses": True}, "senior_cardigan", {}),
        ("elementary", {"skin": "#F1CBAF", "hair": "short", "hair_color": "#3F2E25"}, "kid_play",
         {"leg_b": 18, "leg_f": -18, "arm_b": -16, "arm_f": 16, "bob": 2, "torso": -2}),
        ("worker", {"skin": "#F1CBAF", "hair": "short", "hair_color": "#2B2B30"}, "job_developer",
         {"leg_b": -18, "leg_f": 18, "arm_b": 14, "arm_f": -10, "bob": 2, "torso": -2, "blink": 0.15}),
    ]
    cols = 7
    rows = math.ceil(len(looks) / cols)
    sheet = Image.new("RGBA", (size[0] * cols, size[1] * rows), (238, 234, 226, 255))
    for i, (stage, look, outfit, pose) in enumerate(looks):
        img = character(parts, rendered, catalog, data["rig"], look, outfits[outfit], stage, pose, size)
        sheet.alpha_composite(img, ((i % cols) * size[0], (i // cols) * size[1]))
    sheet.thumbnail((1960, 1200))
    sheet.save(out)
    print(out)


if __name__ == "__main__":
    main(sys.argv)
