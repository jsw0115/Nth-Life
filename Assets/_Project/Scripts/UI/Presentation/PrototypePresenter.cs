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

        private readonly SchoolLifeSession _session;
        private readonly PrototypeRulesData _rules;
        private readonly SchoolTable _schools;
        private readonly EffectApplier _effects;
        private readonly int[] _before = new int[9];
        private int _moneyBefore;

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
        /// 칸을 시작한 직후(용돈·자연 감소 뒤) 값을 기억해요. 선택 결과의 "전" 값이에요.
        /// </summary>
        public void Snapshot()
        {
            foreach (GaugeType type in s_display)
            {
                _before[(int)type] = _session.Gauges.Get(type);
            }

            _moneyBefore = _session.Money;
        }

        /// <summary>
        /// SCR-02 마을. yearDone이면 방금 끝난 해를 보여 줘요.
        /// </summary>
        public GradeScreenData Grade(bool yearDone)
        {
            int perYear = _rules.slots_per_year;
            int slot = yearDone ? _session.SlotsDone - 1 : _session.SlotsDone;
            string stage = StageOf(ClampSlot(slot));
            var data = new GradeScreenData
            {
                Hud = Hud(slot),
                CharacterKey = CharacterKeys.For(_session.Gender, stage),
                Gender = _session.Gender,
                Stage = stage,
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

        /// <summary>
        /// 고교 생활 보기: 입학한 학교의 모습으로 마을을 구경해요. 수치는 바뀌지 않아요.
        /// </summary>
        public GradeScreenData Tour()
        {
            GradeScreenData data = Grade(true);
            SchoolData school = Array.Find(_schools.schools, item => item.id == _session.EnrolledSchoolId);
            data.Hud.Time = (school != null ? school.name : "고교") + " 생활";
            data.Stage = "high";
            data.Track = Places.TrackOf(_session.EnrolledSchoolId);
            data.CharacterKey = CharacterKeys.For(_session.Gender, data.Stage);
            data.ActionLabel = "처음으로";
            return data;
        }

        /// <summary>
        /// 장소 칸이 끝난 뒤 캐릭터 위에 띄울 글자예요. Snapshot 뒤로 바뀐 값만 담아요.
        /// </summary>
        public string FloatText()
        {
            var parts = new List<string>();
            foreach (ChangeLine change in Result(string.Empty, string.Empty).Changes)
            {
                parts.Add($"{change.Name} {change.DeltaText}");
            }

            return string.Join(" · ", parts);
        }

        /// <summary>
        /// SCR-03 선택. 보기 3개 + (돈이 모자라면) 집에서 쉬기 + (경고면) 강제 휴식.
        /// </summary>
        public ChoiceScreenData Choice(SlotStart slot, Action<ChoiceData> pick, Action rest)
        {
            var data = new ChoiceScreenData { Hud = Hud(_session.SlotsDone), Survival = Lines(s_survival, true) };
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

            return data;
        }

        /// <summary>
        /// SCR-04 선택 결과. Snapshot 뒤로 바뀐 값만 보여 줘요.
        /// </summary>
        public ResultScreenData Result(string title, string categoryKey)
        {
            var data = new ResultScreenData
            {
                Hud = Hud(_session.SlotsDone - 1),
                Title = title,
                CategoryKey = categoryKey,
                Footnote = Footnote(),
                Notice = Notice(),
            };
            foreach (GaugeType type in s_display)
            {
                AddChange(data.Changes, UiText.GaugeName(type), _before[(int)type], _session.Gauges.Get(type), false);
            }

            AddChange(data.Changes, "돈", _moneyBefore, _session.Money, true);
            return data;
        }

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
        /// SCR-05 고교 입시. 못 가는 학교도 부족한 값과 함께 보여 줘요 (화면 명세 9장 제안).
        /// </summary>
        public AdmissionScreenData Admission(Action<string> pick)
        {
            var hud = new HudData { Tier = _session.WealthTier, Money = _session.Money };
            hud.Time = UiText.YearTime(_rules.years - 1, _rules) + " 끝";
            var data = new AdmissionScreenData { Hud = hud };
            List<SchoolData> eligible = _session.GetEligibleSchools();
            foreach (SchoolData school in _schools.schools)
            {
                data.Schools.Add(SchoolCard(school, eligible.Exists(item => item.id == school.id), pick));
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
                ApplyEarlyEnd(data);
            }
            else
            {
                ApplySchool(data);
            }

            return data;
        }

        private static void ApplyEarlyEnd(FinalScreenData data)
        {
            data.Headline = "인생 1막 종료";
            data.Title = "조기 종료";
            data.Bonus = "조기 종료 엔딩 뱃지를 받았어요";
        }

        /// <summary>
        /// 효과 글자를 만들어요. 숫자는 지금 성향·재능 배율을 적용한 값이에요 (결정 97, 113).
        /// </summary>
        public string EffectText(GaugeValues effects)
        {
            var parts = new List<string>();
            if (effects.highest_ability != 0)
            {
                GaugeType top = _session.Gauges.HighestAbility();
                string amount = UiText.Signed(Scaled(top, effects.highest_ability));
                parts.Add($"{UiText.GaugeName(top)}(가장 높은 능력치) {amount}");
            }

            foreach (GaugeType type in s_effectOrder)
            {
                int value = effects.Get(type);
                if (value != 0)
                {
                    parts.Add($"{UiText.GaugeName(type)} {UiText.Signed(Scaled(type, value))}");
                }
            }

            return parts.Count == 0 ? "변화 없음" : string.Join(" · ", parts);
        }

        private HudData Hud(int slotIndex)
        {
            return new HudData
            {
                Time = UiText.SlotTime(ClampSlot(slotIndex), _rules),
                Tier = _session.WealthTier,
                Money = _session.Money,
            };
        }

        // 화면에 보여 주는 칸의 학교 단계예요. 해가 끝난 직후에는 끝난 해의 단계를 써요.
        private string StageOf(int slotIndex)
        {
            return slotIndex < _rules.elementary_years * _rules.slots_per_year ? "elementary" : "middle";
        }

        private int ClampSlot(int slotIndex)
        {
            return Mathf.Clamp(slotIndex, 0, _rules.years * _rules.slots_per_year - 1);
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
                int value = _session.Gauges.Get(type);
                lines.Add(new GaugeLine
                {
                    Name = UiText.GaugeName(type),
                    Value = value,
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

            return _session.Tendency.IsFree(threshold) ? $"성향: 자유로운 영혼 ({score})" : $"성향 점수 {score}";
        }

        private ChoiceCardData Card(ChoiceData choice, bool enabled, Action<ChoiceData> pick)
        {
            return new ChoiceCardData
            {
                Title = choice.title,
                CategoryKey = choice.category,
                Cost = UiText.Won(choice.cost.money),
                Effect = EffectText(choice.effects),
                Enabled = enabled,
                Pick = () => pick(choice),
            };
        }

        private ChoiceCardData RestCard(Action rest)
        {
            return new ChoiceCardData
            {
                Title = "강제 휴식",
                CategoryKey = "rest",
                Cost = UiText.Won(0),
                Effect = EffectText(_rules.forced_rest),
                Enabled = true,
                Warning = true,
                Pick = rest,
            };
        }

        private static void AddChange(List<ChangeLine> list, string name, int before, int after, bool money)
        {
            if (before == after)
            {
                return;
            }

            int delta = after - before;
            list.Add(new ChangeLine
            {
                Name = name,
                Before = money ? UiText.Number(before) : Plain(before),
                After = money ? UiText.Number(after) : Plain(after),
                Delta = delta,
                DeltaText = money ? SignedNumber(delta) : UiText.Signed(delta),
            });
        }

        // 자연 감소 뒤 잠깐 0 아래로 내려간 값도 다른 곳과 같은 빼기 기호(U+2212)로 보여 줘요.
        private static string Plain(int value)
        {
            return value < 0 ? "−" + (-value) : value.ToString();
        }

        private static string SignedNumber(int value)
        {
            string sign = value > 0 ? "+" : value < 0 ? "−" : string.Empty;
            return sign + UiText.Number(Math.Abs(value));
        }

        private string Footnote()
        {
            GaugeValues decay = _rules.decay_per_slot;
            int allowance = _rules.allowance_per_slot[_session.WealthTier];
            return $"이번 칸 용돈 +{UiText.Number(allowance)}원\n자연 감소 "
                + $"체력 −{decay.stamina} · 멘탈 −{decay.mental} · 건강 −{decay.health}";
        }

        private string Notice()
        {
            if (_session.IsEarlyEnded)
            {
                return "생존 게이지가 다시 0이 됐어요";
            }

            return _session.Gauges.LowestSurvival() <= 0 ? "쓰러졌어요. 다음 칸은 입원해요" : string.Empty;
        }

        private SchoolCardData SchoolCard(SchoolData school, bool eligible, Action<string> pick)
        {
            string condition = Condition(school.requires, out int deficit);
            return new SchoolCardData
            {
                Name = school.name,
                Bonus = school.bonus_text,
                Condition = condition,
                Eligible = eligible,
                State = eligible ? "갈 수 있어요" : $"{deficit} 모자라요",
                Pick = () => pick(school.id),
            };
        }

        private string Condition(GaugeValues requires, out int deficit)
        {
            deficit = 0;
            var parts = new List<string>();
            foreach (GaugeType type in GaugeTypes.Abilities)
            {
                int need = requires.Get(type);
                if (need <= 0)
                {
                    continue;
                }

                int have = _session.Gauges.Get(type);
                parts.Add($"{UiText.GaugeName(type)} {have} / {need}");
                deficit = Math.Max(deficit, need - have);
            }

            return parts.Count == 0 ? "조건 없음" : string.Join(", ", parts);
        }

        private void ApplySchool(FinalScreenData data)
        {
            SchoolData school = Array.Find(_schools.schools, item => item.id == _session.EnrolledSchoolId);
            data.Headline = "중학교 졸업!";
            data.Title = school != null ? $"{school.name} 진학" : "진학";
            data.Bonus = school?.bonus_text ?? string.Empty;
            data.Preferred = school != null ? Preferred(school) : string.Empty;
            data.CanTour = school != null;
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
                history.Add(new KeyValuePair<string, string>(UiText.ShortSlot(record.SlotIndex, _rules), record.Label));
            }

            return history;
        }
    }
}
