using System.Collections.Generic;
using System.Linq;

namespace NthLife.Life
{
    // 최근에 낸 시험 문항이에요 (게시판 51). 코딩 테스트와 개발자 승진 시험이 같은 문제 은행을 써서, 인생 내내 남는 취업 세션이
    // 둘 다 기억해요. 면접 문항은 은행이 작아서 세지 않아요.
    public sealed partial class JobSearchSession
    {
        /// <summary>기억하는 최근 문항 수. 한 해에 한 번 보는 10문항 시험 두 번이에요 (초안, 게시판 51).</summary>
        public const int MaxRecentQuestions = 20;

        private readonly List<string> _recentQuestions = new List<string>();

        /// <summary>최근에 낸 시험 문항 id들, 오래된 것부터예요. 다음 시험에서 빼요.</summary>
        public IReadOnlyList<string> RecentQuestions => _recentQuestions;

        /// <summary>방금 만든 시험의 문항을 기억해요. 저장하기 전에 불러요.</summary>
        public void RememberQuestions(InterviewSession run) => Remember(run.Items.Select(item => item.QuestionId));

        private InterviewSession NewCodingTest(string grade)
        {
            InterviewSession test = InterviewSession.CodingTest(
                _bank, grade, _random, Profile().Ability, _recentQuestions, Career);
            RememberQuestions(test);
            return test;
        }

        // 다시 낸 문항은 맨 뒤로 옮겨요. 없어도 되는 값이라 세이브의 이상한 id는 예외 없이 버려요 (판을 잃지 않게, S9).
        private void Remember(IEnumerable<string> ids)
        {
            foreach (string id in ids.Where(id => !string.IsNullOrEmpty(id)).ToList())
            {
                _recentQuestions.Remove(id);
                _recentQuestions.Add(id);
            }

            _recentQuestions.RemoveRange(0, System.Math.Max(0, _recentQuestions.Count - MaxRecentQuestions));
        }
    }
}
