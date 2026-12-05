"""부품 조립식 캐릭터의 부품 도형을 만들어 parts.json으로 써요 (결정 297).

좌표는 120 x 180 캔버스(위가 0, 발바닥이 180)의 서 있는 자세 기준이에요. 도형 형식은 배경과 같은
VectorRaster.Shape(rect/circle/poly, fill, alpha, points)에 stroke(테두리 두께)와 ink(테두리 색)를 더했어요.
색을 바꾸는 부품(channel이 skin, hair, top, outer, bottom, shoes, accent)은 흰색·회색으로 그리고,
게임에서 Image 색을 곱해 물들여요. channel이 fixed인 부품은 그린 색 그대로예요.
pivot은 부품이 도는 관절 자리예요 (다리는 엉덩이, 팔은 어깨, 머리는 목, 눈은 눈 가운데).
예: python3 -I make_parts.py parts.json
"""
import json
import math
import sys

W, H = 120, 180
BASE, SHADE, DEEP, LINE = "#FFFFFF", "#DCDCDC", "#BDBDBD", "#606060"
STROKE = 1.4
DARK, BLUSH, MOUTH = "#3A2C27", "#EFA49A", "#7A4A40"

# 관절과 단계별 비율. 게임(CharacterRig)과 미리보기가 같은 값을 읽어요. 값은 초안이에요.
RIG = {
    "ground": 180, "ankle": 170, "hip": 128, "hip_dx": 8, "shoulder": 90, "shoulder_dx": 16.5, "neck": 82, "arm_rest": 5,
    "stages": [
        {"name": "elementary", "legs": 0.62, "torso": 0.82, "head": 1.0},
        {"name": "middle", "legs": 0.78, "torso": 0.9, "head": 0.95},
        {"name": "high", "legs": 0.88, "torso": 0.95, "head": 0.9},
        {"name": "university", "legs": 1.0, "torso": 1.0, "head": 0.86},
        {"name": "worker", "legs": 1.0, "torso": 1.0, "head": 0.86},
        {"name": "senior", "legs": 0.94, "torso": 0.98, "head": 0.86},
    ],
}


def flat(points):
    return [round(v, 2) for p in points for v in p]


def poly(points, fill, line=True, alpha=0.0):
    shape = {"kind": "poly", "fill": fill, "points": flat(points)}
    if alpha:
        shape["alpha"] = alpha
    if line:
        shape.update(stroke=STROKE, ink=LINE)
    return shape


def circle(x, y, r, fill, line=True, alpha=0.0):
    shape = {"kind": "circle", "fill": fill, "points": [round(x, 2), round(y, 2), r]}
    if alpha:
        shape["alpha"] = alpha
    if line:
        shape.update(stroke=STROKE, ink=LINE)
    return shape


def arc(cx, cy, rx, ry, start, end, n):
    return [(cx + rx * math.cos(start + (end - start) * i / n), cy + ry * math.sin(start + (end - start) * i / n))
            for i in range(n + 1)]


def ellipse(cx, cy, rx, ry, n=36):
    return arc(cx, cy, rx, ry, 0, 2 * math.pi, n)[:-1]


def bezier(p0, p1, p2, p3, n=10):
    out = []
    for i in range(n + 1):
        t = i / n
        u = 1 - t
        out.append((u ** 3 * p0[0] + 3 * u * u * t * p1[0] + 3 * u * t * t * p2[0] + t ** 3 * p3[0],
                    u ** 3 * p0[1] + 3 * u * u * t * p1[1] + 3 * u * t * t * p2[1] + t ** 3 * p3[1]))
    return out


def path(*segments):
    """점 목록들을 이어 붙여요. 앞 조각의 끝점과 다음 조각의 시작점이 같으면 하나만 남겨요."""
    out = []
    for seg in segments:
        seg = list(seg)
        out.extend(seg[1:] if out and seg and out[-1] == seg[0] else seg)
    return out


