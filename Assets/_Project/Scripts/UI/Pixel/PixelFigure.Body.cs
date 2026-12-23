using UnityEngine;

namespace NthLife.UI
{
    // 몸: 다리·신발, 몸통(윗옷·치마·겉옷·장식), 팔, 들고 있는 소품 (결정 305).
    public sealed partial class PixelFigure
    {
        private const int TorsoX = 11;
        private const int TorsoW = 10;
        private static readonly Color32 s_white = new Color32(0xF2, 0xEF, 0xE8, 255);
        private static readonly Color32 s_pencil = new Color32(0xE8, 0xA3, 0x17, 255);

        private int ShoulderY => _neckY + Dip + 1;

        // ---- 다리 ----------------------------------------------------------------------------

        private void Legs()
        {
            Leg(12, _pose.Step == 1 ? 2 : 0);
            Leg(17, _pose.Step == 2 ? 2 : 0);
            Lap();
        }

        // 앉으면 무릎 위(허벅지)가 앞으로 가로로 보여요.
        private void Lap()
        {
            if (!CharacterPose.Sitting(_pose.Action))
            {
                return;
            }

            Color32 tone = LegTone(0);
            _c.Rect(TorsoX, _hipY, TorsoW, 3, tone);
            _c.Rect(TorsoX, _hipY + 2, TorsoW, 1, Dark(tone));
        }

        // 걷다가 든 발은 두 점 위로 올라가요.
        private void Leg(int x, int lift)
        {
            int bottom = Ground - lift;
            for (int y = _hipY; y < bottom; y++)
            {
                Color32 tone = LegTone(y - _hipY);
                _c.Rect(x, y, 2, 1, tone);
                _c.Set(x + 2, y, Dark(tone));
            }

            Shoe(x, bottom);
        }

        private Color32 LegTone(int row)
        {
            bool cloth = _look.Leg != null && _look.Leg != "leg_skin";
            if (_look.Leg == "leg_shorts" && row > 3)
            {
                cloth = false;
            }

            return cloth ? _look.LegColor : _look.Skin;
        }

        private void Shoe(int x, int y)
        {
            if (_look.Shoe == null)
            {
                return;
            }

            int w = _pose.Back ? 3 : 4;
            bool sneaker = _look.Shoe == "shoe_sneaker";
            _c.Rect(x, y, w, 1, _look.ShoeColor);
            _c.Rect(x, y + 1, w, 1, sneaker ? s_white : Dark(_look.ShoeColor));
        }

        // ---- 몸통 ----------------------------------------------------------------------------

        private void Torso()
        {
            int y = _neckY + Dip;
            int h = _torsoLen - Dip;
            Skirt();
            Block(TorsoX, y, TorsoW, h, TopTone());
            TopStyle(y);
            Outer(y, h);
            Trim(y);
        }

        private Color32 TopTone()
        {
            if (_look.Top != null)
            {
                return _look.TopColor;
            }

            return _look.Outer != null ? _look.OuterColor : _look.Skin;
        }

        // 네모 한 덩이 (오른쪽 두 줄은 그림자, 윗줄 양끝은 둥글게).
        private void Block(int x, int y, int w, int h, Color32 c)
        {
            _c.Rect(x, y, w, h, c);
            _c.Rect(x + w - 2, y, 2, h, Dark(c));
            _c.Set(x, y, default);
            _c.Set(x + w - 1, y, default);
        }

        private void Skirt()
        {
            if (!_look.Skirt)
            {
                return;
            }

            for (int r = 0; r < 6; r++)
            {
                int w = 10 + r;
                Color32 c = r == 5 ? Dark(_look.SkirtColor) : _look.SkirtColor;
                _c.Rect(Cx - w / 2, _hipY - 1 + r, w, 1, c);
                _c.Rect(Cx - w / 2 + w - 2, _hipY - 1 + r, 2, 1, Dark(c));
            }
        }

        private void TopStyle(int y)
        {
            Color32 c = TopTone();
            switch (_look.Top)
            {
                case "top_hoodie":
                    _c.Rect(Cx - 4, y, 8, 2, Dark(c));
                    Strings(y);
                    break;
                case "top_shirt" when !_pose.Back:
                    _c.Rect(Cx - 3, y + 3, 6, 1, s_white);
                    break;
                case "top_knit":
                    for (int r = 4; r < _torsoLen - Dip; r += 3)
                    {
                        _c.Rect(TorsoX, y + r, TorsoW - 2, 1, Dark(c));
                    }

                    break;
            }
        }

        private void Strings(int y)
        {
            if (!_pose.Back && _look.Has("hoodie_strings"))
            {
                _c.Rect(Cx - 2, y + 3, 1, 3, s_white);
                _c.Rect(Cx + 1, y + 3, 1, 3, s_white);
            }
        }

        // ---- 겉옷 ----------------------------------------------------------------------------

