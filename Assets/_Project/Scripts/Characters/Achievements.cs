using System;
using System.Collections.Generic;
using NthLife.DataModels;

namespace NthLife.Characters
{
    /// <summary>업적 한 줄이에요 (콘텐츠 목록 4장).</summary>
    public sealed class AchievementRow
    {
        /// <summary>"ACH-01" 같은 번호.</summary>
        public string Id { get; }

        /// <summary>업적 이름.</summary>
        public string Name { get; }

        /// <summary>
        /// 업적 화면에 보여 주는 짧은 한 줄 글이에요. 전체 규칙은 콘텐츠 목록 4장이고,
        /// 달성 판정은 이 글이 아니라 계획 A6(<c>AchievementJudge</c>)를 따라요.
        /// </summary>
        public string Condition { get; }

        /// <summary>달성하면 받는 환생석.</summary>
        public int Stones { get; }

        /// <summary>함께 받는 칭호. 없으면 null이고, 있으면 업적 이름과 같아요.</summary>
        public string Title { get; }

        /// <summary>이 업적을 켜 주는 작업 단위. 지금 켜져 있으면 null이고, 연차 장인은 "확인 필요"예요.</summary>
        public string TurnedOnBy { get; }

        /// <summary>줄을 만들어요.</summary>
        public AchievementRow(string id, string name, string condition, int stones, bool hasTitle, string turnedOnBy)
        {
            Id = id;
            Name = name;
            Condition = condition;
            Stones = stones;
            Title = hasTitle ? name : null;
            TurnedOnBy = turnedOnBy;
        }
    }

    /// <summary>
    /// 업적 20개 표예요. 콘텐츠 목록 4장(표는 0.4.0에서 정함)과 같게 맞췄어요 (결정 6, 32).
    /// 환생석은 한 줄에 1~5개, 합이 54예요 (인생 초안 7장의 52에 학생 업적 2개, 게시판 34).
    /// </summary>
    public static class AchievementTable
    {
        /// <summary>회사의 등불: 누적 야근 50번.</summary>
        public const string CompanyLamp = "ACH-01";

        /// <summary>월화수목금금금: 주말 출근 4주 연속.</summary>
        public const string WeekendStreak = "ACH-02";

        /// <summary>칼퇴의 신: 강제 야근 없이 3단계 승진.</summary>
        public const string KaltoeGod = "ACH-03";

        /// <summary>연차 장인: 한 해 연차 15일 모두 사용.</summary>
        public const string LeaveMaster = "ACH-04";

        /// <summary>첫 월급.</summary>
        public const string FirstPay = "ACH-05";

        /// <summary>진급 심사 통과: 처음 승진.</summary>
        public const string FirstPromotion = "ACH-06";

        /// <summary>첫 주식 매수.</summary>
        public const string FirstStock = "ACH-07";

        /// <summary>빚 없는 사람: 학자금 대출을 다 갚음.</summary>
        public const string DebtFree = "ACH-08";

        /// <summary>내 집 마련.</summary>
        public const string OwnHome = "ACH-09";

        /// <summary>수능 S 등급.</summary>
        public const string SuneungS = "ACH-10";

        /// <summary>개근상: 출석 30일 연속.</summary>
        public const string PerfectAttendance = "ACH-11";

        /// <summary>워라밸: 워라밸 포인트 10을 모음.</summary>
        public const string WorkLifeBalance = "ACH-12";

        /// <summary>이직 성공: 처음 이직.</summary>
        public const string FirstTransfer = "ACH-13";

        /// <summary>엔딩 수집가: 엔딩 7개를 모두 봄.</summary>
        public const string EndingCollector = "ACH-14";

        /// <summary>첫 배포: 개발자로 첫 마감을 해내거나 앱을 출시함 (게시판 55).</summary>
        public const string FirstDeploy = "ACH-15";

        /// <summary>첫 장애: 서버 장애에 처음으로 바로 대응함.</summary>
        public const string FirstOutage = "ACH-16";

        /// <summary>백세 인생: 100세 정산까지 삶.</summary>
        public const string Centenarian = "ACH-17";

        /// <summary>노후를 즐기는 사람: 엔딩 카드에서 끝내지 않기를 처음 고름 (결정 494·504).</summary>
        public const string EnjoyRetirement = "ACH-18";

        /// <summary>학교 사건을 5번 함 (게시판 34).</summary>
        public const string SchoolStar = "ACH-19";

        /// <summary>고등학교 한 학기를 쉬거나 입원 없이 마침 (게시판 34).</summary>
        public const string TermAttendance = "ACH-20";

