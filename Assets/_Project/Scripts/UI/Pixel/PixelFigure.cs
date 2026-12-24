using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 도트 캐릭터 한 장을 그려요 (결정 305). 쿼터뷰라 앞(오른쪽을 살짝 보는 3/4)과 뒤 두 방향만 그리고
    /// 왼쪽은 그림을 뒤집어 써요. 32×44 점 캔버스에 발끝이 아래 가운데, 머리 둘레는 외곽선이에요.
    /// 몸은 짧고 머리가 큰 2.5등신이고, 부품(옷·머리카락·소품)은 CharacterLayers가 정한 것을 그대로 그려요.
    /// 이 파일은 뼈대(치수와 그리는 순서)이고 몸은 PixelFigure.Body.cs, 머리는 PixelFigure.Head.cs예요.
    /// </summary>
    public sealed partial class PixelFigure
    {
        /// <summary>그림 가로 점 수.</summary>
        public const int Width = 32;

        /// <summary>그림 세로 점 수.</summary>
        public const int Height = 44;

        private const int Cx = 16; // 가운데 열
        private const int Ground = 40; // 신발 윗줄. 신발 두 줄이 40, 41이에요.
        private const float AdultLegs = 9f;
        private const float AdultTorso = 11f;
        private const float HeadHalf = 10f;
        private const int SitDrop = 3; // 앉으면 골반이 내려오는 점 수
        private const int DozeDrop = 3; // 졸면 고개가 더 떨어지는 점 수

        private readonly PixelCanvas _c = new PixelCanvas(Width, Height);
        private readonly PixelLook _look;
        private readonly PixelPose _pose;
        private readonly int _torsoLen;
        private readonly int _hipY;
        private readonly int _neckY;
        private readonly float _rx;
        private readonly float _ry;
        private readonly float _cy;

        private PixelFigure(PixelLook look, PixelPose pose)
        {
            _look = look;
            _pose = pose;
            int legLen = Mathf.RoundToInt(AdultLegs * look.Scale.x);
            _torsoLen = Mathf.RoundToInt(AdultTorso * look.Scale.y);
            _hipY = Ground - legLen + (CharacterPose.Sitting(pose.Action) ? SitDrop : 0);
            _neckY = _hipY - _torsoLen;
            _rx = HeadHalf * look.Scale.z;
            _ry = _rx * 0.9f;
            _cy = _neckY + _pose.Dip - _ry + 3f + (pose.Action == "doze" ? DozeDrop : 0);
        }

        /// <summary>겉모습과 자세로 그림 한 장을 그려요 (오른쪽을 보는 그림이에요. 왼쪽은 뒤집어서 보여 줘요).</summary>
        public static PixelCanvas Draw(PixelLook look, PixelPose pose)
        {
            return new PixelFigure(look, pose).Render();
        }

        /// <summary>머리 가운데의 높이예요 (그림 위에서, 점). 누운 머리를 베개에 맞출 때 써요 (게시판 28).</summary>
        public static float HeadCenter(PixelLook look)
        {
            float legs = Mathf.RoundToInt(AdultLegs * look.Scale.x);
            float neck = Ground - legs - Mathf.RoundToInt(AdultTorso * look.Scale.y);
            return neck - HeadHalf * look.Scale.z * 0.9f + 3f;
        }

        /// <summary>
        /// 머리 꼭대기(머리카락·올림머리 포함)가 그림 키의 어디쯤인지 (0은 발밑, 1은 맨 위). 머리 위 표시를 달 때 써요.
        /// </summary>
        public static float TopFraction(PixelLook look)
        {
            float legs = Mathf.RoundToInt(AdultLegs * look.Scale.x);
            float neck = Ground - legs - Mathf.RoundToInt(AdultTorso * look.Scale.y);
            float ry = HeadHalf * look.Scale.z * 0.9f;
            float extra = look.HairBackStyle == "hairback_bun" || look.Beret ? 3f : 1f;
            return Mathf.Clamp01(1f - (neck - 2f * ry + 3f - extra) / Height);
        }

        private int Dip => _pose.Dip;

        private PixelCanvas Render()
        {
            if (_pose.Lying != 0)
            {
                return LyingHead();
            }

            HairBehind();
            BackpackBehind();
            Legs();
            Torso();
            Arms();
            Head();
            HairFront();
            RaisedHand();
            Held();
            _c.Outline(0.5f);
            Shadow();
            return _c;
        }

        // 몸은 침대의 이불 속이라 머리와 잠옷 어깨만 그려서 90도 눕혀요.
        private PixelCanvas LyingHead()
        {
            HairBehind();
            Pajamas();
            Head();
            HairFront();
            _c.Outline(0.5f);
            return Tipped(_pose.Lying);
        }

        // 머리 가운데를 축으로 90도 돌려요. side가 1이면 정수리가 오른쪽, -1이면 왼쪽이에요.
        private PixelCanvas Tipped(int side)
        {
            var tipped = new PixelCanvas(_c.Width, _c.Height);
            int cy = Mathf.RoundToInt(_cy);
            for (int y = 0; y < _c.Height; y++)
            {
                for (int x = 0; x < _c.Width; x++)
                {
                    int fromX = Cx + side * (y - cy);
                    int fromY = cy - side * (x - Cx);
                    if (fromX >= 0 && fromY >= 0 && fromX < _c.Width && fromY < _c.Height)
                    {
                        tipped.Set(x, y, _c.Get(fromX, fromY));
                    }
                }
            }

            return tipped;
        }

        // 잠옷 어깨와 깃이에요 (게시판 31).
        private void Pajamas()
        {
            _c.Ellipse(Cx, _neckY + 3f, 9f, 4f, PixelCanvas.Rgb(0x9FB8D9));
            _c.Rect(Cx - 1, _neckY + 1, 2, 4, PixelCanvas.Rgb(0xF6F1E7));
        }

        // 발밑 그림자: 반투명 타원. 외곽선을 두른 다음에 그려서 그림자에는 외곽선이 없어요.
        private void Shadow()
        {
            var tone = new Color32(40, 28, 24, 70);
            for (int y = Height - 3; y < Height; y++)
            {
                for (int x = 6; x < Width - 6; x++)
                {
                    float dx = (x + 0.5f - Cx) / 10f;
                    float dy = (y + 0.5f - (Height - 1.6f)) / 1.5f;
                    if (_c.Get(x, y).a == 0 && dx * dx + dy * dy <= 1f)
                    {
                        _c.Set(x, y, tone);
                    }
                }
            }
        }

        private static Color32 Dark(Color32 c) => PixelCanvas.Shade(c, 0.78f);

        private static Color32 Light(Color32 c) => PixelCanvas.Shade(c, 1.15f);
    }
}
