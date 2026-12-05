using System;
using System.Collections.Generic;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 취업 준비 해의 규칙 값과 진로·학력에 따라 바뀌는 보기예요 (취업 설계 4-2·4-3·4-9, 취업 구현 계획 R6·R10).
    /// 모든 수치는 초안이에요. 근거 없이 처음 정한 값은 "제안값"으로 적었어요.
    /// </summary>
    public static class JobPrepRules
    {
        /// <summary>자격증 공부 (데이터 보기, Task 1).</summary>
        public const string CertificateId = "choice_job_certificate";

        /// <summary>집에서 쉬기 (데이터 보기).</summary>
        public const string RestId = "choice_job_rest_at_home";

        /// <summary>면접 스터디 (데이터 보기).</summary>
        public const string InterviewStudyId = "choice_job_interview_study";

        /// <summary>정장 사기 (데이터 보기).</summary>
        public const string SuitId = "choice_job_suit";

        /// <summary>인턴 (데이터 보기).</summary>
        public const string InternId = "choice_job_intern";

        /// <summary>진로 능력치 공부 (코드로 만드는 보기, R6).</summary>
        public const string AbilityStudyId = "choice_job_ability_study";

        /// <summary>진로별 연습 보기 2개의 id. Places가 "choice_job_" + "practice"를 집 공부로 읽어요.</summary>
        public static readonly IReadOnlyList<string> PracticeIds =
            new[] { "choice_job_practice_1", "choice_job_practice_2" };

        /// <summary>자격증 1개에 필요한 자격증 공부 횟수. 제안값 (TBD-004).</summary>
        public const int CertificateStepsPerCert = 2;

        /// <summary>자격증 최대 개수 (고교 초안 6장, 최대 +9%p).</summary>
        public const int MaxCertificates = 3;

        /// <summary>연습 레벨 상한 (설계 4-9).</summary>
        public const int MaxPracticeLevel = 3;

        /// <summary>능력치 공부의 능력치 +15. 고교 자격증 값 재사용 (설계 4-2, 제안값 TBD-005).</summary>
        public const int AbilityStudyGain = 15;

        /// <summary>능력치 공부의 멘탈 −6. 고교 자격증 값 재사용 (설계 4-2, 제안값 TBD-005).</summary>
        public const int AbilityStudyMental = -6;

        /// <summary>능력치 공부 비용(원). 고교 자격증 값 재사용 (설계 4-2, 제안값 TBD-005).</summary>
        public const int AbilityStudyCost = 30000;

        /// <summary>
        /// 연습 한 번의 능력치 +3. 제안값(확인 필요): 설계 4-9에 크기가 없어서 대학 coding_club +3을 빌렸어요.
        /// </summary>
        public const int PracticeAbilityGain = 3;

        private const string Stage = "jobprep";
        private const int MinAge = 19;
        private const int MaxAge = 60;

        private static readonly string[] s_developerPractice = { "코딩 테스트 연습", "포트폴리오 만들기" };
        private static readonly string[] s_officePractice = { "업무 상식 공부", "문서·발표 연습" };

        /// <summary>진로 능력치: 고졸은 기술, 아니면 개발자 코딩·회사원 언어 (결정 110, 설계 4-3·6-1).</summary>
        public static GaugeType CareerAbility(Career career, Education education)
        {
            if (education == Education.HighSchool)
            {
                return GaugeType.Technical;
            }

            return career == Career.Developer ? GaugeType.Coding : GaugeType.Language;
        }

        /// <summary>진로 능력치 공부 보기 ("코딩 공부", "언어 공부", 고졸은 "기술 공부").</summary>
        public static ChoiceData AbilityStudy(Career career, Education education)
        {
            GaugeType ability = CareerAbility(career, education);
            string title = ability == GaugeType.Technical ? "기술 공부"
                : ability == GaugeType.Coding ? "코딩 공부" : "언어 공부";
            ChoiceData data = NewChoice(AbilityStudyId, title, AbilityStudyCost);
            SetGauge(data.effects, ability, AbilityStudyGain);
            data.effects.mental = AbilityStudyMental;
            return data;
        }

        /// <summary>진로별 연습 보기 (index 0·1). 효과는 진로 능력치 +3, 비용 없음 (설계 4-9).</summary>
        public static ChoiceData Practice(int index, Career career, Education education)
        {
            if (index < 0 || index >= PracticeIds.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "연습 보기는 2개예요.");
            }

            string[] titles = career == Career.Developer ? s_developerPractice : s_officePractice;
            ChoiceData data = NewChoice(PracticeIds[index], titles[index], 0);
            SetGauge(data.effects, CareerAbility(career, education), PracticeAbilityGain);
            return data;
        }

        // 가중치 1, 나이 19~60(Task 1 취준 보기와 같음), 성향 "diligent"(고교 자격증과 같음, 제안).
        private static ChoiceData NewChoice(string id, string title, int cost)
        {
            var data = new ChoiceData
            {
                id = id, category = "study", stage = Stage, slot = "any", title = title, tendency = "diligent",
                weight = 1,
            };
            data.cost.money = cost;
            data.conditions.min_age = MinAge;
            data.conditions.max_age = MaxAge;
            return data;
        }

        private static void SetGauge(GaugeValues effects, GaugeType type, int amount)
        {
            switch (type)
            {
                case GaugeType.Coding: effects.coding = amount; break;
                case GaugeType.Language: effects.language = amount; break;
                case GaugeType.Technical: effects.technical = amount; break;
                default: throw new ArgumentException("진로 능력치가 아니에요.", nameof(type));
            }
        }
    }
}