        private void Outer(int y, int h)
        {
            if (_look.Outer == null)
            {
                return;
            }

            Color32 c = _look.OuterColor;
            switch (_look.Outer)
            {
                case "outer_apron":
                    Apron(y, h, c);
                    break;
                case "outer_coat":
                    Coat(y, h, c);
                    break;
                default:
                    Panels(y, _look.Outer == "outer_vest" ? h - 2 : h, c, _look.Outer == "outer_vest" ? 2 : 3);
                    break;
            }
        }

        // 앞이 열린 겉옷: 양쪽 판만 보이고 가운데로 안 옷이 보여요. 뒤에서는 통짜예요.
        private void Panels(int y, int h, Color32 c, int panel)
        {
            if (_pose.Back)
            {
                Block(TorsoX, y, TorsoW, h, c);
                return;
            }

            _c.Rect(TorsoX, y, panel, h, c);
            _c.Rect(TorsoX + TorsoW - panel, y, panel, h, Dark(c));
            _c.Set(TorsoX + panel, y + 3, Dark(c));
            _c.Set(TorsoX + TorsoW - panel - 1, y + 3, Dark(c));
        }

        private void Coat(int y, int h, Color32 c)
        {
            Block(TorsoX - 1, y, TorsoW + 2, h + 4, c);
            if (!_pose.Back)
            {
                _c.Rect(Cx, y + 3, 1, h + 1, Dark(c));
                _c.Set(Cx - 1, y + 5, Light(c));
            }
        }

        private void Apron(int y, int h, Color32 c)
        {
            if (_pose.Back)
            {
                _c.Rect(TorsoX, y + h - 4, TorsoW, 1, c);
                return;
            }

            _c.Rect(Cx - 3, y + 4, 6, h - 2, c);
            _c.Rect(Cx + 1, y + 4, 2, h - 2, Dark(c));
            _c.Set(Cx - 3, y + 3, c);
            _c.Set(Cx + 2, y + 3, c);
        }

        // ---- 장식: 넥타이·리본, 이름표, 청진기, 가방끈 ----------------------------------------

        private void Trim(int y)
        {
            if (_pose.Back)
            {
                return;
            }

            if (_look.Accent == "accent_tie")
            {
                _c.Rect(Cx - 1, y + 4, 2, 5, _look.AccentColor);
            }
            else if (_look.Accent == "accent_ribbon")
            {
                _c.Rect(Cx - 2, y + 3, 5, 2, _look.AccentColor);
                _c.Set(Cx, y + 3, Dark(_look.AccentColor));
            }

            Gear(y);
        }

        private void Gear(int y)
        {
            if (_look.Props.TryGetValue("badge", out Color32 badge))
            {
                _c.Rect(Cx + 2, y + 6, 2, 2, badge);
            }

            if (_look.Props.TryGetValue("stethoscope", out Color32 s))
            {
                _c.Rect(Cx - 3, y + 3, 1, 4, s);
                _c.Rect(Cx + 2, y + 3, 1, 4, s);
                _c.Rect(Cx - 2, y + 7, 4, 1, s);
                _c.Rect(Cx - 1, y + 8, 2, 2, Light(s));
            }

            if (_look.Props.TryGetValue("backpack_straps", out Color32 strap))
            {
                _c.Rect(TorsoX + 1, y + 1, 2, 6, strap);
                _c.Rect(TorsoX + TorsoW - 3, y + 1, 2, 6, strap);
            }
        }

        // 앞을 볼 때 가방은 몸 왼쪽 뒤로 살짝 보여요.
        private void BackpackBehind()
        {
            if (!_pose.Back && _look.Props.TryGetValue("backpack", out Color32 c))
            {
                _c.Rect(TorsoX - 3, _neckY + Dip + 2, 4, 8, c);
                _c.Rect(TorsoX - 3, _neckY + Dip + 2, 1, 8, Dark(c));
            }
        }

        // ---- 팔 ------------------------------------------------------------------------------

        private void Arms()
        {
            Arm(-1);
            Arm(1);
        }

        // 0은 내림, 1은 가슴 앞으로 모음(책상·그리기), 2는 번쩍 듦(놀기), 3은 머리 앞에 따로 그려요(손들기).
        private int ArmMode(int side)
        {
            switch (_pose.Action)
            {
                case "write":
                case "type":
                case "doze":
                    return 1;
                case "raise":
                    return side > 0 ? 3 : 1;
                case "draw":
                    return side > 0 ? 1 : 0;
                case "play":
                    return side == (_pose.Beat == 0 ? 1 : -1) ? 2 : 0;
                default:
                    return 0;
            }
        }

        // 걸을 때는 반대쪽 다리와 함께 팔이 한 점씩 오르내려요.
        private int ArmDy(int side)
        {
            if (_pose.Step == 0)
            {
                return 0;
            }

            return (_pose.Step == 1) == (side < 0) ? 1 : -1;
        }

