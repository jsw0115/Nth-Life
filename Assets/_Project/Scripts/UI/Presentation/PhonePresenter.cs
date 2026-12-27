using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>핸드폰 안의 앱이에요 (게시판 3-5).</summary>
    public enum PhoneApp
    {
        Home,
        Messenger,
        Bank,
        Stock,
        Game,
        Album,
        Todo,
        Today,
    }

    /// <summary>사진첩의 그림 한 장이에요. 그림은 장면을 다시 그려요 (설계 12장).</summary>
    public readonly struct PhonePicture
    {
        public PhonePicture(string scene, string caption)
        {
            Scene = scene;
            Caption = caption;
        }

        public string Scene { get; }
        public string Caption { get; }
    }

    /// <summary>핸드폰 화면 한 장이에요: 제목, 글 줄, 그림, 버튼이에요.</summary>
    public sealed class PhonePage
    {
        public string Title { get; set; } = string.Empty;
        public List<string> Lines { get; } = new List<string>();
        public List<PhonePicture> Pictures { get; } = new List<PhonePicture>();
        public List<CardButton> Buttons { get; } = new List<CardButton>();

        public PhonePage Button(string label, Action click, ButtonKind kind = ButtonKind.Secondary)
        {
            Buttons.Add(new CardButton { Label = label, Click = click, Kind = kind });
            return this;
        }
    }

    /// <summary>핸드폰의 글자를 만들어요. 글과 금액은 초안이에요.</summary>
    public static class PhonePresenter
    {
        public const string Disclaimer = "가짜 돈 모의 투자예요 · 실제 투자 조언이 아니에요";

        private static readonly string[] s_photoNames =
            { "입학", "축제", "졸업", "첫 출근", "결혼", "아기", "승진" };

        private static readonly string[] s_photoScenes =
            { "school", "festival", "school", "company", "home", "home", "company" };

        public static PhonePage Home(int unread, int todo, int today, Action<PhoneApp> open)
        {
            var page = new PhonePage { Title = "핸드폰" };
            page.Button(Count(DailyPresenter.Title, today), () => open(PhoneApp.Today));
            page.Button(Count("메신저", unread), () => open(PhoneApp.Messenger));
            page.Button("은행", () => open(PhoneApp.Bank));
            page.Button("주식", () => open(PhoneApp.Stock));
            page.Button("미니게임", () => open(PhoneApp.Game));
            page.Button("사진첩", () => open(PhoneApp.Album));
            return page.Button(Count("할 일", todo), () => open(PhoneApp.Todo));
        }

        /// <summary>답을 기다리는 마지막 글이에요. 없으면 null이에요.</summary>
        public static PhoneMessage Waiting(Phone phone) => phone.Messages.LastOrDefault(
            m => m.Reply == PhoneMessage.NoReply && PhoneTexts.Replies(m.Text) != null);

        /// <summary>새 글이 위예요. 답 버튼은 답을 기다리는 마지막 글에만 있어요.</summary>
        public static PhonePage Messenger(Phone phone, Action<PhoneMessage, int> reply)
        {
            var page = new PhonePage { Title = "메신저" };
            PhoneMessage waiting = Waiting(phone);
            if (waiting != null)
            {
                string[] replies = PhoneTexts.Replies(waiting.Text);
                for (int i = 0; i < replies.Length; i++)
                {
                    int option = i;
                    page.Button($"{PhoneTexts.From(waiting.Text)}에게: {replies[i]}", () => reply(waiting, option));
                }
            }

            page.Lines.AddRange(phone.Messages.Reverse().SelectMany(MessageLines));
            return Fill(page, "아직 온 글이 없어요");
        }

        /// <summary>학생은 용돈 내역과 저금 목표를 보고, 어른은 openMoney로 돈 메뉴를 열어요.</summary>
        public static PhonePage Bank(Phone phone, long money, bool student, Action openMoney)
        {
            var page = new PhonePage { Title = "은행" };
            page.Lines.Add($"지금 돈 {UiText.Won(money)}");
            if (!student)
            {
                if (openMoney != null)
                {
                    page.Button("돈 메뉴 열기", openMoney, ButtonKind.Primary);
                }

                return page;
            }

            long percent = Math.Max(0, Math.Min(100, money * 100 / Phone.SavingsGoal));
            page.Lines.Add($"저금 목표 {UiText.Won(Phone.SavingsGoal)} · {percent}%");
            page.Lines.AddRange(phone.Allowance.Reverse().Select(amount => $"용돈 +{UiText.Won(amount)}"));
            return page;
        }

        /// <summary>학생은 모의 투자, 어른은 학창 시절 성적표와 돈 메뉴예요.</summary>
        public static PhonePage Stock(Phone phone, bool student, Action<int> buy, Action<int> sell, Action openMoney)
        {
            var page = new PhonePage { Title = "주식" };
            if (!student)
            {
                if (phone.Traded)
                {
                    page.Lines.Add($"학창 시절 모의 투자 성적표 · {Result(phone.Value)}");
                }

                if (openMoney != null)
                {
                    page.Button("주식 열기", openMoney, ButtonKind.Primary);
                }

                return Fill(page, "지금은 볼 것이 없어요");
            }

            page.Lines.Add(Disclaimer);
            page.Lines.Add($"남은 가짜 돈 {UiText.Won(phone.Cash)} · {Result(phone.Value)}");
            for (int i = 0; i < phone.Market.Stocks.Count; i++)
            {
                StockRow(page, phone, i, buy, sell);
            }

            return page;
        }

        public static PhonePage Game(Phone phone, int taps, bool running, bool student, Action press)
        {
            var page = new PhonePage { Title = "미니게임" };
            page.Lines.Add("10초 동안 많이 눌러요");
            page.Lines.Add(running ? $"누른 수 {taps}" : taps > 0 ? $"이번 기록 {taps}" : "누르면 시작해요");
            page.Lines.Add($"내 최고 {phone.TapBest} · {(student ? "친구" : "동기")} {Phone.FriendTaps}");
            return page.Button("누르기!", press, ButtonKind.Primary);
        }

        public static PhonePage Album(Phone phone)
        {
            var page = new PhonePage { Title = "사진첩" };
            page.Pictures.AddRange(
                phone.Photos.Select(photo => new PhonePicture(s_photoScenes[(int)photo.Kind], PhotoLine(photo))));
            return Fill(page, "아직 사진이 없어요");
        }

        /// <summary>마무리 화면의 사진 세 장(가장 늦게 남긴 것)이에요.</summary>
        public static List<PhonePicture> FinalPictures(Phone phone) => phone == null ? new List<PhonePicture>()
            : Album(phone).Pictures.Skip(Math.Max(0, phone.Photos.Count - 3)).ToList();

        /// <summary>학생 생활이 끝날 때 한 번 보는 모의 투자 성적표 카드예요 (게시판 3-5-3).</summary>
        public static WorkCardData Report(long value, Action confirm) => new WorkCardData
        {
            Title = "모의 투자 성적표",
            Message = $"시작 금액 {UiText.Won(Phone.MockStart)}\n{Result(value)}\n{Disclaimer}",
            Buttons = new List<CardButton> { WorkEventPresenter.Button("확인", confirm) },
        };

        /// <summary>놓친 학교 사건은 여기서 해내고(보상 절반), 직장의 일은 보기만 해요.</summary>
        public static PhonePage Todo(IReadOnlyList<SchoolEvent> missed, Action<SchoolEvent> doIt,
            IReadOnlyList<string> work)
        {
            var page = new PhonePage { Title = "할 일" };
            foreach (SchoolEvent e in missed)
            {
                SchoolEvent captured = e;
                page.Button($"놓친 {SchoolEventPresenter.BubbleLabel(e.Kind).TrimEnd('!')} 해내기", () => doIt(captured));
            }

            page.Lines.AddRange(work);
            return Fill(page, "할 일이 없어요");
        }

        private static string PhotoLine(PhonePhoto photo) => $"{s_photoNames[(int)photo.Kind]} {photo.Age}살";

        private static IEnumerable<string> MessageLines(PhoneMessage m)
        {
            yield return $"{PhoneTexts.From(m.Text)}: {PhoneTexts.Body(m.Text)}";
            if (m.Reply != PhoneMessage.NoReply && PhoneTexts.Replies(m.Text) != null)
            {
                yield return $"  나: {PhoneTexts.Replies(m.Text)[m.Reply]}";
            }
        }

        private static void StockRow(PhonePage page, Phone phone, int i, Action<int> buy, Action<int> sell)
        {
            string name = phone.Market.Stocks[i].Name;
            int shares = phone.Shares(i);
            string held = shares > 0 ? $" · {shares}주" : string.Empty;
            page.Button($"{name} {UiText.Won(phone.Market.Price(i))}{held} 사기", () => buy(i));
            if (shares > 0)
            {
                page.Button($"{name} 팔기", () => sell(i));
            }
        }

        private static string Result(long value)
        {
            long percent = (value - Phone.MockStart) * 100 / Phone.MockStart;
            return $"지금 {UiText.Won(value)} ({(percent >= 0 ? "+" : "−")}{Math.Abs(percent)}%)";
        }

        private static string Count(string name, int count) => count > 0 ? $"{name} {count}" : name;

        private static PhonePage Fill(PhonePage page, string empty)
        {
            if (page.Lines.Count == 0 && page.Buttons.Count == 0 && page.Pictures.Count == 0)
            {
                page.Lines.Add(empty);
            }

            return page;
        }
    }
}
