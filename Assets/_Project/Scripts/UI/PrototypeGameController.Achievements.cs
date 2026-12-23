using System.Collections.Generic;
using NthLife.Characters;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 출석 도장·업적·칭호를 마을에 이어요 (구현계획_출석업적 Task 6, 결정 6·32·358·379~381·427).
    /// 앱을 켤 때와 백그라운드에서 돌아올 때 기기 날짜로 도장을 찍고, 직장 일이나 돈 행동을 마칠 때마다 업적을 살펴요.
    /// 받은 소식은 마을, 노후 카드, 마무리 화면 가운데 먼저 보이는 곳에 띄우고 비워요 (결정 521). 계정은 받을 때마다 저장해요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        // 아직 띄우지 않은 출석 소식과 새로 받은 업적 글자예요 (뜨고 나면 비워요).
        private string _attendanceNews = string.Empty;
        private readonly List<string> _achievementNews = new List<string>();
        private List<string> _oldAgeNews = new List<string>(); // 지금 노후 카드에 보인 줄이에요
        private AchievementBook _book;

        // 오늘 도장을 찍어요. 세이브를 아직 못 열었거나 쓸 수 없으면(앱보다 새로운 세이브 등) 받아도 남지 않으니 찍지 않아요.
        // 같은 날 두 번째거나 날짜가 거꾸로 가면 아무 일도 없어요. 직장에 다니면 "출근 도장"이고,
        // 취준 해와 은퇴 뒤는 "출석 도장"이에요 (결정 6, 358, 게시판 83-7).
        private void StampAttendance()
        {
            if (_saves == null || !_saves.CanWrite)
            {
                return;
            }

            AttendanceResult result = new Attendance(_saves.Data.account).Stamp(_clock.Today);
            if (!result.Stamped)
            {
                return;
            }

            bool working = (Employed != null || ShopRunning) && !Retired;
            bool afterSchool = _work != null || _shop != null || (_session != null && _session.IsJobPrepPhase);
            _attendanceNews = UiText.AttendanceFloat(result, working, afterSchool);
            SaveAccount();
            GrantAll(AchievementJudge.Attendance(result.Streak));
        }

        // 채운 업적 번호를 모두 받아요. 새로 받은 줄만 글자를 쌓고, 하나라도 있으면 저장해요 (결정 32).
        private void GrantAll(IReadOnlyList<string> ids)
        {
            if (Grant(ids))
            {
                SaveAccount();
            }
        }

        // 저장하지 않고 받기만 해요. 하나라도 새로 받았으면 true예요. 정산은 저장을 한 번에 해요.
        private bool Grant(IReadOnlyList<string> ids)
        {
            bool any = false;
            foreach (string id in ids)
            {
                AchievementRow row = _book.Grant(id);
                if (row != null)
                {
                    _achievementNews.Add(UiText.AchievementFloat(row));
                    any = true;
                }
            }

            return any;
        }

        // 학생 업적은 학교를 다니는 동안 지금 값을 보고 살펴요. 이미 받았으면 아무것도 안 해요 (게시판 34).
        private void CheckSchoolAchievements()
        {
            bool student = _session?.TownStage == "high" || _session?.TownStage == "university";
            if (student && _book != null && _schoolEvents != null)
            {
                GrantAll(AchievementJudge.School(_schoolEvents.Done, _session.History, _session.HighSchoolSlots));
            }
        }

        // 직장 세션 숫자와 가진 주식·집으로 채운 업적을 받아요. 월급날·사건 뒤·결산 뒤에 불러요. 없는 세션은 건너뛰어요.
        private void CheckWorkAchievements()
        {
            if (_work != null)
            {
                GrantAll(AchievementJudge.Work(_work));
            }

            CheckMoneyAchievements(); // 업적을 켜기 전에 산 주식·집도 여기서 받아요
        }

        // 가진 주식·집으로 채운 업적을 받아요. 돈 행동 직후에도 불러요. 돈 세션이 없으면 아무것도 안 해요.
        private void CheckMoneyAchievements()
        {
            if (_finance != null)
            {
                GrantAll(AchievementJudge.Money(_finance));
            }
        }

        // 쌓아 둔 출석 소식과 업적 글자를 마을이 보이고 팝업이 없고 칸이 진행 중일 때 한 번 띄워요. 소식마다 한 줄이에요.
        // 칸이 끝난 사이에는 기다려요: 칸 끝 효과 글자를 덮지 않게 다음 칸에서 떠요.
        private void ShowAchievementNews()
        {
            CheckSchoolAchievements();
            bool none = _attendanceNews.Length == 0 && _achievementNews.Count == 0;
            bool townOpen = _loop != null && _loop.Slot != null && _grade.gameObject.activeSelf && !PopupOpen();
            if (none || !townOpen)
            {
                return;
            }

            List<string> lines = PendingNews();
            ClearNews(lines);
            _grade.Map.Float(string.Join("\n", lines));
        }

        // 쌓인 소식 줄이에요. 출석이 먼저예요.
        private List<string> PendingNews()
        {
            var lines = new List<string>();
            if (_attendanceNews.Length > 0)
            {
                lines.Add(_attendanceNews);
            }

            lines.AddRange(_achievementNews);
            return lines;
        }

        // 띄운 줄만 지워요. 띄운 뒤에 쌓인 줄은 다음에 떠요.
        private void ClearNews(List<string> shown)
        {
            if (shown.Contains(_attendanceNews))
            {
                _attendanceNews = string.Empty;
            }

            _achievementNews.RemoveAll(shown.Contains);
        }

        // 노후 카드에 보인 줄을 지우고 잊어요. 남겨 두면 다음 인생의 같은 글(1일째 도장)을 보이기 전에 지울 수 있어요.
        private void ClearOldAgeNews()
        {
            ClearNews(_oldAgeNews);
            _oldAgeNews.Clear();
        }

        // 마무리 화면은 마을이 아니라서 쌓인 소식을 정산 줄에 이어 붙여요 (결정 521).
        // shortcut: 업적 줄이 세 개면 360×640에서 화면이 넘쳐요(버튼은 눌려요). 실제로 그만큼 쌓이면 줄을 접어요.
        private void AppendNews(FinalScreenData summary)
        {
            List<string> lines = PendingNews();
            if (lines.Count > 0)
            {
                summary.Record += "\n" + string.Join("\n", lines);
                ClearNews(lines);
            }
        }

        // 메뉴의 [업적]: 카드를 닫고 업적·출석 화면을 덮어요. [닫기]를 누르면 마을로 돌아가요.
        private void OpenAchievements()
        {
            _workCard.Hide();
            BindAchievements();
            _achievements.Show();
        }

        private void BindAchievements()
        {
            _achievements.Bind(AchievementPresenter.Screen(
                _saves.Data.account, title => Guarded(() => OnTitleTapped(title)), _work, _schoolEvents?.Done ?? 0));
        }

        // 칭호 칩: 단 칭호를 누르면 벗고, 다른 칭호를 누르면 갈아 달아요 (A15, 결정 381). 저장하고 칩 줄 아래 칭호 줄을 맞춰요.
        private void OnTitleTapped(string title)
        {
            if (_book.WornTitle == title)
            {
                _book.TakeOff();
            }
            else
            {
                _book.Wear(title);
            }

            SaveAccount();
            ApplyWornTitle();
            BindAchievements();
        }

        // 마을 칩 줄 아래 칭호 줄만 맞춰요. 다른 화면의 칩 줄에는 칭호가 없어요 (결정 427).
        private void ApplyWornTitle()
        {
            _grade.Hud.SetTitle(_book.WornTitle);
        }
    }
}
