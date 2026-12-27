using System;
using System.Collections.Generic;
using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 세션 값을 화면 데이터로 바꿔요. 값을 읽기만 하고 바꾸지 않아요 (기술 설계 4-3).
    /// </summary>
    public sealed class PrototypePresenter
    {
        private static readonly GaugeType[] s_survival = { GaugeType.Stamina, GaugeType.Health, GaugeType.Mental };
        private static readonly GaugeType[] s_display =
        {
            GaugeType.Stamina, GaugeType.Health, GaugeType.Mental, GaugeType.Language, GaugeType.MathScience,
            GaugeType.Coding, GaugeType.Art, GaugeType.Technical, GaugeType.Sports,
        };

        // 효과 글자는 시안처럼 능력치 먼저 ("언어 +9 · 멘탈 −6").
        private static readonly GaugeType[] s_effectOrder =
        {
            GaugeType.Language, GaugeType.MathScience, GaugeType.Coding, GaugeType.Art, GaugeType.Technical,
            GaugeType.Sports, GaugeType.Stamina, GaugeType.Health, GaugeType.Mental,
        };

        private const string NoChange = "변화 없음";
        private const string HireRate = "합격률";

        private static readonly string[] s_hireChoices =
        {
            JobPrepRules.InterviewStudyId, JobPrepRules.SuitId, JobPrepRules.InternId,
        };

        private readonly SchoolLifeSession _session;
        private readonly PrototypeRulesData _rules;
        private readonly SchoolTable _schools;
        private readonly EffectApplier _effects;
        private readonly int[] _before = new int[9];
        private long _moneyBefore;
        private long _paidBefore;
        private WorkSession _work;
        private ShopSession _shop;
        private FinanceSession _finance;
        private UniversitySession _university;
        private const string InternReview = "평가 좋음"; // 인턴이 끝나면 한 줄 (게시판 8). 합격률은 게시판 73이 적어요

        /// <summary>
        /// 세션, 규칙, 학교 데이터를 받아 만들어요.
        /// </summary>
        public PrototypePresenter(SchoolLifeSession session, PrototypeRulesData rules, SchoolTable schools)
        {
            _session = session;
            _rules = rules;
            _schools = schools;
            _effects = new EffectApplier(rules);
        }

        /// <summary>
        /// 직장 세션을 알려 줘요. 직장 단계에서는 칩 줄 시간이 "34세 · 과장 · 상반기"가 돼요. 새 판이면 null로 비워요.
        /// </summary>
        public void SetWork(WorkSession work)
        {
            _work = work;
            _paidBefore = PaidSoFar();
        }

        /// <summary>돈 세션을 알려 줘요. 은퇴한 판의 둘째 칩에 사는 곳을 보여 줘요 (결정 522). 새 판이면 null이에요.</summary>
        public void SetFinance(FinanceSession finance) => _finance = finance;

        /// <summary>대학 세션을 알려 줘요. 대학생 옷은 전공을 따라요 (게시판 31). 새 판마다 새 세션이에요.</summary>
        public void SetUniversity(UniversitySession university) => _university = university;

        /// <summary>
        /// 칸을 시작한 직후(용돈·자연 감소 뒤) 값을 기억해요. 선택 결과의 "전" 값이에요.
        /// </summary>
        public void Snapshot()
        {
            foreach (GaugeType type in s_display)
            {
                _before[(int)type] = _session.Gauges.Get(type);
            }

            _moneyBefore = _session.Money;
            _paidBefore = PaidSoFar();
        }

        /// <summary>
        /// 칸 시작 값(<see cref="Snapshot"/>이 기억한 게이지·돈·낸 돈)을 저장 칸에 담아요. 칸 중간에 저장했다 켜도 결과 화면의 바뀐
        /// 값이 끊지 않은 것과 같게 해요 (구현계획_저장 S18).
        /// </summary>
        public void CaptureSlotStart(DayFlowSaveData data)
        {
            data.before = (int[])_before.Clone();
            data.money_before = _moneyBefore;
            data.paid_before = _paidBefore;
        }

        /// <summary>가게를 붙여요 (게시판 13). 직장처럼 칩 줄과 겉모습이 가게를 봐요. null이면 떼어요.</summary>
        public void SetShop(ShopSession shop) => _shop = shop;

        private bool Retired => (_work != null && _work.IsRetired) || _shop?.State == ShopState.Retired;

        /// <summary>저장한 칸 시작 값으로 되돌려요. 직장을 붙인 뒤(<see cref="SetWork"/> 뒤)에 불러요.</summary>
        public void RestoreSlotStart(DayFlowSaveData data)
        {
            if (data.before == null || data.before.Length != _before.Length)
            {
                throw new ArgumentException("칸 시작 값의 꼴이 맞지 않아요.", nameof(data));
            }

            Array.Copy(data.before, _before, _before.Length);
            _moneyBefore = data.money_before;
            _paidBefore = data.paid_before;
        }

        /// <summary>
        /// SCR-02 마을. yearDone이면 방금 끝난 해를 보여 줘요.
        /// </summary>
        public GradeScreenData Grade(bool yearDone)
        {
            int perYear = _rules.slots_per_year;
            int slot = yearDone ? _session.SlotsDone - 1 : _session.SlotsDone;
            bool campus = _session.IsUniversityPhase;
            (string stage, string track) = Look(slot);
            var data = new GradeScreenData
            {
                Hud = GradeHud(slot),
                CharacterKey = CharacterKeys.For(_session.Gender, stage),
                Gender = _session.Gender,
                Stage = stage,
                Campus = campus,
                TownStage = _session.TownStage,
                ShopOwner = _shop != null && _shop.IsRunning,
                Track = track,
                Home = _finance?.Housing.Stage ?? HomeStage.Parents,
                Survival = Lines(s_survival, true),
                Abilities = Lines(GaugeTypes.Abilities, false),
                WarningHint = $"하나라도 {_rules.warning_threshold} 미만이면 경고",
                Talent = _session.Tendency.TalentCount >= _rules.talent_threshold,
                SlotsUsed = yearDone ? perYear : _session.SlotsDone % perYear,
                SlotsPerYear = perYear,
            };
            ApplyTendency(data, ClampSlot(slot) / perYear);
            return data;
        }

        // 그 칸의 겉모습 단계와 계열 (게시판 31). 해가 막 끝난 때는 끝난 해의 칸이라 졸업하기 전까지 교복이에요.
        private (string Stage, string Track) Look(int slot)
        {
            // 자퇴한 판의 고교 구간은 교복이 아니라 사복이에요. 진짜 재수 해도 끝난 고3 칸을 보여 줄 때 교복이 없어요.
            // TownStage를 그대로 넘기면 일반 학생의 재수 직전 옷이 바뀌어요.
            string stage = _session.DroppedOut && _session.Stage == "high" ? "dropout" : _session.Stage;
            return LookStage.Of(stage, slot >= _rules.years * _rules.slots_per_year,
                Retired, _session.EnrolledSchoolId, _university?.Major?.id,
                ShopFlow.Owns(_shop) ? Career.Shop : _work?.Career ?? Career.Developer);
        }

        /// <summary>
        /// 고교 생활 보기: 입학한 학교의 모습으로 마을을 구경해요. 수치는 바뀌지 않아요.
        /// </summary>
        public GradeScreenData Tour()
        {
            GradeScreenData data = Grade(true);
            SchoolData school = Array.Find(_schools.schools, item => item.id == _session.EnrolledSchoolId);
            data.Hud.Time = (school != null ? school.name : "고교") + " 생활";
            data.Stage = "high";
            data.TownStage = "high";
            data.Home = HomeStage.Parents;
            data.Track = Places.TrackOf(_session.EnrolledSchoolId);
            data.CharacterKey = CharacterKeys.For(_session.Gender, data.Stage);
            data.ActionLabel = "마무리로";
            return data;
        }

        /// <summary>
        /// 장소 칸이 끝난 뒤 캐릭터 위에 띄울 글자예요. Snapshot 뒤로 바뀐 값만 담아요.
        /// </summary>
        public string FloatText()
        {
            var parts = new List<string>();
            foreach (ChangeLine change in Changes(_moneyBefore + PaidSoFar() - _paidBefore))
            {
                parts.Add($"{change.Name} {change.DeltaText}");
            }

            // 한 줄에 셋까지예요. 인턴처럼 게이지 셋에 돈과 합격률이 붙으면 글자 칸을 넘어요 (게시판 8).
            var lines = new List<string>();
            for (var i = 0; i < parts.Count; i += 3)
            {
                lines.Add(string.Join(" · ", parts.GetRange(i, Math.Min(3, parts.Count - i))));
            }

            return UiText.SlotFloat(string.Join("\n", lines), JustInterned ? $"인턴 {InternReview}" : string.Empty);
        }

        /// <summary>
        /// SCR-03 선택. 보기 3개 + (돈이 모자라면) 집에서 쉬기 + (경고면) 강제 휴식.
        /// </summary>
        public ChoiceScreenData Choice(SlotStart slot, Action<ChoiceData> pick, Action rest)
        {
            var data = new ChoiceScreenData
            {
                Hud = Hud(_session.SlotsDone), Survival = Lines(s_survival, true),
                Footnote = DecayNote(), // 위 게이지와 결과에 이미 들어간 감소예요 (게시판 20)
            };
            AddCards(data, slot, pick, rest);
            NameChoice(data, slot.Options.Count);
            return data;
        }

        private void AddCards(ChoiceScreenData data, SlotStart slot, Action<ChoiceData> pick, Action rest)
        {
            foreach (ChoiceData option in slot.Options)
            {
                data.Cards.Add(Card(option, slot.Affordable.Contains(option), pick));
            }

            foreach (ChoiceData extra in slot.Affordable.FindAll(choice => !slot.Options.Contains(choice)))
            {
                data.Cards.Add(Card(extra, true, pick));
            }

            if (slot.ForcedRestAvailable)
            {
                data.Cards.Add(RestCard(rest));
            }
        }

        // 제목은 단계에, 부제는 보이는 카드 수에 맞춰요 (게시판 43). 학교의 계열 보기 셋뿐이면 기본 글자 그대로예요.
        private void NameChoice(ChoiceScreenData data, int options)
        {
            bool jobPrep = _session.Stage == "jobprep";
            if (jobPrep)
            {
                data.Title = "취업 준비, 이번엔 뭘 할까?";
            }

            if (jobPrep || options != 3 || data.Cards.Count != 3)
            {
                data.Subtitle = PickOne(data.Cards.Count);
            }
        }

        private static string PickOne(int count)
        {
            switch (count)
            {
                case 2: return "둘 중 하나를 골라요";
                case 3: return "셋 중 하나를 골라요";
                case 4: return "넷 중 하나를 골라요";
                case 5: return "다섯 중 하나를 골라요";
                default: return "하나를 골라요";
            }
        }

        /// <summary>
        /// SCR-04 선택 결과. Snapshot 뒤로 바뀐 값만 보여 줘요.
        /// </summary>
        public ResultScreenData Result(string title, string categoryKey)
        {
            var data = new ResultScreenData
            {
                Hud = Hud(_session.SlotsDone - 1),
                Title = JustInterned ? $"{title} · {InternReview}" : title,
                CategoryKey = categoryKey,
                Footnote = Footnote(),
                Notice = Notice(),
            };
            data.Changes = Changes(_moneyBefore);
            return data;
        }

        // 막 끝난 칸이 인턴이었는지. 이어 한 판에서도 맞도록 선택 기록으로 봐요 (게시판 8).
        private bool JustInterned => _session.Stage == "jobprep" && _session.History.Count > 0
            && _session.History[_session.History.Count - 1].Label == _session.FindChoice(JobPrepRules.InternId)?.title;

        // Snapshot 뒤로 바뀐 게이지와 돈이에요. 돈은 moneyBefore부터 셈해요.
        private List<ChangeLine> Changes(long moneyBefore)
        {
            var changes = new List<ChangeLine>();
            foreach (GaugeType type in s_display)
            {
                AddChange(changes, UiText.GaugeName(type), _before[(int)type], _session.Gauges.Get(type), false);
            }

            AddChange(changes, "돈", moneyBefore, _session.Money, true);
            AddHireRate(changes);
            return changes;
        }

        /// <summary>가게 월급날에 움직인 돈이에요. 칸 끝 글자에서 직장 월급처럼 빼요 (결정 411).</summary>
        public void AddShopPay(long amount) => _paidBefore -= amount; // 저장하는 값이라 이어 해도 맞아요

        // 직장 단계에서 월급날에 받은 돈 합계예요. 칸 끝 글자는 이만큼을 빼서 월급을 보이지 않아요 (결정 411).
        private long PaidSoFar() => _work != null ? _work.PaidTotal : 0;

        /// <summary>
        /// POP-01 입원 회복량 글자 ("체력 +30").
        /// </summary>
        public List<string> HospitalRecovery()
        {
            var lines = new List<string>();
            foreach (GaugeType type in s_survival)
            {
                int value = _rules.hospital.Get(type);
                if (value != 0)
                {
                    lines.Add($"{UiText.GaugeName(type)} {UiText.Signed(Scaled(type, value))}");
                }
            }

            return lines;
        }

        /// <summary>
        /// SCR-05 학교 고르기 (결정 314·316). 시험은 없고, 학교마다 입학금과 해마다 오르는 능력치가 달라요.
        /// 입학금을 못 내는 학교는 흐리게 보여요. 인생이 시작되기 전이라 집안 형편은 따로 받아요.
        /// </summary>
        public AdmissionScreenData SchoolPick(int wealthTier, Action<string> pick)
        {
            var hud = new HudData
            {
                Tier = wealthTier, Time = "고교 입학", Money = SchoolSystem.StartMoney(_rules, wealthTier),
            };
            var data = new AdmissionScreenData { Hud = hud };
            foreach (SchoolData school in _schools.schools)
            {
                bool ok = SchoolSystem.CanAfford(_rules, school, wealthTier);
                data.Schools.Add(SchoolCard(school, ok, pick));
            }

            return data;
        }

        /// <summary>
        /// SCR-06 결과.
        /// </summary>
        public FinalScreenData Final(float playSeconds)
        {
            var data = new FinalScreenData
            {
                Tier = _session.WealthTier,
                PlayTime = "플레이 " + UiText.PlayTime(playSeconds),
                Gauges = Lines(s_display, false),
                History = History(),
            };
            if (_session.IsEarlyEnded)
            {
                ApplyEarlyEnd(data, _session.EndedByDebt);
            }
            else
            {
                ApplySchool(data);
            }

            return data;
        }

        // 빚으로 끝난 판은 머리글에 이유를 적어요. 조기 종료 팝업은 글자가 씬에 있어서 건너뛰어요 (결정 533, 글자는 제안).
        private static void ApplyEarlyEnd(FinalScreenData data, bool debt)
        {
            data.Headline = debt ? "생활비를 못 내서 인생이 끝나요" : "인생 1막 종료";
            data.Title = "조기 종료";
            data.Bonus = "조기 종료 엔딩 뱃지를 받았어요";
        }

        /// <summary>
        /// 효과 글자를 만들어요. 숫자는 지금 성향·재능 배율을 적용한 값이에요 (결정 97, 113).
        /// </summary>
        public string EffectText(GaugeValues effects) => EffectText(effects, -1);

        /// <summary>
        /// 그 칸(한 해 안 번호)의 효과 글자예요. 배율을 적용한 값을 칸 날수에 비례해 반올림해요 (결정 390).
        /// slotInYear가 0보다 작으면 나누지 않아요.
        /// </summary>
        public string EffectText(GaugeValues effects, int slotInYear)
        {
            var parts = new List<string>();
            if (effects.highest_ability != 0)
            {
                GaugeType top = _session.Gauges.HighestAbility();
                string amount = UiText.Signed(Shown(Scaled(top, effects.highest_ability), slotInYear));
                parts.Add($"{UiText.GaugeName(top)}(가장 높은 능력치) {amount}");
            }

            foreach (GaugeType type in s_effectOrder)
            {
                int value = effects.Get(type);
                if (value != 0)
                {
                    parts.Add($"{UiText.GaugeName(type)} {UiText.Signed(Shown(Scaled(type, value), slotInYear))}");
                }
            }

            return parts.Count == 0 ? NoChange : string.Join(" · ", parts);
        }

        private static int Shown(int value, int slotInYear)
        {
            return slotInYear < 0 ? value : SlotWeight.Preview(value, slotInYear);
        }

        private HudData Hud(int slotIndex)
        {
            if (Retired)
            {
                return RetiredHud();
            }

            if (_shop != null && _shop.IsRunning)
            {
                return ShopHud(slotIndex);
            }

            return _work != null && _session.IsWorkPhase ? WorkHud(slotIndex) : SchoolHud(slotIndex);
        }

        // 학년·학기는 직장에서 보낸 칸(사직 뒤 취준 해)을 빼고 세고, 그 햇수는 나이에만 더해요.
        private HudData SchoolHud(int slotIndex)
        {
            int study = slotIndex - _session.WorkSlots;
            int leaveYears = study >= _session.HighSchoolSlots ? _session.LeaveYears : 0;
            int workYears = _session.WorkSlots / _rules.slots_per_year;
            var hud = new HudData
            {
                Time = _session.TownStage == "dropout" ? DropoutTime(ClampSlot(study))
                    : UiText.SlotTime(ClampSlot(study), _rules, _session.RetakeYears, leaveYears + workYears,
                        _session.UniversityYears),
                Tier = _session.WealthTier,
                Money = _session.Money,
            };
            MarkRejoinPrep(hud, study);
            return hud;
        }

        // 자퇴한 고교 구간은 학년 자리에 "자퇴", 학기 자리에 직장 칸 이름이에요 (결정 719).
        private string DropoutTime(int slot) => UiText.WorkTime(
            SchoolLifeSession.FirstAge + slot / _rules.slots_per_year, "자퇴", slot % _rules.slots_per_year);

        // 사직 뒤 취준은 신입과 다르게 적고, 지금 사는 집을 보여 줘요 (게시판 83-5).
        private void MarkRejoinPrep(HudData hud, int study)
        {
            int before = _session.PrepYearsAtResign;
            int prep = study / _rules.slots_per_year
                - (_rules.years + _session.RetakeYears + _session.UniversityYears) + 1;
            if (before == 0 || prep <= before)
            {
                return;
            }

            hud.Time = hud.Time.Replace($"취업 준비 {prep}년차", $"재취업 준비 {prep - before}년차");
            hud.TierText = _finance == null ? string.Empty : UiText.HomeStageName(_finance.Housing.Stage);
        }

        // 은퇴한 판은 칸이 없어요: 지금 나이와 사는 곳만 보여요 (결정 522). 돈 세션이 없는 예전 세이브는 형편 그대로예요.
        private HudData RetiredHud()
        {
            return new HudData
            {
                Time = UiText.RetiredTime(_session.Age),
                Tier = _session.WealthTier,
                TierText = _finance == null ? string.Empty : UiText.HomeStageName(_finance.Housing.Stage),
                Money = _session.Money,
            };
        }

        // 마을 화면의 칩 줄이에요. 시간 칩은 직장 재직 중(회사 카드)과 장사 중(가게 업무함)에만 눌러요 (결정 412·699). 사직 결산
        // 뒤에는 직장 단계가 아니에요. 가게 주인의 병역 해에는 업무함이 안 열려서 꺼요 (직장인은 병역 기간이 없어요).
        private HudData GradeHud(int slotIndex)
        {
            HudData hud = Hud(slotIndex);
            hud.TimeTappable = (_shop?.State == ShopState.Open && !_session.IsSpanRunning)
                || (_work != null && _session.IsWorkPhase && !_work.Resigned && !_work.IsRetired);
            return hud;
        }

        // 가게 주인의 칩 줄이에요. 직급 자리에 가게 단계, 통근 자리에 가게 종류를 적어요.
        private HudData ShopHud(int slotIndex)
        {
            int perYear = _rules.slots_per_year;
            int age = SchoolLifeSession.FirstAge + slotIndex / perYear + _session.LeaveYears;
            return new HudData
            {
                Time = UiText.WorkTime(age, ShopPresenter.StageName(_shop.Books), slotIndex % perYear),
                Tier = _session.WealthTier,
                TierText = ShopPresenter.KindName(_shop.Books.Kind),
                Money = _session.Money,
            };
        }

        // 직장에는 칸 수 제한이 없어서 자르지 않아요. 나이는 SchoolLifeSession.Age와 같은 식이에요 (W8).
        private HudData WorkHud(int slotIndex)
        {
            int perYear = _rules.slots_per_year;
            int age = SchoolLifeSession.FirstAge + slotIndex / perYear + _session.LeaveYears;
            return new HudData
            {
                Time = UiText.WorkTime(age, _work.RankName, slotIndex % perYear),
                Tier = _session.WealthTier,
                TierText = UiText.CommuteChip(_work.Commute),
                Money = _session.Money,
            };
        }

        // 마지막 칸(대학 뒤 덧붙인 취준 해까지)으로 잘라요. 취준 중에도 시계가 멈추지 않아요.
        private int ClampSlot(int slotIndex)
        {
            int last = _session.UniversityEndSlot + _session.JobPrepYears * _rules.slots_per_year - 1;
            return Mathf.Clamp(slotIndex, 0, last);
        }

        private int Scaled(GaugeType type, int value)
        {
            return _effects.Scaled(type, value, _session.Tendency);
        }

        private List<GaugeLine> Lines(GaugeType[] types, bool warn)
        {
            var lines = new List<GaugeLine>();
            foreach (GaugeType type in types)
            {
                // 칸·기간 도중에는 값이 잘리지 않아서 보여 줄 때만 범위 안으로 잘라요 (하루 흐름 Task 5).
                int max = _session.Gauges.MaxOf(type, _rules.gauge_max);
                int value = Mathf.Clamp(_session.Gauges.Get(type), _rules.gauge_min, max);
                lines.Add(new GaugeLine
                {
                    Name = UiText.GaugeName(type),
                    Value = value,
                    Max = max > _rules.gauge_max ? max : 0,
                    Color = UiTheme.GaugeColor(type),
                    Warning = warn && value < _rules.warning_threshold,
                });
            }

            return lines;
        }

        private void ApplyTendency(GradeScreenData data, int yearIndex)
        {
            int threshold = _rules.tendency_threshold;
            float range = Mathf.Max(1, threshold * 2);
            data.ShowTendency = yearIndex >= _rules.elementary_years;
            data.TendencyPosition = Mathf.InverseLerp(range, -range, _session.Tendency.Score);
            data.TendencyLabel = TendencyLabel(threshold);
        }

        private string TendencyLabel(int threshold)
        {
            string score = UiText.Signed(_session.Tendency.Score);
            if (_session.Tendency.IsDiligent(threshold))
            {
                return $"성향: 모범생 ({score})";
            }

            if (_session.Tendency.IsFree(threshold))
            {
                return $"성향: 자유로운 영혼 ({score})";
            }

            // 문턱 아래는 손잡이가 가는 쪽을 말로 적어요 (게시판 20).
            int points = _session.Tendency.Score;
            string side = points > 0 ? "모범생" : "자유로운 영혼";
            return points == 0 ? "성향: 한가운데" : $"성향: {side} 쪽 {Math.Abs(points)}";
        }

        private ChoiceCardData Card(ChoiceData choice, bool enabled, Action<ChoiceData> pick)
        {
            return new ChoiceCardData
            {
                Title = _session.IsSelfStudy(choice) ? UiText.SelfStudy + choice.title : choice.title,
                CategoryKey = UiText.CategoryOf(choice),
                Cost = UiText.Won(-_session.SlotMoney(-_session.CostOf(choice))),
                Effect = CardEffect(choice),
                Enabled = enabled,
                Pick = () => pick(choice),
            };
        }

        // 취업 합격률의 경력 연수예요 (전체 근속, 첫 취업은 0).
        private int CareerYears => _work?.TotalYears ?? 0;

        // 게이지 효과 뒤에 합격률 효과(게시판 73)와 버는 돈(게시판 20)을 붙여요. 게이지가 안 바뀌면 그것만 적어요.
        private string CardEffect(ChoiceData choice)
        {
            string effect = EffectText(_session.EffectsOf(choice), _session.SlotInYear);
            int chance = HiringRules.ChoiceBonus(choice.id, CareerYears);
            effect = With(effect, chance == 0 ? null : $"{HireRate} {UiText.PercentPoint(chance)}");
            int earn = _session.SlotMoney(choice.earn_money);
            return With(effect, earn == 0 ? null : $"벌이 +{UiText.Number(earn)}원");
        }

        private static string With(string effect, string extra) =>
            extra == null ? effect : effect == NoChange ? extra : $"{effect} · {extra}";

        // 막 끝난 취준 칸이 합격률을 올렸으면 그 줄을 더해요. 이어 한 판에서도 맞도록 선택 기록의 이름으로 찾아요 (게시판 73).
        private void AddHireRate(List<ChangeLine> list)
        {
            if (_session.Stage != "jobprep" || _session.History.Count == 0)
            {
                return;
            }

            string last = _session.History[_session.History.Count - 1].Label;
            string id = Array.Find(s_hireChoices, choice => _session.FindChoice(choice).title == last);
            int chance = HiringRules.ChoiceBonus(id, CareerYears);
            if (chance > 0)
            {
                list.Add(new ChangeLine { Name = HireRate, Delta = chance, DeltaText = UiText.PercentPoint(chance) });
            }
        }

        private ChoiceCardData RestCard(Action rest)
        {
            return new ChoiceCardData
            {
                Title = "강제 휴식",
                CategoryKey = "rest",
                Cost = UiText.Won(0),
                Effect = EffectText(_rules.forced_rest, _session.SlotInYear),
                Enabled = true,
                Warning = true,
                Pick = rest,
            };
        }

        private static void AddChange(List<ChangeLine> list, string name, long before, long after, bool money)
        {
            if (before == after)
            {
                return;
            }

            long delta = after - before;
            list.Add(new ChangeLine
            {
                Name = name,
                Before = money ? UiText.Number(before) : Plain((int)before),
                After = money ? UiText.Number(after) : Plain((int)after),
                Delta = delta,
                DeltaText = money ? SignedNumber(delta) : UiText.Signed((int)delta),
            });
        }

        // 자연 감소 뒤 잠깐 0 아래로 내려간 값도 다른 곳과 같은 빼기 기호(U+2212)로 보여 줘요.
        private static string Plain(int value)
        {
            return value < 0 ? "−" + (-value) : value.ToString();
        }

        private static string SignedNumber(long value)
        {
            string sign = value > 0 ? "+" : value < 0 ? "−" : string.Empty;
            return sign + UiText.Number(Math.Abs(value));
        }

        // 막 끝난 칸에 받은 용돈과 줄어든 값이에요 (칸 날수 비례, 결정 390). 0은 빼고, 직장인에게는 용돈이 없어요 (게시판 38).
        private string Footnote()
        {
            var lines = new List<string>();
            if (_session.GetsAllowance && _session.SlotAllowance > 0)
            {
                string term = _session.IsVacation(Math.Max(0, _session.SlotsDone - 1)) ? "방학" : "이번 학기";
                lines.Add($"{term} 용돈 +{UiText.Number(_session.SlotAllowance)}원");
            }

            string decay = DecayNote();
            if (decay.Length > 0)
            {
                lines.Add(decay);
            }

            return string.Join("\n", lines);
        }

        private string DecayNote()
        {
            var parts = new List<string>();
            foreach (GaugeType type in new[] { GaugeType.Stamina, GaugeType.Mental, GaugeType.Health })
            {
                int decay = _session.SlotDecay(type);
                if (decay > 0)
                {
                    parts.Add($"{UiText.GaugeName(type)} −{decay}");
                }
            }

            return parts.Count == 0 ? string.Empty : "자연 감소 " + string.Join(" · ", parts);
        }

        private string Notice()
        {
            if (_session.IsEarlyEnded)
            {
                return "생존 게이지가 다시 0이 됐어요";
            }

            return _session.Gauges.LowestSurvival() <= 0 ? "쓰러졌어요. 다음 칸은 입원해요" : string.Empty;
        }

        // 취업학교는 우대 조건을 함께 적어요 (게시판 82).
        private static string SchoolBonusText(SchoolData school) =>
            school.id != AdmissionSession.VocationalSchoolId ? school.bonus_text
            : $"{school.bonus_text} · 기술 {HiringRules.VocationalTechnicalMin}이면 합격률 "
                + $"+{HiringRules.VocationalPreferred}%p";

        private static SchoolCardData SchoolCard(SchoolData school, bool affordable, Action<string> pick)
        {
            return new SchoolCardData
            {
                Name = school.name,
                Bonus = SchoolBonusText(school),
                Condition = school.tuition == 0 ? "입학금 무료" : "입학금 " + UiText.Won(school.tuition),
                Eligible = affordable,
                State = affordable ? "입학 가능" : "돈 부족",
                Pick = () => pick(school.id),
            };
        }

        private void ApplySchool(FinalScreenData data)
        {
            SchoolData school = Array.Find(_schools.schools, item => item.id == _session.EnrolledSchoolId);
            if (_session.DroppedOut)
            {
                ApplyDropout(data, school);
                return;
            }

            data.Headline = "고교 졸업!";
            data.Title = school != null ? $"{school.name} 졸업" : "졸업";
            data.Bonus = school == null ? string.Empty : SchoolBonusText(school);
            data.Preferred = school != null ? Preferred(school) : string.Empty;
            data.CanTour = school != null;
        }

        // 자퇴한 판은 학교 혜택도 고교 생활 구경도 없어요 (결정 717, 구현계획_고교자퇴 R8). 머리글은 제안이에요.
        private void ApplyDropout(FinalScreenData data, SchoolData school)
        {
            data.Headline = "고교 시절 끝!";
            data.Title = $"{school?.name} 자퇴" + (_session.GedPassed ? " · 검정고시 합격" : string.Empty);
            data.Bonus = data.Title; // 취업·은퇴가 제목을 덮어써도 자퇴 줄은 아랫줄에 남아요
            data.Preferred = string.Empty;
            data.CanTour = false;
        }

        private static string Preferred(SchoolData school)
        {
            foreach (GaugeType type in GaugeTypes.Abilities)
            {
                int need = school.preferred_requires.Get(type);
                if (need > 0)
                {
                    return $"{UiText.GaugeName(type)} {need} 이상으로 졸업하면 회사 우대";
                }
            }

            return string.Empty;
        }

        private List<KeyValuePair<string, string>> History()
        {
            var history = new List<KeyValuePair<string, string>>();
            foreach (SlotRecord record in _session.History)
            {
                int index = record.SlotIndex;
                string when = UiText.ShortSlot(index, _rules, _session.RetakeYears, _session.UniversityYears,
                    _session.WorkStartSlot);
                history.Add(new KeyValuePair<string, string>(when, record.Label));
            }

            return history;
        }
    }
}
