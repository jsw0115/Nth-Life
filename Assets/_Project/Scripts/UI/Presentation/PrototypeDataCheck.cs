using System;
using System.Linq;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 읽은 데이터를 확인해요 (기술 설계 5장 "확인" 제안). 어기면 오류 글자를, 괜찮으면 null을 돌려줘요.
    /// </summary>
    public static class PrototypeDataCheck
    {
        private static readonly string[] s_categories = { "study", "play", "arts" };
        // 취준("jobprep")과 직장("work")은 고정 보기라 계열별 후보 검사에서 빼요 (직장 뼈대 설계 3-2).
        private static readonly string[] s_stages = { "high", "university" };
        private static readonly string[] s_jobPrepIds =
        {
            "choice_job_certificate", "choice_job_rest_at_home", "choice_job_interview_study",
            "choice_job_suit", "choice_job_intern",
        };

        private static readonly string[] s_workIds =
        {
            WorkSession.RestId, WorkSession.OvertimeId, WorkSession.StudyCodingId,
            WorkSession.StudyLanguageId, WorkSession.StudyTechnicalId, WorkSession.StudyMathId, WorkSession.SideJobId,
            WorkSession.RefactorId, WorkSession.BlogId, WorkSession.AppId,
        };

        private const string GeneralHighId = "school_general_high";

        /// <summary>
        /// 계열·단계별 후보, 가중치, 일반고, 형편별 용돈을 확인해요.
        /// </summary>
        public static string Validate(ChoiceTable choices, SchoolTable schools, PrototypeRulesData rules)
        {
            if (choices?.choices == null || schools?.schools == null || rules == null)
            {
                return "JSON을 읽지 못했어요.";
            }

            foreach (ChoiceData choice in choices.choices)
            {
                if (Array.IndexOf(s_categories, choice.category) < 0 || choice.weight <= 0)
                {
                    return $"선택지 {choice.id}의 계열이나 가중치가 잘못됐어요.";
                }
            }

            return CheckPools(choices) ?? CheckDuplicateIds(choices) ?? CheckSchools(schools) ?? CheckRules(rules);
        }

        /// <summary>
        /// 대학 데이터를 확인해요: 4년제가 등급마다 하나 이상, 전문대 하나, 전공이 하나 이상이어야 해요.
        /// </summary>
        public static string ValidateUniversities(UniversityTable table)
        {
            if (table?.universities == null || table.majors == null || table.majors.Length == 0)
            {
                return "대학·전공 JSON을 읽지 못했어요.";
            }

            if (table.universities.Count(u => u.junior) != 1)
            {
                return "전문대가 하나여야 해요.";
            }

            foreach (string grade in NthLife.Life.SuneungRules.Grades)
            {
                if (!table.universities.Any(u => !u.junior && u.grade == grade))
                {
                    return $"{grade}급 4년제 대학이 없어요.";
                }
            }

            return null;
        }

        /// <summary>
        /// 취준 고정 보기 5개가 다 있고 단계가 jobprep인지 확인해요 (취업 구현 계획 R6·R7). 계열별 후보 검사에는 넣지 않아요.
        /// </summary>
        public static string ValidateJobPrep(ChoiceTable choices)
        {
            if (choices?.choices == null)
            {
                return "JSON을 읽지 못했어요.";
            }

            foreach (string id in s_jobPrepIds)
            {
                ChoiceData found = Array.Find(choices.choices, c => c.id == id);
                if (found == null || found.stage != "jobprep")
                {
                    return $"취준 선택지 {id}가 없거나 단계가 jobprep이 아니에요.";
                }
            }

            return null;
        }

        /// <summary>
        /// 직장 고정 보기 5개가 다 있고 단계가 work인지 확인해요 (직장 뼈대 설계 3-2). 계열별 후보 검사에는 넣지 않아요.
        /// </summary>
        public static string ValidateWork(ChoiceTable choices)
        {
            if (choices?.choices == null)
            {
                return "JSON을 읽지 못했어요.";
            }

            foreach (string id in s_workIds)
            {
                ChoiceData found = Array.Find(choices.choices, c => c.id == id);
                if (found == null || found.stage != "work")
                {
                    return $"직장 선택지 {id}가 없거나 단계가 work가 아니에요.";
                }
            }

            return null;
        }

        private static string CheckPools(ChoiceTable choices)
        {
            foreach (string stage in s_stages)
            {
                foreach (string category in s_categories)
                {
                    bool found = Array.Exists(choices.choices, c => c.stage == stage && c.category == category);
                    if (!found)
                    {
                        return $"{stage} 단계에 {category} 후보가 없어요.";
                    }
                }
            }

            return null;
        }

        private static string CheckDuplicateIds(ChoiceTable choices)
        {
            string dup = choices.choices.GroupBy(c => c.id).FirstOrDefault(g => g.Count() > 1)?.Key;
            return dup == null ? null : $"선택지 id {dup}가 겹쳐요.";
        }

        private static string CheckSchools(SchoolTable schools)
        {
            bool hasGeneral = Array.Exists(schools.schools, s => s.id == GeneralHighId);
            return hasGeneral ? null : "일반고(school_general_high)가 없어요.";
        }

        private static string CheckRules(PrototypeRulesData rules)
        {
            if (rules.slots_per_year <= 0 || rules.years <= 0)
            {
                return "학년·칸 수가 잘못됐어요.";
            }

            if (rules.slots_per_year != GameCalendar.SlotsPerYear)
            {
                return $"한 해 칸 수가 달력({GameCalendar.SlotsPerYear}칸)과 달라요.";
            }

            return rules.allowance_per_slot.Length == 0 ? "형편별 용돈이 없어요." : null;
        }
    }
}
