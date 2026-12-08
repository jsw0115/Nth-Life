using System;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 캐릭터 위에 떠 있는 말풍선이에요. 누르면 그 게이지가 1 올라요 (하루 흐름 구현 계획 R5).
    /// </summary>
    public sealed class Bubble
    {
        internal Bubble(GaugeType gauge, float remaining)
        {
            Gauge = gauge;
            Remaining = remaining;
        }

        /// <summary>누르면 오르는 능력치.</summary>
        public GaugeType Gauge { get; }

        /// <summary>사라지기까지 남은 시간(초).</summary>
        public float Remaining { get; private set; }

        internal void Elapse(float seconds) => Remaining -= seconds;
    }

    /// <summary>
    /// 수업 중이나 회사 근무 중에 가끔 말풍선을 띄워요 (하루 흐름 구현 계획 R5, 취업 구현 계획 R5).
    /// 날이 지날 때마다 굴리고, 한 번에 하나만 떠 있어요. 수치는 초안이에요.
    /// </summary>
    public sealed class BubbleDirector
    {
        /// <summary>말풍선이 떠 있는 시간(초, 실제 시간). 초안.</summary>
        public const float LifeSeconds = 4f;

        /// <summary>하루에 말풍선이 뜰 확률은 1/OneInDays. 초안.</summary>
        public const int OneInDays = 15;

        /// <summary>말풍선이 사라진 뒤 다음 말풍선이 뜰 수 있기까지 쉬는 시간(초, 실제 시간). 초안.</summary>
        public const float CooldownSeconds = 15f;

        /// <summary>지금 떠 있는 말풍선. 없으면 null.</summary>
        public Bubble Active { get; private set; }

        /// <summary>쉬는 시간이 남은 초. 0이면 굴릴 수 있어요. 처음에는 0이에요.</summary>
        public float CooldownLeft { get; private set; }

        /// <summary>
        /// 하루를 굴려요. 수업 중(학교, 학교가 쉬는 칸이 아님)이거나 근무 중(회사, 방학과 상관없음)이고 떠 있는 것이
        /// 없고 확률에 맞으면 새 말풍선을 돌려줘요. 아니면 null이고, 이때는 난수를 쓰지 않아요. schoolClosed는
        /// SchoolLifeSession.SchoolClosedIn 값이에요 (결정 312·394).
        /// </summary>
        public Bubble Roll(Place place, bool schoolClosed, ChoiceData pick, IRandom random)
        {
            bool open = place == Place.Work || (place == Place.School && !schoolClosed);
            if (Active != null || CooldownLeft > 0f || !open)
            {
                return null;
            }

            if (random.NextDouble() >= 1.0 / OneInDays)
            {
                return null;
            }

            Active = new Bubble(GaugeOf(pick, random), LifeSeconds);
            return Active;
        }

        /// <summary>
        /// 시간(실제 초)을 흘려요. 떠 있으면 수명이 줄고 다하면 사라지며 쉬는 시간이 시작돼요.
        /// 없으면 쉬는 시간이 줄어요.
        /// </summary>
        public void Tick(float seconds)
        {
            if (Active == null)
            {
                CooldownLeft = Math.Max(0f, CooldownLeft - seconds);
                return;
            }

            Active.Elapse(seconds);
            if (Active.Remaining <= 0f)
            {
                Remove();
            }
        }

        /// <summary>눌렀어요. 떠 있으면 true를 돌려주고 사라져요(한 번만). 쉬는 시간이 시작돼요.</summary>
        public bool Claim()
        {
            bool had = Active != null;
            Remove();
            return had;
        }

        /// <summary>칸이 끝나거나 장소가 바뀔 때 떠 있는 말풍선을 없애요. 있었으면 쉬는 시간이 시작돼요.</summary>
        public void Clear() => Remove();

        // 떠 있던 말풍선을 없애고 쉬는 시간을 시작해요. 없었으면 아무것도 하지 않아요.
        private void Remove()
        {
            if (Active != null)
            {
                Active = null;
                CooldownLeft = CooldownSeconds;
            }
        }

        // 보기에서 가장 크게 오르는 능력치 (같으면 앞 순서). 오르는 능력치가 없으면 능력치 중 아무거나.
        private static GaugeType GaugeOf(ChoiceData pick, IRandom random)
        {
            GaugeType[] abilities = GaugeTypes.Abilities;
            int best = 0;
            GaugeType result = abilities[0];
            if (pick != null)
            {
                foreach (GaugeType type in abilities)
                {
                    int value = pick.effects.Get(type);
                    if (value > best)
                    {
                        best = value;
                        result = type;
                    }
                }
            }

            return best > 0 ? result : abilities[random.Next(abilities.Length)];
        }
    }
}