def capsule(x1, y1, x2, y2, r, n=8):
    angle = math.atan2(y2 - y1, x2 - x1)
    return (arc(x2, y2, r, r, angle - math.pi / 2, angle + math.pi / 2, n)
            + arc(x1, y1, r, r, angle + math.pi / 2, angle + 3 * math.pi / 2, n))


def rrect(x, y, w, h, r, n=5):
    corners = [(x + w - r, y + r, -math.pi / 2), (x + w - r, y + h - r, 0),
               (x + r, y + h - r, math.pi / 2), (x + r, y + r, math.pi)]
    out = []
    for cx, cy, a in corners:
        out += arc(cx, cy, r, r, a, a + math.pi / 2, n)
    return out


def mirror(points):
    return [(W - x, y) for x, y in reversed(points)]


def ring(cx, cy, rx, ry, width, fill, n=20):
    """테두리만 있는 고리(안경테). 짧은 캡슐을 이어 붙여요 (VectorRaster는 구멍 난 도형을 못 그려요)."""
    points = ellipse(cx, cy, rx, ry, n)
    return [poly(capsule(*points[i], *points[(i + 1) % n], width / 2, 3), fill, line=False) for i in range(n)]


def part(name, channel, pivot, shapes):
    return {"name": name, "channel": channel, "pivot": list(pivot), "shapes": shapes}


# ---------------------------------------------------------------- 다리·신발 (엉덩이 관절, 신발은 발목)
def legs():
    hip, ankle = (60, RIG["hip"]), (60, RIG["ankle"])
    skin = [poly(rrect(54.5, 122, 11, 50, 5), BASE), poly(rrect(59, 126, 6, 44, 3), SHADE, line=False)]
    long_leg = path(bezier((52.5, 120), (52, 140), (53, 160), (53.5, 171)), [(53.5, 171), (66.5, 171)],
                    bezier((66.5, 171), (67, 160), (68, 140), (67.5, 120)))
    pants = [poly(long_leg, BASE), poly([(62, 124), (66.6, 124), (66.2, 169), (63, 169)], SHADE, line=False)]
    jeans = pants + [poly(capsule(56, 148, 56, 166, 0.45, 2), DEEP, line=False),
                     poly(rrect(53.4, 164, 13.2, 7, 2.5), SHADE)]
    shorts = [poly(path(bezier((52, 120), (52, 130), (52.5, 140), (53, 145)), [(53, 145), (67, 145)],
                        bezier((67, 145), (67.5, 140), (68, 130), (68, 120))), BASE),
              poly([(62, 124), (67.2, 124), (67, 143), (63, 143)], SHADE, line=False)]
    sneaker = [poly(path(bezier((53, 167), (51, 174), (51, 180), (56, 180.5)), [(56, 180.5), (72, 180.5)],
                         bezier((72, 180.5), (77, 180.5), (76, 172), (68, 169)), [(68, 169), (53, 167)]), BASE),
               poly(rrect(51.5, 177, 24, 3.8, 1.8), SHADE),
               poly([(58, 170.5), (66, 171), (66.5, 172.6), (58.5, 172.2)], DEEP, line=False)]
    loafer = [poly(path(bezier((53, 168), (51.5, 175), (52, 180), (56, 180.3)), [(56, 180.3), (71, 180.3)],
                        bezier((71, 180.3), (76, 180.3), (74, 173), (67, 170)), [(67, 170), (53, 168)]), BASE),
              poly([(59, 171.5), (67, 172), (67, 173.6), (59, 173.2)], DEEP, line=False)]
    return [
        part("leg_skin", "skin", hip, skin),
        part("leg_pants", "bottom", hip, pants),
        part("leg_jeans", "bottom", hip, jeans),
        part("leg_shorts", "bottom", hip, shorts),
        part("shoe_sneaker", "shoes", ankle, sneaker),
        part("shoe_loafer", "shoes", ankle, loafer),
    ]


