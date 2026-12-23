using System.Linq;
using NthLife.Core;

namespace NthLife.Life
{
    // 면접의 첫 질문에 쓰는 살아온 기록이에요 (게시판 10).
    public sealed partial class JobSearchSession
    {
        private const int MinActivityCount = 2; // 이만큼은 골라야 "눈에 띄는" 활동이에요 (초안, 게시판 10)

        /// <summary>면접관이 볼 지금까지의 기록이에요.</summary>
        public LifeRecord Record()
        {
            bool fourYear = UniversityStarted && !_university.University.junior; // 전문대는 전공이 없어요
            (string activity, int count) = TopActivity();
            return new LifeRecord
            {
                Major = fourYear ? _university.Major.name : null,
                Leave = UniversityStarted ? _university.LastLeaveName : null,
                InternDone = InternDone, Certificates = Certificates, Activity = activity, ActivityCount = count,
            };
        }

        // 고교와 대학 칸에서 가장 많이 고른 활동. 같은 수면 먼저 고른 것이고, 쉬기·입원·육아는 활동이 아니에요.
        private (string Label, int Count) TopActivity()
        {
            string rest = _school.FindChoice(JobPrepRules.RestId).title; // 쉬기는 단계마다 이름이 같아요
            var top = _school.History
                .Where(slot => slot.SlotIndex < _school.UniversityEndSlot && slot.Label != rest
                    && !SchoolLifeSession.IsForcedLabel(slot.Label))
                .GroupBy(slot => slot.Label)
                .OrderByDescending(group => group.Count()).FirstOrDefault();
            return top != null && top.Count() >= MinActivityCount ? (top.Key, top.Count()) : (null, 0);
        }

        // 첫 질문은 회사와 때로 정한 따로 쓰는 무작위로 뽑아요. 문항·합격 굴림의 순서가 바뀌지 않아요.
        private InterviewSession NewInterview(Company company)
        {
            var random = new SystemRandom(SystemRandom.SeedOf(company.Name + _school.SlotsDone));
            QuizItem first = RecordQuestions.Item(Record(), company, random);
            return InterviewSession.Interview(_bank, Career, company, _random, Profile().Ability, first);
        }
    }
}