        private void Arm(int side)
        {
            int x = side < 0 ? TorsoX - 2 : TorsoX + TorsoW;
            int y = ShoulderY + ArmDy(side);
            int len = Mathf.Max(5, Mathf.RoundToInt(_torsoLen * 0.62f));
            switch (ArmMode(side))
            {
                case 1:
                    ForwardArm(x, y, side);
                    break;
                case 2:
                    RaisedArm(x, y, side, len);
                    break;
                case 3: break; // 든 손은 머리 뒤에 RaisedHand가 그려요
                default:
                    for (int r = 0; r < len; r++)
                    {
                        ArmRow(x, y + r, r, len);
                    }

                    break;
            }
        }

        private void ArmRow(int x, int y, int row, int len)
        {
            Color32 c = SleeveTone(row, len);
            _c.Rect(x, y, 2, 1, c);
            _c.Set(x + 1, y, Dark(c));
        }

        private Color32 SleeveTone(int row, int len)
        {
            bool longSleeve = _look.Sleeve == "sleeve_long" || _look.Sleeve == "sleeve_outer";
            int cloth = longSleeve ? len - 2 : 3;
            if (_look.Sleeve == null && _look.Top == null)
            {
                cloth = 0;
            }

            if (row >= cloth)
            {
                return _look.Skin;
            }

            return _look.Sleeve != null ? _look.SleeveColor : TopTone();
        }

        // 팔꿈치를 굽혀 손을 가슴 가운데로 모아요 (책·노트북을 들거나 그림을 그릴 때).
        private void ForwardArm(int x, int y, int side)
        {
            for (int r = 0; r < 4; r++)
            {
                ArmRow(x, y + r, r, 8);
            }

            int hx = side < 0 ? Cx - 2 : Cx;
            int shift = side > 0 ? _pose.Beat : _pose.Action == "type" ? 1 - _pose.Beat : 0;
            shift = _pose.Action == "doze" ? 0 : shift;
            _c.Rect(side < 0 ? x : Cx + 2, y + 4, 5, 2, SleeveTone(1, 8));
            _c.Rect(hx, y + 4 + shift, 2, 2, _look.Skin);
            if (side > 0 && _pose.Action == "write")
            {
                _c.Rect(hx + 1, y + 1 + shift, 1, 3, s_pencil);
            }
        }

        // 손을 든 팔은 큰 머리에 가리지 않게 머리를 다 그린 뒤에 바깥쪽에 세워요 (게시판 3).
        private void RaisedHand()
        {
            if (_pose.Action != "raise")
            {
                return;
            }

            int top = ShoulderY - 12;
            _c.Rect(TorsoX + TorsoW, ShoulderY, 4, 3, SleeveTone(1, 8));
            _c.Rect(TorsoX + TorsoW + 2, top + 3, 3, ShoulderY - top - 3, SleeveTone(1, 8));
            _c.Rect(TorsoX + TorsoW + 2, top, 3, 3, _look.Skin);
        }

        // 팔을 바깥 위로 번쩍 들어요.
        private void RaisedArm(int x, int y, int side, int len)
        {
            for (int k = 0; k < len; k++)
            {
                int px = x + side * (k / 2);
                _c.Rect(px, y - k + 2, 2, 1, k >= len - 2 ? _look.Skin : SleeveTone(k, len));
            }
        }

        // ---- 들고 있는 것 --------------------------------------------------------------------

        private void Held()
        {
            BackpackFront();
            if (CharacterPose.Sitting(_pose.Action)) // 책과 노트북은 책상 위에 있어요
            {
                return;
            }

            if (_look.Props.TryGetValue("laptop", out Color32 laptop))
            {
                Laptop(TorsoX - 4, ShoulderY + 5, laptop);
            }
            else if (_look.Props.TryGetValue("book", out Color32 book))
            {
                Book(TorsoX - 4, ShoulderY + 5, book);
            }
        }

        // 옆구리에 낀 노트북과 책.
        private void Laptop(int x, int y, Color32 c)
        {
            _c.Rect(x, y, 3, 6, c);
            _c.Rect(x + 1, y + 1, 1, 4, Light(c));
            _c.Rect(x, y + 5, 3, 1, Dark(c));
        }

        private void Book(int x, int y, Color32 c)
        {
            _c.Rect(x, y, 3, 5, c);
            _c.Rect(x, y + 4, 3, 1, s_white);
            _c.Rect(x, y, 1, 5, Dark(c));
        }

        // 뒤에서 보면 가방이 등을 덮어요.
        private void BackpackFront()
        {
            if (_pose.Back && _look.Props.TryGetValue("backpack", out Color32 c))
            {
                int y = _neckY + Dip + 2;
                _c.Rect(TorsoX - 1, y, TorsoW + 2, 9, c);
                _c.Rect(TorsoX + TorsoW, y, 2, 9, Dark(c));
                _c.Rect(TorsoX + 2, y + 5, 6, 3, Dark(c));
            }
        }
    }
}