# ---------------------------------------------------------------- 팔 (어깨 관절)
def sleeve(bottom, width, cuff):
    left, right = 60 - width / 2, 60 + width / 2
    outline = path(bezier((left, 92), (left - 0.5, bottom - 12), (left, bottom - 5), (left + 0.5, bottom)),
                   [(left + 0.5, bottom), (right - 0.5, bottom)],
                   bezier((right - 0.5, bottom), (right, bottom - 5), (right + 0.5, bottom - 12), (right, 92)),
                   bezier((right, 92), (right - 1.5, 85), (left + 1.5, 85), (left, 92)))
    shapes = [poly(outline, BASE), poly([(62.5, 94), (right - 0.3, 95), (right - 0.6, bottom - 1.5), (62.5, bottom - 1.5)],
                                        SHADE, line=False)]
    if cuff:
        shapes.append(poly(rrect(left + 0.2, bottom - 3.6, width - 0.4, 4, 1.5), SHADE))
    return shapes


def arms():
    shoulder = (60, RIG["shoulder"])
    return [
        part("arm_skin", "skin", shoulder, [poly(capsule(60, 92, 60, 117, 4.4), BASE)]),
        part("hand", "skin", shoulder, [circle(60, 121, 5.4, BASE), poly(ellipse(62, 122.5, 2.4, 2), SHADE, line=False)]),
        part("sleeve_long", "top", shoulder, sleeve(116.5, 12.5, True)),
        part("sleeve_short", "top", shoulder, sleeve(103.5, 13.5, False)),
        part("sleeve_outer", "outer", shoulder, sleeve(118, 14.5, True)),
    ]


# ---------------------------------------------------------------- 몸통 (엉덩이 관절)
def torso_outline(bottom=131):
    half = path(bezier((60, 84), (54, 84), (44, 85), (41, 89)), bezier((41, 89), (39.5, 95), (39.5, 108), (40, 118)),
                [(40, 118), (40.5, bottom), (60, bottom)])
    return half[:-1] + mirror(half)


def torsos():
    hip = (60, RIG["hip"])
    body = torso_outline()
    side_shade = poly([(73, 88), (79.6, 92), (80, 130), (74, 130)], SHADE, line=False)
    neck = [poly(rrect(55, 72, 10, 16, 4), BASE), poly(rrect(55.5, 82, 9, 5, 2), SHADE, line=False)]
    tee = [poly(body, BASE), side_shade, poly(arc(60, 84.5, 7.5, 4.2, 0, math.pi, 12), SHADE)]
    hood = poly(path(bezier((45, 89), (44, 78), (76, 78), (75, 89)), [(75, 89), (45, 89)]), SHADE)
    hoodie = [hood, poly(body, BASE), side_shade,
              poly(path(bezier((50, 85.5), (53, 92), (67, 92), (70, 85.5))), SHADE),
              poly(path(bezier((48, 113), (51, 109), (69, 109), (72, 113)), [(72, 113), (74, 125), (46, 125)]), SHADE),
              poly(rrect(40.6, 125.5, 38.8, 5.5, 2), SHADE)]
    strings = [poly(capsule(56, 90, 55.5, 103, 0.7, 3), "#F4F1EC", line=False),
               poly(capsule(64, 90, 64.5, 103, 0.7, 3), "#F4F1EC", line=False),
               circle(55.5, 103.6, 1.2, "#F4F1EC", line=False), circle(64.5, 103.6, 1.2, "#F4F1EC", line=False)]
    collar = [poly([(51.5, 83.5), (60, 90), (56, 93), (49.5, 87)], BASE), poly(mirror([(51.5, 83.5), (60, 90), (56, 93), (49.5, 87)]), BASE)]
    shirt = [poly(body, BASE), side_shade, poly(rrect(59.6, 88, 0.9, 42, 0.4), DEEP, line=False)] + [
        circle(61.9, 98 + 10 * i, 0.9, DEEP, line=False) for i in range(3)] + collar
    knit = [poly(body, BASE), side_shade, poly(arc(60, 84.5, 8, 4.6, 0, math.pi, 12), SHADE),
            poly(rrect(40.6, 125, 38.8, 6, 2.5), SHADE)]
    hips_pants = [poly(path(bezier((41, 120), (40.5, 126), (41, 132), (42, 136)), [(42, 136), (78, 136)],
                            bezier((78, 136), (79, 132), (79.5, 126), (79, 120))), BASE),
                  poly(rrect(41, 120, 38, 3.6, 1), SHADE)]
    skirt = [poly(path([(41, 119), (79, 119)], bezier((79, 119), (82, 128), (85, 138), (87, 148)),
                       bezier((87, 148), (70, 151.5), (50, 151.5), (33, 148)),
                       bezier((33, 148), (35, 138), (38, 128), (41, 119))), BASE),
             poly([(48, 124), (50, 124), (45, 149.5), (43, 149.5)], SHADE, line=False),
             poly([(70, 124), (72, 124), (77, 149.5), (75, 149.5)], SHADE, line=False),
             poly(rrect(41, 119, 38, 4, 1), SHADE)]
    return [
        part("neck", "skin", hip, neck),
        part("top_tee", "top", hip, tee),
        part("top_hoodie", "top", hip, hoodie),
        part("hoodie_strings", "fixed", hip, strings),
        part("top_shirt", "top", hip, shirt),
        part("top_knit", "top", hip, knit),
        part("hips_pants", "bottom", hip, hips_pants),
        part("hips_skirt", "bottom", hip, skirt),
    ]


