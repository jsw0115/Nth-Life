using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    // 머리 위 "나" 표시 옆의 상태 아이콘이에요 (게시판 3-4). 누르면 설명이 떠요. 눈의 불꽃·다크서클은 얼굴에 그려요.
    public sealed partial class TownMap
    {
        private const float MarkSeconds = 0.4f; // 움직이는 아이콘의 그림 한 장 시간 (초안)
        private const float MarkDesignSize = 16f;

        private Image _markImage;
        private StatusMark _mark;
        private string _markText = string.Empty;

        /// <summary>지금 머리 위 상태예요.</summary>
        public StatusMark Mark => _mark;

        /// <summary>머리 위 상태와 누르면 띄울 설명이에요. None이면 감춰요.</summary>
        public void SetMark(StatusMark mark, string explain)
        {
            _markText = explain;
            if (mark == _mark)
            {
                return;
            }

            _mark = mark;
            if (_markImage == null)
            {
                BuildMark();
            }

            AnimateMark();
        }

        /// <summary>상태 아이콘을 눌렀어요.</summary>
        public void ExplainMark() => Float(_markText);

        private FaceMood Mood => _mark == StatusMark.Grit ? FaceMood.Fire
            : _mark == StatusMark.Burnout ? FaceMood.DarkCircles : FaceMood.None;

        private void BuildMark()
        {
            var node = new GameObject("상태", typeof(RectTransform), typeof(Image), typeof(Button));
            node.transform.SetParent(_me, false);
            _markImage = node.GetComponent<Image>();
            UiFactory.Size(_markImage, MarkDesignSize, MarkDesignSize);
            node.GetComponent<Button>().onClick.AddListener(ExplainMark);
        }

        /// <summary>침대(생활관 침상)에 누워 있어요: 밤에 집에서 자거나 생활관이에요 (게시판 28).</summary>
        public bool Lying => Look != null && (Sleeping || CurrentScene == "barracks")
            && PixelScenes.Pillow(CurrentScene) != null;

        // 누운 머리의 가운데가 베개에 오는 발밑 자리예요.
        private Vector2 LyingSpot()
        {
            Vector2 pillow = PixelScenes.Pillow(CurrentScene).Value;
            float feet = pillow.y - PixelFigure.HeadCenter(Look) + PixelFigure.Height;
            return new Vector2(pillow.x / PixelScenes.Size, 1f - feet / PixelScenes.Size);
        }

        // 그림을 지금 시간의 장으로 바꿔요. 자는 동안에는 감춰요.
        private void AnimateMark()
        {
            if (_markImage == null)
            {
                return;
            }

            bool shown = _mark != StatusMark.None && !Sleeping;
            _markImage.gameObject.SetActive(shown);
            if (shown)
            {
                _markImage.sprite = PixelIcons.Mark(_mark, (int)(_time / MarkSeconds));
            }
        }
    }
}
