using System.Collections.Generic;
using UnityEngine;

namespace NthLife.UI
{
    // 머리·얼굴·머리카락·안경·베레모 (결정 302). 머리 관절(목)에 붙고, 머리 중심은 목에서 0.95R 위예요.
    public sealed partial class Figure3D
    {
        private readonly List<Transform> _eyes = new List<Transform>();
        private readonly List<Transform> _brows = new List<Transform>();
        private Transform _mouth;
        private float _eyeHeight = 1f;
        private float _mouthWidth = 1f;

        /// <summary>눈이 뜬 정도 (1은 활짝, 작을수록 감김). 눈이 없으면 1이에요.</summary>
        public float EyeOpening => _eyes.Count > 0 ? _eyes[0].localScale.y / _eyeHeight : 1f;

        private Vector3 HeadCenter => new Vector3(0f, 0.95f * HeadR, 0f);

        // 머리·얼굴 부품이면 붙이고 true, 아니면 false.
        private bool AddFace(string part, Color color)
        {
            switch (part)
            {
                case "head":
                    _skin = color;
                    Head(color);
                    return true;
                case "face":
                    Mouth();
                    return true;
                case "eyes":
                    Eyes();
                    return true;
                case "brows":
                    Brows(color);
                    return true;
                case "glasses":
                    Glasses(color);
                    return true;
                case "beret":
                    Beret(color);
                    return true;
                default:
                    if (!part.StartsWith("hair"))
                    {
                        return false;
                    }

                    Hair(part, color);
                    return true;
            }
        }

        // 머리 겉면 위의 점 (x, y는 반지름 단위, 머리 중심 기준). 얼굴 부품을 겉면에 붙일 때 써요.
        private Vector3 OnHead(float x, float y, float lift = 0f)
        {
            float r = HeadR;
            float fx = x * r;
            float fy = y * r;
            float inside = 1f - fx * fx / (1.03f * r * 1.03f * r) - fy * fy / (0.96f * r * 0.96f * r);
            return new Vector3(fx, HeadCenter.y + fy, 0.97f * r * Mathf.Sqrt(Mathf.Max(0.02f, inside)) + lift * r);
        }

        private void Head(Color color)
        {
            float r = HeadR;
            Piece("머리", FigureMeshes.Sphere, _neck, HeadCenter, new Vector3(2.04f * r, 1.92f * r, 1.94f * r), color);
            foreach (float side in new[] { -1f, 1f })
            {
                Piece("귀", FigureMeshes.Sphere, _neck, OnHead(side * 0.97f, -0.1f),
                    new Vector3(0.16f, 0.24f, 0.16f) * r, color);
            }
        }

        // 볼터치, 작은 코, 웃는 입. 지치면 입이 작아져요.
        private void Mouth()
        {
            float r = HeadR;
            Color blush = Color.Lerp(_skin, new Color(1f, 0.45f, 0.5f), 0.5f);
            foreach (float side in new[] { -1f, 1f })
            {
                Piece("볼", FigureMeshes.Sphere, _neck, OnHead(side * 0.64f, -0.3f, 0.005f),
                    new Vector3(0.2f, 0.12f, 0.05f) * r, blush);
            }

            Piece("코", FigureMeshes.Sphere, _neck, OnHead(0f, -0.2f, 0.03f),
                new Vector3(0.1f, 0.075f, 0.07f) * r, Color.Lerp(_skin, new Color(0.75f, 0.35f, 0.3f), 0.28f));
            _mouthWidth = 0.22f * r;
            _mouth = Piece("입", FigureMeshes.Torus(0.1f, 150f, -165f), _neck, OnHead(0f, -0.28f, 0.015f),
                new Vector3(_mouthWidth, 0.17f * r, 0.12f * r), new Color(0.55f, 0.27f, 0.25f));
        }

        // 눈: 작고 동글한 점눈 + 아주 작은 하이라이트. 깜빡이면 세로로 눌려요.
        private void Eyes()
        {
            float r = HeadR;
            _eyeHeight = 0.17f * r;
            foreach (float side in new[] { -1f, 1f })
            {
                Transform eye = Piece("눈", FigureMeshes.Sphere, _neck, OnHead(side * 0.42f, -0.1f, 0.01f),
                    new Vector3(0.12f * r, _eyeHeight, 0.09f * r), new Color(0.2f, 0.14f, 0.12f));
                Piece("눈빛", FigureMeshes.Sphere, eye, new Vector3(-0.18f, 0.22f, 0.5f),
                    new Vector3(0.3f, 0.26f, 0.4f), Color.white);
                _eyes.Add(eye);
            }
        }

        private void Brows(Color color)
        {
            float r = HeadR;
            foreach (float side in new[] { -1f, 1f })
            {
                _brows.Add(Piece("눈썹", FigureMeshes.Box, _neck, OnHead(side * 0.42f, 0.16f, 0.01f),
                    new Vector3(0.15f * r, 0.028f * r, 0.04f * r), color));
            }
        }

