using UnityEngine;

namespace NthLife.UI
{
    // 머리: 얼굴(눈·눈썹·볼·입·안경)과 머리카락·베레모 (결정 305).
    // 앞모습은 얼굴이 오른쪽으로 한 점 쏠린 3/4 모습이에요. 뒷모습은 머리카락만 보여요.
    public sealed partial class PixelFigure
    {
        private static readonly Color32 s_ink = new Color32(0x2B, 0x1F, 0x1D, 255);
        private static readonly Color32 s_mouth = new Color32(0x8C, 0x4A, 0x44, 255);

        private static readonly Color32 s_iris = new Color32(0x6B, 0x4A, 0x3E, 255);
        private static readonly Color32 s_circle = new Color32(0x7A, 0x5C, 0x86, 255);
        private static readonly Color32 s_flame = new Color32(0xE4, 0x57, 0x2E, 255);
        private static readonly Color32 s_flameCore = new Color32(0xFF, 0xC8, 0x3D, 255);

        private int EyeY => Mathf.RoundToInt(_cy - _ry * 0.02f);
        private int EyeGap => Mathf.RoundToInt(_rx * 0.3f);
        private int EyeLeft => Cx - EyeGap + 1;
        private int EyeRight => Cx + EyeGap + 1;

        private void Head()
        {
            _c.Ellipse(Cx, _cy, _rx, _ry, Dark(_look.Skin));
            _c.Ellipse(Cx - 1f, _cy - 0.6f, _rx - 1.2f, _ry - 0.6f, _look.Skin);
            if (!_pose.Back)
            {
                Face();
            }
            else
            {
                ChinShade();
            }
        }

        // ---- 얼굴 ----------------------------------------------------------------------------

        private void Face()
        {
            int y = EyeY;
            Color32 blush = PixelCanvas.Mix(_look.Skin, new Color32(0xF0, 0x6C, 0x7C, 255), 0.55f);
            if (_look.Glasses && _pose.Lying == 0) // 잘 때는 안경을 벗어요
            {
                Glasses(y);
            }

            foreach (int x in new[] { EyeLeft, EyeRight })
            {
                Eye(x, y);
                _c.Rect(x, y - 3 + (_pose.Tired ? 1 : 0), 3, 1, _look.Brow);
                _c.Rect(x - 1, y + 4, 3, 1, blush);
                MoodEye(x, y); // 다크서클이 볼터치를 덮어요
            }

            Mouth(y + 6);
        }

        // 독기는 눈에 불꽃, 번아웃은 눈 밑 다크서클이에요 (게시판 3-4-1·2).
        private void MoodEye(int x, int y)
        {
            if (_pose.Mood == FaceMood.DarkCircles)
            {
                _c.Rect(x, y + 4, 3, 1, s_circle);
            }
            else if (_pose.Mood == FaceMood.Fire && _pose.Eyes == 0)
            {
                _c.Rect(x, y + 1, 3, 2, s_flame);
                _c.Set(x + 1, y, s_flame);
                _c.Set(x + 1, y + 2, s_flameCore);
            }
        }

        // 눈: 가로 3×세로 4 큰 눈. 위는 진하고 아래는 밝은 갈색이고, 하이라이트가 두 점이에요.
        // 졸리면 반쯤 감기고, 감으면 가로줄이에요.
        private void Eye(int x, int y)
        {
            switch (Mathf.Max(_pose.Eyes, _pose.Tired ? 1 : 0))
            {
                case 2:
                    _c.Rect(x, y + 3, 3, 1, s_ink);
                    break;
                case 1:
                    _c.Rect(x, y + 2, 3, 2, s_ink);
                    _c.Set(x, y + 2, s_white);
                    break;
                default:
                    OpenEye(x, y);
                    break;
            }

            if (_pose.Tired)
            {
                _c.Rect(x, y + 4, 3, 1, Dark(_look.Skin));
            }
        }

