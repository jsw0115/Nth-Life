using System;
using System.Collections.Generic;

namespace NthLife.UI
{
    /// <summary>
    /// 연말 결산 카드 (직장 뼈대 설계 3-5). 줄은 성과급, 승진, 직장 학습, 학자금(빚이 있을 때만), 한 해 돈 순서예요.
    /// 상환 비율 버튼은 학자금 빚이 있을 때만 보여요.
    /// </summary>
    public sealed class YearEndScreenData
    {
        /// <summary>칩 줄.</summary>
        public HudData Hud { get; set; } = new HudData();
        /// <summary>제목 ("34세 결산").</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>크게 보여 주는 줄 (승진, 성과급, 번 돈). 나머지는 [자세히] 안이에요 (게시판 53).</summary>
        public List<string> Highlights { get; set; } = new List<string>();
        /// <summary>[자세히] 맨 아래 작은 글: 성과급 기준, 기술 부채 줄이는 법 (게시판 53).</summary>
        public string Note { get; set; } = string.Empty;
        /// <summary>결산 줄.</summary>
        public List<string> Lines { get; set; } = new List<string>();
        /// <summary>지금 고른 상환 비율 (5, 10, 20).</summary>
        public int RepayPercent { get; set; }
        /// <summary>상환 비율 버튼을 보일지 (학자금 잔액이 있을 때).</summary>
        public bool ShowRepay { get; set; }
        /// <summary>상환 비율을 고를 때 (5, 10, 20). 고른 뒤 카드를 다시 그려요.</summary>
        public Action<int> PickRepay { get; set; } = percent => { };
        /// <summary>[확인]을 눌러 결산을 마칠 때.</summary>
        public Action Confirm { get; set; } = () => { };
    }
}
