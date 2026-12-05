using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 3D 캐릭터 한 명의 뼈대와 자세예요 (결정 302). 골반 → 척추 → 어깨·팔꿈치·목, 골반 → 엉덩이·무릎 순으로
    /// 관절 위치를 만들고, 옷·얼굴은 Figure3D.Wear.cs, Figure3D.Face.cs가 그 관절에 붙여요.
    /// 캐릭터는 +z를 보고 서 있고 키는 어른 기준 약 1.7 단위예요. 0은 보는 사람 쪽(Yaw 0)을 보는 거예요.
    /// </summary>
    public sealed partial class Figure3D
    {
        /// <summary>신발 높이 (발목이 땅에서 뜬 높이).</summary>
        public const float ShoeHeight = 0.07f;
        /// <summary>허벅지 길이 (어른 기준).</summary>
        public const float ThighLength = 0.19f;
        /// <summary>종아리 길이 (어른 기준).</summary>
        public const float ShinLength = 0.17f;
        /// <summary>골반에서 어깨선까지 윗몸 길이 (어른 기준).</summary>
        public const float TorsoHeight = 0.36f;
        /// <summary>위팔 길이.</summary>
        public const float UpperArm = 0.14f;
        /// <summary>아래팔 길이.</summary>
        public const float ForeArm = 0.12f;
        /// <summary>머리 반지름 (머리 배율 1일 때).</summary>
        public const float HeadRadius = 0.43f;

        private static readonly int s_color = Shader.PropertyToID("_Color");
        private static readonly MaterialPropertyBlock s_block = new MaterialPropertyBlock();

        private readonly Material _material;
        private readonly Transform _lane;
        private readonly float _legs;
        private readonly float _torso;
        private readonly float _headScale;
        private readonly Transform[] _hip = new Transform[2];
        private readonly Transform[] _knee = new Transform[2];
        private readonly Transform[] _shoulder = new Transform[2];
        private readonly Transform[] _elbow = new Transform[2];
        private Transform _yaw;
        private Transform _bob;
        private Transform _pelvis;
        private Transform _spine;
        private Transform _neck;

        /// <summary>재질과 놓을 칸(빈 Transform), 단계 비율로 뼈대를 만들어요.</summary>
        public Figure3D(Material material, Transform lane, CharacterParts.StageScale scale)
        {
            _material = material;
            _lane = lane;
            _legs = scale.legs;
            _torso = scale.torso;
            _headScale = scale.head;
            BuildSkeleton();
        }

        /// <summary>이 캐릭터가 놓인 칸.</summary>
        public Transform Lane => _lane;

        /// <summary>몸 전체를 돌리는 관절 (Yaw).</summary>
        public Transform Facing => _yaw;

        /// <summary>윗몸 관절.</summary>
        public Transform Spine => _spine;

        /// <summary>엉덩이 관절 (0은 뒤쪽, 1은 앞쪽 다리).</summary>
        public Transform Hip(int side) => _hip[side];

        /// <summary>무릎 관절.</summary>
        public Transform Knee(int side) => _knee[side];

        /// <summary>어깨 관절.</summary>
        public Transform Shoulder(int side) => _shoulder[side];

        /// <summary>팔꿈치 관절.</summary>
        public Transform Elbow(int side) => _elbow[side];

        /// <summary>머리 반지름 (단계 비율 반영).</summary>
        public float HeadR => HeadRadius * _headScale;

        /// <summary>골반(엉덩이 관절)이 땅에서 뜬 높이.</summary>
        public float HipHeight => ShoeHeight + (ThighLength + ShinLength) * _legs;

        /// <summary>윗몸 길이 (단계 비율 반영).</summary>
        public float TorsoLength => TorsoHeight * _torso;

        /// <summary>자세를 관절에 적용해요.</summary>
        public void Pose(CharacterPose pose)
        {
            _yaw.localRotation = Quaternion.Euler(0f, 180f - pose.Yaw, 0f);
            _bob.localPosition = new Vector3(pose.Sway, pose.Bob, 0f);
            _spine.localRotation = Quaternion.Euler(pose.Lean, pose.Twist, 0f);
            _spine.localScale = new Vector3(1f, pose.Breath, 1f);
            _neck.localRotation = Quaternion.Euler(pose.Nod - pose.Lean * 0.5f, -pose.Twist * 0.6f, 0f);
            Limbs(0, pose.LegBack, pose.ArmBack);
            Limbs(1, pose.LegFront, pose.ArmFront);
            PoseFace(pose);
        }

        /// <summary>칸과 그 안의 모든 부품을 없애요.</summary>
        public void Destroy()
        {
            CharacterStage.Release(_lane);
        }

        // 앞쪽으로 흔드는 각도는 x축 -방향이고, 무릎·팔꿈치가 접히면 뒤·앞으로 꺾여요.
        private void Limbs(int side, CharacterPose.Limb leg, CharacterPose.Limb arm)
        {
            float outward = side == 1 ? 1f : -1f;
            _hip[side].localRotation = Quaternion.Euler(-leg.Swing, 0f, outward * leg.Out);
            _knee[side].localRotation = Quaternion.Euler(leg.Bend, 0f, 0f);
            _shoulder[side].localRotation = Quaternion.Euler(-arm.Swing, 0f, outward * arm.Out);
            _elbow[side].localRotation = Quaternion.Euler(-arm.Bend, 0f, 0f);
        }

        private void BuildSkeleton()
        {
            _yaw = Joint("방향", _lane, Vector3.zero);
            _bob = Joint("높이", _yaw, Vector3.zero);
            _pelvis = Joint("골반", _bob, new Vector3(0f, HipHeight, 0f));
            _spine = Joint("척추", _pelvis, Vector3.zero);
            _neck = Joint("목", _spine, new Vector3(0f, TorsoLength + 0.04f, 0f));
            BuildSide(0, -1f);
            BuildSide(1, 1f);
        }

        private void BuildSide(int side, float x)
        {
            _hip[side] = Joint("엉덩이", _pelvis, new Vector3(x * 0.095f * _torso, 0f, 0f));
            _knee[side] = Joint("무릎", _hip[side], new Vector3(0f, -ThighLength * _legs, 0f));
            _shoulder[side] = Joint("어깨", _spine, new Vector3(x * 0.215f * _torso, TorsoLength * 0.93f, 0f));
            _elbow[side] = Joint("팔꿈치", _shoulder[side], new Vector3(0f, -UpperArm * _torso, 0f));
        }

        private static Transform Joint(string name, Transform parent, Vector3 at)
        {
            Transform joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = at;
            return joint;
        }

        // 모양 하나를 관절에 붙이고 색을 칠해요. size는 모양(지름 1)에 곱하는 크기예요.
        private Transform Piece(string name, Mesh mesh, Transform parent, Vector3 at, Vector3 size, Color color)
        {
            var piece = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            Transform t = piece.transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            t.localScale = size;
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            var render = piece.GetComponent<MeshRenderer>();
            render.sharedMaterial = _material;
            render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            render.receiveShadows = false;
            s_block.SetColor(s_color, color);
            render.SetPropertyBlock(s_block);
            return t;
        }

        // "#RRGGBB"를 색으로. 없거나 틀리면 fallback이에요.
        private static Color Hex(string hex, Color fallback)
        {
            Color color = fallback;
            bool ok = !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out color);
            return ok ? color : fallback;
        }

        private static Color Hex(string hex, string fallback) => Hex(hex, Hex(fallback, Color.white));
    }
}
