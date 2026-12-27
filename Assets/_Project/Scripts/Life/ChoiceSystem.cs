using System;
using System.Collections.Generic;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 보기 3개 뽑기, 돈 확인, 대체 보기, 강제 휴식 여부를 맡아요 (결정 38~40, 게임 흐름 4-2 4~6번).
    /// </summary>
    public sealed class ChoiceSystem
    {
        private static readonly string[] s_categories = { "study", "play", "arts" };

        private readonly ChoiceTable _table;
        private readonly List<ChoiceData> _townPool;
        private readonly List<ChoiceData> _added = new List<ChoiceData>();
        private readonly PrototypeRulesData _rules;
        private readonly IRandom _random;
        private Func<ChoiceData, int, bool> _allowed;
        private ChoiceData _fallback;
        private ChoiceData _suneungStudy;

        /// <summary>"수능 공부" 보기의 id (게시판 2).</summary>
        public const string SuneungStudyId = "choice_high_suneung_study";

        /// <summary>[학교]에서도 동아리를 하는 학교예요 (91차 666).</summary>
        public const string ClubSchoolId = "school_foreign_language_high";

        /// <summary>지금 다니는 학교가 [학교]에서도 동아리를 하는지.</summary>
        public bool ClubsAtSchool { get; set; }

        /// <summary>지금 풀에서 뺄 보기예요. 거르기(SetFilter)와 따로라 다른 세션이 덮어쓰지 않아요.</summary>
        public Predicate<ChoiceData> Closed { get; set; }

        /// <summary>돈이 모자라도 할 수 있는 보기예요 (재수 해의 공부: 학원비가 없으면 독학, 결정 729). null이면 없어요.</summary>
        public Predicate<ChoiceData> FreeWhenPoor { get; set; }

        /// <summary>
        /// 선택지 데이터, 규칙, 무작위 수를 받아 만들어요.
        /// </summary>
        public ChoiceSystem(ChoiceTable table, PrototypeRulesData rules, IRandom random)
        {
            _table = table;
            _townPool = new List<ChoiceData>(table.choices);
            _townPool.AddRange(Outings.Drafts("high"));
            _townPool.AddRange(Outings.Drafts("university"));
            _townPool.AddRange(Outings.Drafts("jobprep"));
            _townPool.AddRange(Outings.Drafts("work"));
            _rules = rules;
            _random = random;
        }

        /// <summary>
        /// 공부 → 놀기 → 예체능 순서로 지금 단계의 후보에서 가중치에 따라 하나씩 뽑아요. 후보가 없는 계열은 건너뛰어요
        /// (취준 단계에는 예체능 보기가 없어요, 취업 구현 계획 R7).
        /// </summary>
        public List<ChoiceData> DrawOptions(string stage, int slotInYear = 0,
            Func<string, List<ChoiceData>, List<ChoiceData>> narrow = null)
        {
            var options = new List<ChoiceData>();
            foreach (string category in s_categories)
            {
                List<ChoiceData> pool = Pool(category, stage, slotInYear);
                pool = narrow == null ? pool : narrow(category, pool);
                if (pool.Count > 0)
                {
                    options.Add(WeightedPicker.Pick(pool, choice => choice.weight, _random));
                }
            }

            return options;
        }

        /// <summary>
        /// 보기를 거를 조건을 정해요. false를 돌려주는 보기는 마을 풀과 계열 풀에 나오지 않아요. null이면 모두 허용해요.
        /// 대체 보기("집에서 쉬기")는 거르지 않아요.
        /// </summary>
        public void SetFilter(Predicate<ChoiceData> allowed) =>
            _allowed = allowed == null ? (Func<ChoiceData, int, bool>)null : (choice, slot) => allowed(choice);

        /// <summary>
        /// 칸(한 해 안 번호)에 따라 달라지는 거르기를 정해요 (대학 계절학기, 결정 394). 보기를 뽑는 칸이 아니라 그 보기를
        /// 하게 될 칸으로 물어서, 다음 칸을 예약할 때도 맞게 걸러요. SetFilter와 같은 자리를 써서 나중에 정한 쪽이 이겨요.
        /// </summary>
        public void SetSlotFilter(Func<ChoiceData, int, bool> allowed) => _allowed = allowed;

        /// <summary>
        /// 그 단계·장소에 허용된 보기가 돈·칸과 상관없이 하나라도 있는지(1학기 칸 기준). 집에서 쉬기(대체 보기)는 세지 않아요.
        /// </summary>
        public bool HasAnyAt(Place place, string stage) => TownPool(place, stage, long.MaxValue, 0).Count > 0;

        private bool Allowed(ChoiceData choice, int slotInYear) =>
            Closed?.Invoke(choice) != true && (_allowed == null || _allowed(choice, slotInYear));

        /// <summary>
        /// 그 칸(한 해 안 번호)의 비례 비용(CanPay, 결정 390)이 가진 돈 이하인 보기만 돌려줘요.
        /// 하나도 없으면 "집에서 쉬기"만 돌려줘요.
        /// </summary>
        public List<ChoiceData> Affordable(List<ChoiceData> options, long money, int slotInYear)
        {
            List<ChoiceData> affordable = options.FindAll(choice => CanTake(choice, money, slotInYear));
            if (affordable.Count == 0)
            {
                affordable.Add(Fallback());
            }

            return affordable;
        }

        /// <summary>
        /// 그 장소의 선택지 중 그 칸의 비례 비용으로 살 수 있는 것 하나를 가중치에 따라 뽑아요. 없으면 "집에서 쉬기"예요.
        /// </summary>
        public ChoiceData PickForPlace(Place place, string stage, long money, int slotInYear)
        {
            List<ChoiceData> pool = TownPool(place, stage, money, slotInYear);
            return pool.Count == 0 ? Fallback() : WeightedPicker.Pick(pool, choice => choice.weight, _random);
        }

        /// <summary>
        /// 그 장소에서 지금 돈으로 그 칸에 할 수 있는 일이 있는지. 집에서 쉬기와 돈이 안 드는 곳은 늘 true예요.
        /// </summary>
        public bool CanDoAt(Place place, string stage, long money, int slotInYear)
        {
            return place == Place.Home || TownPool(place, stage, money, slotInYear).Count > 0;
        }

        /// <summary>그 장소에서 그 칸에 뽑힐 수 있는 보기예요. 돈과 상관없이 봐요 (게시판 20).</summary>
        public List<ChoiceData> At(Place place, string stage, int slotInYear) =>
            TownPool(place, stage, long.MaxValue, slotInYear);

        /// <summary>
        /// 그 칸의 비례 비용을 지금 돈으로 낼 수 있는지 (결정 390). 나머지 때문에 실제로는 반올림 값(PreviewMoney)보다
        /// 100원 더 낼 수 있어서 올림 값(SlotWeight.CeilingMoney)으로 봐요. 그래야 돈이 0 아래로 내려가지 않아요.
        /// </summary>
        public static bool CanPay(ChoiceData choice, long money, int slotInYear)
        {
            return SlotWeight.CeilingMoney(choice.cost.money, slotInYear) <= money;
        }

        /// <summary>그 칸에 그 보기를 할 수 있는지. 비용을 낼 수 있거나, 돈이 모자라도 되는 보기예요.</summary>
        public bool CanTake(ChoiceData choice, long money, int slotInYear) =>
            FreeWhenPoor?.Invoke(choice) == true || CanPay(choice, money, slotInYear);

        /// <summary>
        /// 생존 게이지 중 가장 낮은 값이 경고 기준 미만이면 강제 휴식을 더해요.
        /// </summary>
        public bool NeedsForcedRest(GaugeSet gauges)
        {
            return gauges.LowestSurvival() < _rules.warning_threshold;
        }

        /// <summary>
        /// 판 도중에 보기를 더해요 (입학한 대학·전공에 맞춘 전공 공부 보기, 대학 4년 설계 4-2). 같은 id는 바꿔 끼우고,
        /// 읽어 온 표는 건드리지 않아요 (여러 판이 같은 표를 써요).
        /// </summary>
        public void Add(ChoiceData choice)
        {
            _added.RemoveAll(existing => existing.id == choice.id);
            _added.Add(choice);
        }

        /// <summary>
        /// id로 보기를 찾아요 (판 저장이 뽑은 보기를 id로 남기고 되살릴 때 써요, 구현계획_저장 Task 2a). 더한 보기, 표(마을 풀에
        /// 표 보기가 모두 들어 있어요)와 외출 보기, 대체 보기("집에서 쉬기") 차례로 봐요. 없으면 KeyNotFoundException이에요.
        /// </summary>
        public ChoiceData FindById(string id)
        {
            ChoiceData found = id == null ? null : _added.Find(choice => choice.id == id)
                ?? _townPool.Find(choice => choice.id == id);
            if (found == null && id == Places.FallbackId)
            {
                found = Fallback();
            }

            found = found ?? (id == SuneungStudyId ? SuneungStudy() : null);

            return found ?? throw new KeyNotFoundException($"알 수 없는 보기 id예요: {id}");
        }

        /// <summary>
        /// 고3 1학기 카드에만 더하는 "수능 공부"예요 (게시판 2). 뽑기 풀에는 없어요. 돈은 안 들고, 늘 있는 카드라 값을 작게 둬요
        /// (3 이상이면 집중한 학생의 B 이상이 75%가 넘어 수능 목표를 벗어나요. 초안).
        /// </summary>
        public ChoiceData SuneungStudy() => _suneungStudy ?? (_suneungStudy = new ChoiceData
        {
            id = SuneungStudyId,
            category = "study",
            stage = "high",
            title = "수능 공부",
            tendency = "diligent",
            effects = new GaugeValues { language = 2, math_science = 2, mental = -4 },
        });

        /// <summary>더한 보기를 모두 지워요 (새 판을 시작할 때).</summary>
        public void ClearAdded() => _added.Clear();

        /// <summary>그 보기를 그 장소에서 할 수 있는지. 외고는 [학교]에서도 동아리를 해요 (91차 666).</summary>
        public bool IsAt(ChoiceData choice, Place place) => Places.Of(choice) == place
            || (ClubsAtSchool && place == Place.School && choice.stage == "high" && choice.id.EndsWith("_club"));

        private List<ChoiceData> TownPool(Place place, string stage, long money, int slotInYear)
        {
            var pool = new List<ChoiceData>();
            foreach (ChoiceData choice in AllTown())
            {
                bool here = choice.stage == stage && CanTake(choice, money, slotInYear) && IsAt(choice, place);
                if (here && Allowed(choice, slotInYear))
                {
                    pool.Add(choice);
                }
            }

            return pool;
        }

        private List<ChoiceData> Pool(string category, string stage, int slotInYear)
        {
            var pool = new List<ChoiceData>();
            foreach (ChoiceData choice in AllTable())
            {
                if (choice.category == category && choice.stage == stage && Allowed(choice, slotInYear))
                {
                    pool.Add(choice);
                }
            }

            return pool;
        }

        private IEnumerable<ChoiceData> AllTown()
        {
            foreach (ChoiceData choice in _townPool)
            {
                yield return choice;
            }

            foreach (ChoiceData choice in _added)
            {
                yield return choice;
            }
        }

        private IEnumerable<ChoiceData> AllTable()
        {
            foreach (ChoiceData choice in _table.choices)
            {
                yield return choice;
            }

            foreach (ChoiceData choice in _added)
            {
                yield return choice;
            }
        }

        // 한 번 만들어 계속 써요. 저장한 칸을 되살릴 때 보기 목록이 같은 객체를 가리키게 해요 (판 저장).
        private ChoiceData Fallback()
        {
            FallbackChoiceData fallback = _rules.fallback_choice;
            return _fallback ?? (_fallback = new ChoiceData
            {
                id = Places.FallbackId,
                category = fallback.category,
                title = fallback.title,
                tendency = fallback.tendency,
                effects = fallback.effects,
            });
        }
    }
}
