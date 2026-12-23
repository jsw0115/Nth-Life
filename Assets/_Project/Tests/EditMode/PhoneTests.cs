using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>핸드폰의 글·모의 투자·사진·저장이에요 (게시판 3-5).</summary>
    public sealed class PhoneTests
    {
        private static Phone NewPhone() => new Phone(new SystemRandom(7));

        private static void Pass(Phone phone, int days, bool student = true)
        {
            for (int i = 0; i < days; i++)
            {
                phone.PassDay(student, false, false);
            }
        }

        [Test] // 사흘 동안 답이 없으면 "읽씹이야?"가 한 번만 와요. 벌점은 없어요
        public void MessagesArriveAndNagOnce()
        {
            Phone phone = NewPhone();
            Pass(phone, Phone.MessageGap);
            Assert.That(phone.Messages.Count, Is.EqualTo(1));
            Assert.That(phone.Unread, Is.EqualTo(1));
            Pass(phone, Phone.NagAfter * 3);
            Assert.That(phone.Messages.Count, Is.EqualTo(2));
            Assert.That(PhoneTexts.Body(phone.Messages[1].Text), Is.EqualTo("읽씹이야?"));
            phone.MarkRead();
            phone.Reply(phone.Messages[0], 1);
            phone.Reply(phone.Messages[0], 0);
            Assert.That(phone.Messages[0].Reply, Is.EqualTo(1), "한 번 고른 답은 그대로예요");
            Assert.That(phone.Unread, Is.EqualTo(0));
        }

        [Test]
        public void KeepsThirtyMessagesAndTwelveAllowances()
        {
            Phone phone = NewPhone();
            Pass(phone, Phone.MessageGap * Phone.MessageMax * 2);
            for (int i = 1; i <= Phone.AllowanceMax + 3; i++)
            {
                phone.AddAllowance(i);
            }

            Assert.That(phone.Messages.Count, Is.EqualTo(Phone.MessageMax));
            Assert.That(phone.Allowance.Count, Is.EqualTo(Phone.AllowanceMax));
            Assert.That(phone.Allowance[0], Is.EqualTo(4));
        }

        [Test] // 연인·아이 글은 있을 때만 와요
        public void PartnerAndChildTextsNeedThem()
        {
            Assert.That(PhoneTexts.Pool(false, false, false).Select(PhoneTexts.From),
                Has.No.Member("연인").And.No.Member("아이"));
            Assert.That(PhoneTexts.Pool(false, true, true).Select(PhoneTexts.From),
                Has.Member("연인").And.Member("아이"));
        }

        [Test] // 가짜 돈 100만 원. 시장은 씨앗과 지난 달 수로 같게 다시 만들어요
        public void MockStockSurvivesSaveAndStopsForAdults()
        {
            Phone phone = NewPhone();
            Assert.That(phone.Buy(0), Is.True);
            Assert.That(phone.Cash, Is.LessThan(Phone.MockStart));
            Pass(phone, Phone.MarketMonthDays * 14);
            long value = phone.Value;
            Pass(phone, Phone.MarketMonthDays * 2, student: false);
            Assert.That(phone.Value, Is.EqualTo(value), "어른이 되면 멈춰요");

            var life = new LifeData();
            phone.Save(life);
            Phone resumed = NewPhone();
            resumed.Restore(life);
            Assert.That(resumed.Value, Is.EqualTo(value));
            Assert.That(resumed.Messages.Count, Is.EqualTo(phone.Messages.Count));
            Assert.That(resumed.Sell(0), Is.True);
            Assert.That(resumed.Cash, Is.EqualTo(value));
        }

        [Test] // 옛 세이브(핸드폰 칸 없음)와 깨진 값은 처음 상태예요
        public void RestoreIsTolerant()
        {
            Phone phone = NewPhone();
            var broken = new LifeData { phone_messages = null, phone_photos = null, phone_shares = null };
            phone.Restore(broken);
            Assert.That(phone.Cash, Is.EqualTo(Phone.MockStart));
            phone.Restore(new LifeData
            {
                phone_messages = new System.Collections.Generic.List<int> { 999, 1, 0, 0, 0, 0, 1, 0, 9, 0 },
                phone_photos = new System.Collections.Generic.List<int> { 99, 20, 0, 17, 0, 18 },
            });
            Assert.That(phone.Messages.Count, Is.EqualTo(1));
            Assert.That(phone.Messages[0].Reply, Is.EqualTo(PhoneMessage.NoReply));
            Assert.That(phone.Photos.Count, Is.EqualTo(1));
        }
    }
}