        private void OpenEye(int x, int y)
        {
            _c.Rect(x + 1, y, 2, 1, s_ink);
            _c.Rect(x, y + 1, 3, 2, s_ink);
            _c.Rect(x, y + 3, 3, 1, s_iris);
            _c.Set(x, y + 1, s_white);
            _c.Set(x + 2, y + 3, PixelCanvas.Mix(s_iris, s_white, 0.6f));
        }

        // 뒤를 볼 때 목덜미 그림자.
        private void ChinShade()
        {
            _c.Rect(Cx - 3, Mathf.RoundToInt(_cy + _ry) - 1, 6, 1, Dark(_look.Skin));
        }

        private void Mouth(int y)
        {
            int x = Cx + 1;
            if (_pose.Tired)
            {
                _c.Rect(x, y, 3, 1, s_mouth);
                return;
            }

            _c.Set(x, y, s_mouth);
            _c.Set(x + 2, y, s_mouth);
            _c.Set(x + 1, y + 1, s_mouth);
        }

        // 안경: 눈보다 한 칸 큰 밝은 알 + 가는 테. 눈은 알 위에 그려서 선글라스처럼 까맣게 보이지 않아요.
        private void Glasses(int y)
        {
            Color32 c = _look.GlassesColor;
            Color32 lens = Light(_look.Skin);
            foreach (int x in new[] { EyeLeft, EyeRight })
            {
                _c.Rect(x - 1, y - 1, 5, 5, lens);
                Frame(x - 1, y - 1, 5, 5, c);
            }

            _c.Rect(EyeLeft + 4, y, EyeRight - EyeLeft - 5, 1, c);
        }

        private void Frame(int x, int y, int w, int h, Color32 c)
        {
            _c.Rect(x, y, w, 1, c);
            _c.Rect(x, y + h - 1, w, 1, c);
            _c.Rect(x, y, 1, h, c);
            _c.Rect(x + w - 1, y, 1, h, c);
        }

        // ---- 머리카락 ------------------------------------------------------------------------

        // 몸 뒤에 깔리는 머리카락(앞모습). 뒷모습에서는 몸 앞으로 늘어져서 HairFront에서 그려요.
        private void HairBehind()
        {
            if (!_pose.Back)
            {
                HairTail();
            }
        }

        private void HairFront()
        {
            if (_pose.Back)
            {
                HairTail();
            }

            if (_look.HairStyle != null)
            {
                HairCap();
                Tuft();
            }

            if (_look.Beret)
            {
                _c.Ellipse(Cx + 1, _cy - _ry * 0.75f, _rx * 0.85f, 3f, _look.BeretColor);
                _c.Set(Cx + 1, Mathf.RoundToInt(_cy - _ry * 0.75f) - 3, Dark(_look.BeretColor));
            }
        }