def outers():
    hip = (60, RIG["hip"])
    left = path(bezier((52, 83), (45, 84), (40.5, 87), (39.5, 93)), bezier((39.5, 93), (39, 108), (39, 122), (39.5, 132)),
                [(39.5, 132), (57.5, 132), (57.5, 101), (52, 83)])
    lapel = [(52, 83), (57.5, 101), (54.5, 104), (48, 92)]
    vest_shape = path([(46, 89), (54, 92), (60, 112), (66, 92), (74, 89)],
                      bezier((74, 89), (79, 96), (79.5, 118), (79.5, 131)), [(79.5, 131), (40.5, 131)],
                      bezier((40.5, 131), (40.5, 118), (41, 96), (46, 89)))
    vest = [poly(vest_shape, BASE), poly([(72, 92), (79, 97), (79.5, 130), (73, 130)], SHADE, line=False),
            circle(61.5, 118, 1.1, DEEP, line=False), circle(61.5, 125, 1.1, DEEP, line=False)]
    blazer = [poly(left, BASE), poly(mirror(left), BASE), poly(lapel, SHADE), poly(mirror(lapel), SHADE),
              poly(rrect(43, 112, 9, 2.2, 1), DEEP, line=False), circle(59, 116, 1.2, DEEP, line=False),
              circle(59, 124, 1.2, DEEP, line=False)]
    coat_l = path(bezier((52, 83), (45, 84), (40, 87), (39, 93)), bezier((39, 93), (38, 120), (37, 140), (37, 158)),
                  [(37, 158), (59, 158), (59, 101), (52, 83)])
    coat = [poly(coat_l, BASE), poly(mirror(coat_l), BASE), poly(lapel, SHADE), poly(mirror(lapel), SHADE),
            poly(rrect(43, 128, 11, 8, 1.5), SHADE), poly(rrect(66, 128, 11, 8, 1.5), SHADE),
            poly(rrect(67, 98, 8, 6, 1.2), SHADE)]
    cardigan = [poly(left, BASE), poly(mirror(left), BASE), poly(rrect(39.6, 126, 17.8, 6, 2), SHADE),
                poly(rrect(62.6, 126, 17.8, 6, 2), SHADE)] + [circle(55.5, 100 + 8 * i, 1.1, DEEP, line=False)
                                                              for i in range(4)]
    apron = [poly(path([(48, 97), (72, 97)], bezier((72, 97), (74, 120), (76, 140), (77, 150)), [(77, 150), (43, 150)],
                       bezier((43, 150), (44, 140), (46, 120), (48, 97))), BASE),
             poly(rrect(52, 117, 16, 10, 2), SHADE),
             poly(capsule(49.5, 97, 54, 84, 1.1, 3), BASE, line=False), poly(capsule(70.5, 97, 66, 84, 1.1, 3), BASE, line=False)]
    return [
        part("outer_vest", "outer", hip, vest),
        part("outer_blazer", "outer", hip, blazer),
        part("outer_coat", "outer", hip, coat),
        part("outer_cardigan", "outer", hip, cardigan),
        part("outer_apron", "outer", hip, apron),
    ]