        private static readonly AchievementRow[] Rows =
        {
            Row(CompanyLamp, "회사의 등불", "누적 야근 50번", 5, true, null),
            Row(WeekendStreak, "월화수목금금금", "주말 출근 4주 연속", 5, true, null),
            Row(KaltoeGod, "칼퇴의 신", "강제 야근을 한 번도 받지 않고 3단계 승진", 5, true, null),
            Row(LeaveMaster, "연차 장인", "한 해 연차 15일 모두 사용", 3, true, "확인 필요"),
            Row(FirstPay, "첫 월급", "첫 월급 받기", 1, false, null),
            Row(FirstPromotion, "진급 심사 통과", "처음 승진", 2, false, null),
            Row(FirstStock, "첫 주식 매수", "주식을 처음 삼", 1, false, null),
            Row(DebtFree, "빚 없는 사람", "학자금 대출을 다 갚음", 2, false, null),
            Row(OwnHome, "내 집 마련", "집을 삼", 3, false, null),
            Row(SuneungS, "수능 S", "수능 S 등급", 3, false, null),
            Row(PerfectAttendance, "개근상", "출석 30일 연속", 3, false, null),
            Row(WorkLifeBalance, "워라밸", "워라밸 포인트를 지금까지 10 모음", 2, false, null),
            Row(FirstTransfer, "이직 성공", "처음 이직", 2, false, null),
            Row(EndingCollector, "엔딩 수집가", "엔딩 7개를 모두 봄", 5, true, null),
            Row(FirstDeploy, "첫 배포", "개발자로 첫 마감이나 앱 출시를 해냄", 1, false, null),
            Row(FirstOutage, "첫 장애", "서버 장애에 처음으로 바로 대응함", 2, false, null),
            Row(Centenarian, "백세 인생", "100세 정산까지 삶", 5, true, null),
            Row(EnjoyRetirement, "노후를 즐기는 사람", "엔딩 조건을 채우고 끝내지 않기를 처음 고름", 2, false, null),
            Row(SchoolStar, "학교의 인싸", "학교 사건 5번 하기", 1, false, null), // 환생석 1개는 초안
            Row(TermAttendance, "학기 개근", "고등학교 한 학기를 쉬거나 입원 없이 마치기", 1, false, null),
        };

        /// <summary>20줄 전부 (ACH-01부터 차례로).</summary>
        public static IReadOnlyList<AchievementRow> All
        {
            get { return Rows; }
        }

        /// <summary>번호로 줄을 찾아요. 없으면 null이에요.</summary>
        public static AchievementRow Find(string id)
        {
            foreach (AchievementRow row in Rows)
            {
                if (row.Id == id)
                {
                    return row;
                }
            }

            return null;
        }

        private static AchievementRow Row(string id, string name, string condition, int stones, bool hasTitle,
            string turnedOnBy)
        {
            return new AchievementRow(id, name, condition, stones, hasTitle, turnedOnBy);
        }
    }

    /// <summary>
    /// 받은 업적 장부예요. 업적은 한 번만 받고, 환생석과 칭호를 계정에 더해요 (결정 6, 32).
    /// </summary>
    public sealed class AchievementBook
    {
        private readonly AccountData _account;

        /// <summary>계정의 업적·칭호 기록을 읽고 써요.</summary>
        public AchievementBook(AccountData account)
        {
            _account = account;
        }

        /// <summary>받은 업적 수.</summary>
        public int Count
        {
            get { return _account.achievements.Count; }
        }

        /// <summary>가진 칭호 이름.</summary>
        public IReadOnlyList<string> Titles
        {
            get { return _account.titles; }
        }

        /// <summary>지금 단 칭호. 안 달았으면 빈 글자예요 (결정 381).</summary>
        public string WornTitle
        {
            get { return _account.equipped_title ?? ""; }
        }

        /// <summary>이미 받은 업적인지.</summary>
        public bool Has(string id)
        {
            return _account.achievements.Contains(id);
        }

        /// <summary>
        /// 업적을 받아요. 처음이면 환생석과 칭호를 더하고 그 줄을 돌려줘요.
        /// 이미 받았으면 null이고, 표에 없는 번호면 ArgumentException이에요.
        /// </summary>
        public AchievementRow Grant(string id)
        {
            AchievementRow row = AchievementTable.Find(id);
            if (row == null)
            {
                throw new ArgumentException("표에 없는 업적이에요: " + id, nameof(id));
            }

            if (Has(id))
            {
                return null;
            }

            _account.achievements.Add(id);
            _account.rebirth_stones += row.Stones;
            if (row.Title != null && !_account.titles.Contains(row.Title))
            {
                _account.titles.Add(row.Title);
            }

            return row;
        }

        /// <summary>
        /// 받은 칭호를 달아요 (한 번에 하나, 결정 381). 받은 칭호가 아니면 아무것도 바꾸지 않고 false예요.
        /// </summary>
        public bool Wear(string title)
        {
            if (!_account.titles.Contains(title))
            {
                return false;
            }

            _account.equipped_title = title;
            return true;
        }

        /// <summary>단 칭호를 벗어요.</summary>
        public void TakeOff()
        {
            _account.equipped_title = "";
        }
    }
}