        private void HairCap()
        {
            Color32 hair = _look.Hair;
            float grow = _look.HairStyle == "hair_curly" ? 1.3f : 0.7f;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    float dx = (x + 0.5f - Cx) / (_rx + grow);
                    float dy = (y + 0.5f - _cy) / (_ry + grow);
                    float ny = (y + 0.5f - _cy) / _ry;
                    if (dx * dx + dy * dy <= 1f && ny < Limit(dx * (_rx + grow) / _rx) && Fluff(x, y, dx, dy))
                    {
                        _c.Set(x, y, HairTone(dx, ny, hair));
                    }
                }
            }
        }

        // 곱슬은 가장자리를 들쭉날쭉하게 깎아요.
        private bool Fluff(int x, int y, float dx, float dy)
        {
            bool edge = dx * dx + dy * dy > 0.82f;
            return !(edge && _look.HairStyle == "hair_curly" && ((x + y / 2) & 1) == 1);
        }

        // 머리카락이 어디까지 내려오는지 (-1은 정수리, +1은 턱). 앞모습은 앞머리선, 뒷모습은 목덜미예요.
        private float Limit(float dx)
        {
            float ad = Mathf.Abs(dx);
            if (_pose.Back)
            {
                return BackLimit();
            }

            switch (_look.HairStyle)
            {
                case "hair_side":
                    return ad > 0.85f ? 0.3f : -0.45f + dx * 0.35f + Bang(dx);
                case "hair_bob":
                    return ad > 0.72f ? 0.75f : -0.32f + Bang(dx);
                case "hair_long":
                    return ad > 0.75f ? 0.95f : -0.32f + Bang(dx);
                case "hair_senior":
                    return ad > 0.7f ? 0.05f : -0.85f;
                case "hair_curly":
                    return ad > 0.8f ? 0.3f : -0.2f;
                default:
                    return ad > 0.85f ? 0.3f : -0.34f + Bang(dx);
            }
        }

        // 앞머리 끝이 삐죽삐죽 내려오는 정도 (0~0.2). 가운데가 가장 길어요.
        private static float Bang(float dx)
        {
            float wave = Mathf.Abs(Mathf.Repeat(dx * 2.6f, 1f) - 0.5f) * 2f;
            return (1f - Mathf.Abs(dx)) * 0.2f * wave;
        }

        // 정수리에 삐죽 올라온 머리카락 한 가닥 (귀여운 느낌).
        private void Tuft()
        {
            if (_pose.Back || _look.HairStyle == "hair_senior" || _look.Beret)
            {
                return;
            }

            int top = Mathf.RoundToInt(_cy - _ry - 0.7f);
            _c.Set(Cx + 1, top - 1, _look.Hair);
            _c.Set(Cx + 2, top - 2, _look.Hair);
            _c.Set(Cx + 2, top - 1, Dark(_look.Hair));
        }

        private float BackLimit()
        {
            switch (_look.HairStyle)
            {
                case "hair_bob":
                    return 0.85f;
                case "hair_long":
                    return 0.95f;
                case "hair_senior":
                    return 0.3f;
                case "hair_curly":
                    return 0.6f;
                default:
                    return 0.45f;
            }
        }

        // 오른쪽은 어둡게, 왼쪽 위에는 윤기 한 줄.
        private static Color32 HairTone(float dx, float ny, Color32 c)
        {
            if (dx > 0.45f)
            {
                return Dark(c);
            }

            bool arc = ny > -0.85f && ny < -0.55f && dx > -0.65f && dx < 0.15f;
            return arc && ny < -0.55f - (dx + 0.65f) * 0.12f ? Light(c) : c;
        }

        // 뒤로 묶거나 늘어진 머리: 둥근 뒷머리, 긴 머리, 말총, 올림머리.
        private void HairTail()
        {
            Color32 c = _look.HairBack;
            int top = Mathf.RoundToInt(_cy);
            switch (_look.HairBackStyle)
            {
                case "hairback_round":
                    _c.Ellipse(Cx, _cy + _ry * 0.15f, _rx + 0.8f, _ry + 0.6f, c);
                    break;
                case "hairback_long":
                    Long(top, c);
                    break;
                case "hairback_pony":
                    Pony(top, c);
                    break;
                case "hairback_bun":
                    _c.Ellipse(Cx, _cy - _ry - 1f, 3.5f, 3f, c);
                    break;
            }
        }

        private void Long(int top, Color32 c)
        {
            int w = Mathf.RoundToInt(_rx * 2f);
            int h = _neckY + Dip + 7 - top;
            _c.Rect(Cx - w / 2, top, w, h, c);
            _c.Rect(Cx - w / 2 + w - 2, top, 2, h, Dark(c));
            _c.Set(Cx - w / 2, top + h - 1, default);
            _c.Set(Cx - w / 2 + w - 1, top + h - 1, default);
        }

        // 앞에서는 오른쪽 뒤로 말총이 삐져나오고, 뒤에서는 정수리 가운데에서 늘어져요.
        private void Pony(int top, Color32 c)
        {
            int x = _pose.Back ? Cx - 2 : Cx + Mathf.RoundToInt(_rx) - 1;
            int tieY = _pose.Back ? Mathf.RoundToInt(_cy - _ry * 0.5f) : top - 2;
            _c.Ellipse(x + 1.5f, tieY, 2.5f, 2.5f, c);
            _c.Rect(x, tieY, 4, 10, c);
            _c.Rect(x + 2, tieY, 2, 10, Dark(c));
        }
    }
}