def accents():
    hip = (60, RIG["hip"])
    tie = [poly([(57.5, 87), (62.5, 87), (61.5, 91), (58.5, 91)], BASE),
           poly([(58.5, 91), (61.5, 91), (63.5, 110), (60, 114), (56.5, 110)], BASE),
           poly([(60, 93), (61, 93), (62.6, 109), (60.5, 111.5)], SHADE, line=False)]
    ribbon = [poly([(60, 89), (51.5, 84.5), (50.5, 93.5)], BASE), poly([(60, 89), (68.5, 84.5), (69.5, 93.5)], BASE),
              poly([(58.6, 90), (55, 98.5), (58.2, 97.5)], BASE), poly([(61.4, 90), (65, 98.5), (61.8, 97.5)], BASE),
              circle(60, 89, 2.4, BASE)]
    return [part("accent_tie", "accent", hip, tie), part("accent_ribbon", "accent", hip, ribbon)]


# ---------------------------------------------------------------- 머리·얼굴 (목 관절, 눈은 눈 가운데)
def heads():
    neck = (60, RIG["neck"])
    face_outline = path(bezier((60, 25), (78, 25), (89, 36), (89, 53)), bezier((89, 53), (89, 69), (77, 80), (60, 80)),
                        bezier((60, 80), (43, 80), (31, 69), (31, 53)), bezier((31, 53), (31, 36), (42, 25), (60, 25)))
    head = [poly(ellipse(32.5, 57, 4.8, 6), BASE), poly(ellipse(87.5, 57, 4.8, 6), BASE),
            poly(face_outline, BASE)]
    cheeks = [poly(ellipse(44.5, 65, 5, 2.8), BLUSH, line=False, alpha=0.5),
              poly(ellipse(75.5, 65, 5, 2.8), BLUSH, line=False, alpha=0.5)]
    smile = path(bezier((56.5, 67.5), (58, 70.4), (62, 70.4), (63.5, 67.5)), bezier((63.5, 67.5), (62, 69.1), (58, 69.1), (56.5, 67.5)))
    eyes = [poly(ellipse(49, 57, 3.1, 4.1), DARK, line=False), poly(ellipse(71, 57, 3.1, 4.1), DARK, line=False),
            circle(50.1, 55.3, 1.15, "#FFFFFF", line=False), circle(72.1, 55.3, 1.15, "#FFFFFF", line=False)]
    brows = [poly(capsule(45.5, 48.6, 52.5, 47.7, 1.0, 3), DEEP, line=False),
             poly(capsule(67.5, 47.7, 74.5, 48.6, 1.0, 3), DEEP, line=False)]
    return [
        part("head", "skin", neck, head),
        part("face", "fixed", neck, cheeks + [poly(smile, MOUTH, line=False)]),
        part("face_tired", "fixed", neck, cheeks + [poly(capsule(57, 69, 63, 68.6, 0.8, 3), MOUTH, line=False)]),
        part("eyes", "fixed", (60, 57), eyes),
        part("brows", "hair", neck, brows),
    ]