        // 안경: 눈을 감싸는 얇은 테 + 코다리.
        private void Glasses(Color color)
        {
            float r = HeadR;
            foreach (float side in new[] { -1f, 1f })
            {
                Piece("안경테", FigureMeshes.Torus(0.02f), _neck, OnHead(side * 0.42f, -0.1f, 0.1f),
                    Vector3.one * 0.38f * r, color);
            }

            Piece("안경 다리", FigureMeshes.Box, _neck, OnHead(0f, -0.08f, 0.12f),
                new Vector3(0.1f, 0.02f, 0.02f) * r, color);
        }

        private void Beret(Color color)
        {
            float r = HeadR;
            Transform hat = Piece("베레모", FigureMeshes.Sphere, _neck, HeadCenter + new Vector3(0.08f, 0.86f, -0.02f) * r,
                new Vector3(2.16f, 0.64f, 2.16f) * r, color);
            hat.localEulerAngles = new Vector3(0f, 0f, -8f);
            Piece("꼭지", FigureMeshes.Sphere, _neck, HeadCenter + new Vector3(0.1f, 1.16f, -0.02f) * r,
                Vector3.one * 0.14f * r, color);
        }

        // 머리카락: 앞/옆/뒤로 덮는 각도가 다른 덮개 + 스타일마다 뒤에 붙는 덩어리 (뒤 덩어리는 부품 이름이 hairback_).
        private void Hair(string part, Color color)
        {
            switch (part)
            {
                case "hair_short": Cap(58f, 100f, 108f, 1.06f, color); break;
                case "hair_side": Cap(70f, 102f, 110f, 1.07f, color); break;
                case "hair_bob": Cap(62f, 128f, 128f, 1.1f, color); break;
                case "hair_long": Cap(60f, 126f, 126f, 1.1f, color); break;
                case "hair_senior": Cap(74f, 95f, 102f, 1.05f, color); break;
                case "hair_curly":
                    Cap(64f, 110f, 118f, 1.14f, color);
                    Puffs(color);
                    break;
                default:
                    HairBack(part, color);
                    break;
            }
        }

        private void Cap(float front, float side, float back, float radius, Color color)
        {
            float r = HeadR;
            Piece("머리카락", FigureMeshes.HairCap(front, side, back), _neck,
                HeadCenter + new Vector3(0f, 0.035f, -0.045f) * r, Vector3.one * 2f * r * radius * 1.03f, color);
        }

        // 곱슬머리: 덮개 둘레에 둥근 뭉치를 붙여요.
        private void Puffs(Color color)
        {
            float r = HeadR;
            for (int i = 0; i < 7; i++)
            {
                float angle = Mathf.PI * (0.15f + 0.7f * i / 6f);
                float height = 0.75f - 0.2f * Mathf.Abs(i - 3f) / 3f;
                var at = new Vector3(Mathf.Cos(angle) * 1.0f, height + 0.1f, -Mathf.Sin(angle) * 0.55f);
                Piece("곱슬", FigureMeshes.Sphere, _neck, HeadCenter + at * r, Vector3.one * 0.5f * r, color);
            }
        }

        private void HairBack(string part, Color color)
        {
            float r = HeadR;
            switch (part)
            {
                case "hairback_round":
                    Piece("뒷머리", FigureMeshes.Sphere, _neck, HeadCenter + new Vector3(0f, -0.2f, -0.45f) * r,
                        new Vector3(1.88f, 1.5f, 1.05f) * r, color);
                    break;
                case "hairback_long":
                    Piece("긴 머리", FigureMeshes.Frustum(1f, 0.9f), _neck,
                        HeadCenter + new Vector3(0f, -2.15f, -0.6f) * r,
                        new Vector3(1.8f, 2.4f, 0.6f) * r, color);
                    break;
                case "hairback_pony":
                    Piece("묶음", FigureMeshes.Sphere, _neck, HeadCenter + new Vector3(0f, 0.55f, -0.98f) * r,
                        Vector3.one * 0.5f * r, color);
                    Piece("꼬리", FigureMeshes.Pill, _neck, HeadCenter + new Vector3(0f, -0.65f, -1.05f) * r,
                        new Vector3(0.5f, 1.3f, 0.5f) * r, color);
                    break;
                case "hairback_bun":
                    Piece("올림머리", FigureMeshes.Sphere, _neck, HeadCenter + new Vector3(0f, 1.0f, -0.35f) * r,
                        Vector3.one * 0.78f * r, color);
                    break;
            }
        }

        // 눈 깜빡임·지친 얼굴: 눈은 세로로 눌리고, 지치면 눈썹 바깥쪽이 처지고 입이 작아져요.
        private void PoseFace(CharacterPose pose)
        {
            foreach (Transform eye in _eyes)
            {
                Vector3 scale = eye.localScale;
                scale.y = _eyeHeight * Mathf.Max(0.08f, pose.Eyes);
                eye.localScale = scale;
            }

            for (int i = 0; i < _brows.Count; i++)
            {
                _brows[i].localEulerAngles = new Vector3(0f, 0f, (i == 0 ? 1f : -1f) * (pose.Tired ? 14f : 0f));
            }

            if (_mouth != null)
            {
                Vector3 scale = _mouth.localScale;
                scale.x = _mouthWidth * (pose.Tired ? 0.6f : 1f);
                _mouth.localScale = scale;
            }
        }
    }
}