def hair():
    neck = (60, RIG["neck"])
    crown = bezier((30, 54), (28, 30), (44, 19), (60, 19)) + bezier((60, 19), (76, 19), (92, 30), (90, 54))[1:]

    def fringe(*tips):
        """정수리 곡선 + 이마를 덮는 앞머리. 끝점(오른쪽에서 왼쪽으로) 사이를 아래로 둥글게 이어요."""
        edge = [(89, 50)] + list(tips) + [(31, 50)]
        out = list(crown)
        for (x1, y1), (x2, y2) in zip(edge, edge[1:]):
            sag = 2.2 + abs(x1 - x2) * 0.12
            out += bezier((x1, y1), (x1 - (x1 - x2) * 0.3, y1 + sag), (x2 + (x1 - x2) * 0.3, y2 + sag), (x2, y2), 6)[1:]
        return out

    shade_top = poly(path(bezier((44, 24.5), (52, 21.5), (68, 21.5), (76, 24.5)), [(76, 24.5), (70, 26.5), (50, 26.5)]),
                     SHADE, line=False)
    short = fringe((84, 42), (74, 40), (64, 41), (54, 39), (44, 41), (36, 44))
    side = fringe((85, 39), (74, 36), (62, 39), (51, 42), (42, 45), (35, 48))
    straight = fringe((82, 42), (71, 42.5), (60, 42), (49, 42.5), (38, 42))
    long_front = fringe((84, 46), (74, 39), (63, 35.5), (55, 40), (46, 44), (38, 46))
    bob_side = path(bezier((31, 46), (29, 56), (29, 66), (31, 73)), bezier((31, 73), (33, 74), (36, 73), (37, 71)),
                    bezier((37, 71), (35.5, 62), (35.5, 54), (36, 46)))
    long_side = path(bezier((30.5, 48), (28.5, 62), (28.5, 76), (30, 88)), bezier((30, 88), (32, 89.5), (35, 89), (36.5, 87)),
                     bezier((36.5, 87), (35, 74), (35, 60), (35.5, 48)))
    bob_sides = [poly(bob_side, BASE), poly(mirror(bob_side), BASE)]
    long_sides = [poly(long_side, BASE), poly(mirror(long_side), BASE)]
    senior = path(bezier((31, 62), (28, 46), (35, 35), (45, 32)), [(45, 32), (47, 38), (39, 45), (37, 62)])
    curls = [circle(60 + 27 * math.cos(a), 41 + 21 * math.sin(a), 8.5, BASE)
             for a in [math.pi * (1 + i / 7) for i in range(8)]]
    back_round = path(bezier((28, 56), (24, 22), (96, 22), (92, 56)), [(92, 56), (93, 74), (27, 74)])
    back_long = path(bezier((28, 56), (24, 20), (96, 20), (92, 56)), bezier((92, 56), (95, 80), (94, 100), (90, 112)),
                     [(90, 112), (30, 112)], bezier((30, 112), (26, 100), (25, 80), (28, 56)))
    pony = path(bezier((86, 36), (100, 34), (104, 56), (99, 78)), bezier((99, 78), (97, 86), (92, 88), (91, 80)),
                bezier((91, 80), (96, 64), (94, 48), (86, 42)))
    return [
        part("hair_short", "hair", neck, [poly(short, BASE), shade_top]),
        part("hair_side", "hair", neck, [poly(side, BASE), shade_top]),
        part("hair_bob", "hair", neck, [poly(straight, BASE)] + bob_sides + [shade_top]),
        part("hair_long", "hair", neck, [poly(long_front, BASE)] + long_sides + [shade_top]),
        part("hair_senior", "hair", neck, [poly(senior, BASE), poly(mirror(senior), BASE)]),
        part("hair_curly", "hair", neck, curls + [poly(straight, BASE)]),
        part("hairback_round", "hair", neck, [poly(back_round, BASE)]),
        part("hairback_long", "hair", neck, [poly(back_long, BASE), poly(rrect(59.6, 90, 0.9, 21, 0.4), SHADE, line=False)]),
        part("hairback_pony", "hair", neck, [poly(pony, BASE), circle(88, 38.5, 4, SHADE)]),
        part("hairback_bun", "hair", neck, [circle(60, 18, 9, BASE)]),
    ]


# ---------------------------------------------------------------- 소품
def props():
    neck, hip, shoulder = (60, RIG["neck"]), (60, RIG["hip"]), (60, RIG["shoulder"])
    frame, tube = "#3B3B3B", "#4A4F57"
    glasses = ring(49, 57, 6.4, 5.4, 1.3, frame) + ring(71, 57, 6.4, 5.4, 1.3, frame) + [
        poly(capsule(55.4, 56, 64.6, 56, 0.65, 3), frame, line=False),
        poly(ellipse(49, 57, 5.6, 4.6), "#DCEBF2", line=False, alpha=0.25),
        poly(ellipse(71, 57, 5.6, 4.6), "#DCEBF2", line=False, alpha=0.25)]
    beret = [poly(path(bezier((34, 32), (34, 14), (86, 12), (88, 28)), bezier((88, 28), (80, 34), (44, 36), (34, 32))),
                  "#B8574E"), circle(64, 13, 2.2, "#8E3F38")]
    steth = [poly(capsule(50, 86, 49, 104, 1.1, 3), tube, line=False), poly(capsule(70, 86, 71, 104, 1.1, 3), tube, line=False),
             poly(capsule(49, 104, 52, 112, 1.1, 3), tube, line=False), poly(capsule(52, 112, 60, 115, 1.1, 3), tube, line=False),
             circle(71, 107, 3.2, "#C9CED6"), circle(71, 107, 1.6, "#9AA2AD", line=False)]
    badge = [poly(capsule(52, 86, 59, 104, 0.8, 3), "#3E7C86", line=False),
             poly(capsule(68, 86, 61, 104, 0.8, 3), "#3E7C86", line=False),
             poly(rrect(55, 103, 10, 13, 1.5), "#FFFFFF"), poly(rrect(55, 103, 10, 3.5, 1.2), "#3E7C86", line=False),
             poly(rrect(57, 108.5, 6, 1.2, 0.5), "#9AA2AD", line=False)]
    backpack = [poly(rrect(34, 91, 52, 41, 9), "#5E7F73"), poly(rrect(36, 120, 48, 9, 3), "#4F6C61", line=False)]
    straps = [poly(capsule(46, 87, 46, 117, 1.8, 3), "#4F6C61", line=False),
              poly(capsule(74, 87, 74, 117, 1.8, 3), "#4F6C61", line=False)]
    laptop = [poly(rrect(45, 110, 30, 20, 2.2), "#C3C9D1"), poly(rrect(45, 110, 30, 3, 1.2), "#A8B0BA", line=False),
              circle(60, 120.5, 1.6, "#E4E7EB", line=False)]
    book = [poly(rrect(48, 107, 21, 26, 2), "#7A5A45"), poly(rrect(66.5, 108.5, 2, 23, 0.8), "#F1E9DA", line=False),
            poly(rrect(50.5, 114, 12, 2, 0.8), "#D9C7A8", line=False)]
    return [
        part("glasses", "fixed", neck, glasses),
        part("beret", "fixed", neck, beret),
        part("stethoscope", "fixed", hip, steth),
        part("badge", "fixed", hip, badge),
        part("backpack", "fixed", hip, backpack),
        part("backpack_straps", "fixed", hip, straps),
        part("laptop", "fixed", shoulder, laptop),
        part("book", "fixed", shoulder, book),
    ]


def build():
    every = legs() + arms() + torsos() + outers() + accents() + heads() + hair() + props()
    names = [p["name"] for p in every]
    assert len(names) == len(set(names)), "부품 이름이 겹쳐요"
    return {"width": W, "height": H, "rig": RIG, "parts": every}


def main(argv):
    out = argv[1] if len(argv) > 1 else "parts.json"
    data = build()
    with open(out, "w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, separators=(",", ":"))
    print(out, len(data["parts"]), "parts")


if __name__ == "__main__":
    main(sys.argv)
