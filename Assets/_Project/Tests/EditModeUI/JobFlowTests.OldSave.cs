using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Save;
using NthLife.Tests;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    // 고객 게시판 묶음 앞의 앱이 쓴 세이브(새 칸의 키가 아예 없는 JSON)를 실제 직렬화기로 읽어 판을 이어 해요. 되살리기 검사가
    // 하나라도 실패하면 판을 통째로 버려서(S9), 새 칸마다 값이 있는 판을 저장하고 키를 지워서 봐요.
    public sealed partial class JobFlowTests
    {
        // 묶음 앞(2832654)의 저장 칸 수예요. 칸을 더하면 이 수가 아니라 아래 목록을 고쳐요.
        private const int OldFieldCount = 415;

        // 새 칸의 이름은 여기에만 적어요: 그 칸에 값이 있는 판과, 거기서 확인할 새 칸들이에요.
        private static readonly Dictionary<string, (Func<TownRig> Build, string[] Keys)> s_oldSaves =
            new Dictionary<string, (Func<TownRig> Build, string[] Keys)>
            {
                ["수능 도중"] = (SuneungRig, new[] { "talents", "exam_scores", "area_starts", "exam_cuts" }),
                ["휴학 뒤"] = (AfterLeaveRig, new[] { "new_cuts", "leave_kinds" }),
                ["코딩 테스트 도중"] = (CodingTestRig,
                    new[] { "helps_left", "revealed", "picked", "explanation", "removed" }),
                ["승진 시험 도중"] = (PromotionExamRig, new[] { "recent_questions" }),
                ["직장 칸 중간"] = (BusyWorkRig, new[]
                {
                    "inbox_kinds", "inbox_days", "inbox_assignees", "situation_turns", "members_delegated", "members_moved",
                    "queue_days", "active_day", "large_text", "moments", "paid_level", "seen_words",
                    "purchases", "transaction_id", "product_id", "bought_at",
                }),
                ["사직 뒤 취준"] = (() => ResignedRig(false), new[] { "prep_years_at_resign" }),
                ["노후"] = (OldAgeRig, new[] { "spending_level", "child_helped" }),
                ["연애 상대"] = (PartnerRig, new[] { "partner_name", "partner_gender", "broke_slot" }),
                ["결혼 뒤"] = (WeddedRig, new[] { "baby_plan", "plan_due", "home_due" }),
                ["연애 사정"] = (CourtingRig, new[]
                {
                    "partner_since", "partner_place", "meet_wait", "crisis_slot", "crisis_answer", "date_mood",
                    "date_due", "rejected_slot",
                }),
                ["학교 사건"] = (SchoolEventRig, new[] { "school_events", "school_events_done" }),
                ["지난 카드"] = (() => TownRig.AtAcademy(), new[] { "card_year", "last_cards" }),
                ["수능 본 뒤"] = (ExamDoneRig, new[] { "cut_version", "delegate_play" }),
                ["휴학 거절"] = (RefusedLeaveRig, new[] { "refused_slot" }),
                ["자퇴 예약"] = (ReservedDropoutRig, new[] { "dropout_reserved" }),
                ["검정고시 합격"] = (GedRig, new[] { "dropout_slot", "ged_passed", "ged_slot" }),
                ["할 일 예약"] = (ReservedRig, new[] { "reserved_id" }),
                ["학점"] = (GradedRig, new[] { "grade_points", "grade_terms", "grade_last" }),
                ["가게를 접은 뒤"] = (LeftShopRig, new[]
                {
                    "shop_had", "shop_state", "shop_kind", "shop_place_ppb", "shop_stage", "shop_regulars",
                    "shop_year_profit", "shop_slump", "shop_loss_streak", "shop_loss_card", "shop_years",
                    "shop_loan_balance", "shop_loan_months", "shop_debt", "shop_start_slot", "shop_months",
                    "shop_repay", "shop_spot", "shop_inbox_kinds", "shop_inbox_days",
                }),
                ["사직 뒤 가게 준비"] = (ResignedShopRig, new[] { "resigned_career" }),
                ["핸드폰"] = (PhoneRig, new[]
                {
                    "phone_days", "phone_messages", "phone_allowance", "phone_photos", "phone_tap_best", "phone_seed",
                    "phone_months", "phone_spent", "phone_shares",
                    "phone_report_due",
                }),
            };

        private static readonly string[] s_newKeys = s_oldSaves.Values.SelectMany(s => s.Keys).ToArray();

        private static IEnumerable<string> OldSaveNames => s_oldSaves.Keys;

        // 옛 세이브에서 온 새 칸의 값이에요: 없음, 모르는 날(-1), 팀원 둘과 사건 세 종류의 0.
        private static readonly string[] s_asBefore =
            { "0", "false", "\"\"", "[]", "-1", "[-1]", "[0,0]", "[0,0,0]" };

        // 옛 저장에 없으면 켤 때 채우는 칸이에요 (배우자 이름, 게시판 69). 채워지는 것은 OldSpouseGetsANameAndKeepsIt가 봐요.
        private static readonly string[] s_filledOnResume = { "partner_name" };

        // JSON 값 하나: 목록, 글자(따옴표를 품을 수 있어요), 숫자·참거짓.
        private const string JsonValue = "(\\[[^\\]]*\\]|\"(?:\\\\.|[^\"\\\\])*\"|[^,}\\]]+)";

        [TestCaseSource(nameof(OldSaveNames))]
        public void OldSaveWithoutNewKeysResumes(string name)
        {
            using (TownRig saved = s_oldSaves[name].Build())
            {
                string before = SavedJson(saved);
                foreach (string key in s_oldSaves[name].Keys)
                {
                    Assert.That(ValuesOf(before, key).Except(s_asBefore), Is.Not.Empty, key + "에 값이 있는 판이에요");
                }

                AssertResumesAsBefore(OldFiles(saved.Saves.Data), saved.Files);
            }
        }

        // 키가 없는 세이브로 켠 판은 새 세이브로 켠 판과 예전 칸이 모두 같고, 새 칸은 예전처럼이에요.
        private static void AssertResumesAsBefore(MemorySaveStore oldFiles, MemorySaveStore newFiles)
        {
            using (TownRig old = TownRig.Resumed(oldFiles))
            using (TownRig full = TownRig.Resumed(newFiles))
            {
                string json = SavedJson(old);
                Assert.That(WithoutNewKeys(json), Is.EqualTo(WithoutNewKeys(SavedJson(full))), "예전 칸은 그대로예요");
                foreach (string key in s_newKeys.Except(s_filledOnResume))
                {
                    Assert.That(ValuesOf(json, key).Except(s_asBefore), Is.Empty, key + "은 예전과 같아요");
                }
            }
        }

        // 옛 식으로 이미 끝낸 영역이 있는 수능은 옛 컷으로 매겨요 (91차 665: 옛 결과를 지켜요).
        [Test]
        public void OldExamInProgressKeepsOldCuts()
        {
            using (TownRig saved = SuneungRig())
            {
                saved.Call("SaveLife");
                using (TownRig old = TownRig.Resumed(OldFiles(saved.Saves.Data, "exam_cuts")))
                {
                    var admission = old.Get<AdmissionSession>("_admissionSession");
                    for (int area = 1; area < SuneungRules.Areas; area++)
                    {
                        admission.FinishArea(area, 60);
                    }

                    Assert.That(admission.Exam.CutVersion, Is.EqualTo(SuneungRules.PlayCuts));
                }
            }
        }

        // 옛 세이브의 어른은 지난 일(입학·졸업·첫 출근)의 사진이 지금 나이로 생기지 않아요 (게시판 3-5-5).
        [Test]
        public void OldAdultSaveDoesNotBackdatePhotos()
        {
            using (TownRig saved = BusyWorkRig())
            {
                SavedJson(saved);
                Assert.That(saved.Get<Phone>("_phone").Photos, Is.Not.Empty, "지난 일이 있는 판이에요");
                using (TownRig old = TownRig.Resumed(OldFiles(saved.Saves.Data)))
                {
                    old.Call("SaveLife");
                    Assert.That(old.Get<Phone>("_phone").Photos, Is.Empty);
                }
            }
        }

        // 기본값이 0이 아닌 칸이에요: 날을 모르는 사건(-1)은 0일이 아니고, 놓쳐서 업무함에 넣고 다시 저장해도 판이 남아요.
        [Test]
        public void OldSaveKeepsUnknownDays()
        {
            using (TownRig saved = BusyWorkRig())
            {
                saved.Call("SaveLife");
                MemorySaveStore files = OldFiles(saved.Saves.Data);
                using (TownRig resumed = TownRig.Resumed(files))
                {
                    WorkSession work = WorkOf(resumed);
                    Assert.That(work.Events.Active.Day, Is.EqualTo(WorkEvents.UnknownDay));
                    Assert.That(work.Events.ToSave().queue_days, Is.EqualTo(new[] { WorkEvents.UnknownDay }));
                    Assert.That(work.Miss(work.Events.Active), Is.True);
                    resumed.Call("SaveLife");
                }

                using (TownRig again = TownRig.Resumed(files))
                {
                    InboxItem item = WorkOf(again).Inbox.Items.Single();
                    Assert.That((item.Day, item.Assignee), Is.EqualTo((WorkEvents.UnknownDay, InboxItem.Nobody)));
                }
            }
        }

        // 준 코인의 기록이 없는 옛 세이브로 켜도 지난 취업·승진 코인을 한꺼번에 주지 않아요 (게시판 30).
        [Test]
        public void OldSaveDoesNotPayPastCoins()
        {
            using (TownRig saved = BusyWorkRig())
            {
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(OldFiles(saved.Saves.Data)))
                {
                    resumed.PassDay();
                    Assert.That(resumed.Get<Closet>("_closet").Coins, Is.Zero, "되살린 시험판의 옷장은 빈 계정에서 시작해요");
                    Assert.That(resumed.Get<LifeCoins>("_coins").ForPromotion(3), Is.EqualTo(LifeCoins.MomentBonus),
                        "다음 승진은 한 번 몫이에요");
                }
            }
        }

        [Test]
        public void OldSaveListHasEveryNewField()
        {
            var names = new List<string>();
            CollectFields(typeof(SaveData), new HashSet<Type>(), names);
            foreach (string key in s_newKeys)
            {
                Assert.That(names.Count(name => name == key), Is.EqualTo(1), key + ": 저장 칸 하나만의 이름이에요");
            }

            Assert.That(names.Count - s_newKeys.Length, Is.EqualTo(OldFieldCount),
                "저장 칸을 더했으면 s_oldSaves에 그 이름과 값이 있는 판을 적어요");
        }

        private static void CollectFields(Type type, HashSet<Type> seen, List<string> names)
        {
            Type item = type.IsArray ? type.GetElementType()
                : type.IsGenericType ? type.GetGenericArguments()[0] : type;
            if (item.Namespace != typeof(SaveData).Namespace || !seen.Add(item))
            {
                return;
            }

            foreach (FieldInfo field in item.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                names.Add(field.Name);
                CollectFields(field.FieldType, seen, names);
            }
        }

        // 판을 저장한 JSON이에요. 저장할 때마다 달라지는 저장 횟수·때(머리)와 플레이 초는 비워요.
        private static string SavedJson(TownRig rig)
        {
            rig.Call("SaveLife");
            var serializer = new UnitySaveSerializer();
            SaveData data = serializer.FromJson(serializer.ToJson(rig.Saves.Data));
            data.header = new SaveHeader();
            data.life.play_seconds = 0;
            return serializer.ToJson(data);
        }

        private static IEnumerable<string> ValuesOf(string json, string key) =>
            Regex.Matches(json, $"\"{key}\":{JsonValue}").Cast<Match>().Select(match => match.Groups[1].Value);

        private static string WithoutNewKeys(string json) => WithoutKeys(json, s_newKeys);

        private static string WithoutKeys(string json, string[] keys)
        {
            string old = Regex.Replace(json, $",\"(?:{string.Join("|", keys)})\":{JsonValue}", string.Empty);
            foreach (string key in keys)
            {
                Assert.That(old, Does.Not.Contain($"\"{key}\""), "키가 정말 없어요");
            }

            return old;
        }

        // 새 칸을 모르는 앱이 쓴 세이브 파일이에요. 읽는 쪽은 게임의 직렬화기 그대로예요.
        // keys를 주면 그 칸만 없는 세이브예요. 안 주면 새 칸이 모두 없어요.
        private static MemorySaveStore OldFiles(SaveData data, params string[] keys)
        {
            var files = new MemorySaveStore();
            var serializer = new OldAppSerializer(keys.Length > 0 ? keys : s_newKeys);
            new SaveSystem(files, serializer, SaveKeys.App).Save(data);
            return files;
        }

        private sealed class OldAppSerializer : ISaveSerializer
        {
            private readonly UnitySaveSerializer _game = new UnitySaveSerializer();
            private readonly string[] _keys;

            public OldAppSerializer(string[] keys) => _keys = keys;

            public string ToJson(SaveData data) => WithoutKeys(_game.ToJson(data), _keys);

            public SaveData FromJson(string json) => _game.FromJson(json);
        }

        // ---- 새 칸에 값이 있는 판 ----

        // 재능 카드로 시작해 국어를 끝내고 수학을 시작했어요.
        private static TownRig SuneungRig()
        {
            TownRig rig = TownRig.Build();
            EnterAfterHighSchool(rig, "female", GaugeType.Language);
            var admission = rig.Get<AdmissionSession>("_admissionSession");
            admission.StartExam(SuneungRules.Science);
            admission.FinishArea(0, 60);
            admission.StartArea();
            rig.Call("ShowExamArea");
            return rig;
        }

        // 네 영역을 모두 맡겨 수능 결과를 보고 있어요.
        private static TownRig ExamDoneRig()
        {
            TownRig rig = TownRig.Build();
            EnterAfterHighSchool(rig, "female", GaugeType.Language);
            rig.Get<AdmissionSession>("_admissionSession").ChooseTrack(SuneungRules.Science);
            rig.Call("ShowExamResult");
            return rig;
        }

        // 알바 휴학 한 해를 마치고 대학으로 돌아왔어요. 휴학 종류는 기간이 끝날 때 적어요.
        private static TownRig AfterLeaveRig()
        {
            TownRig rig = LeaveRig();
            SpanDays(rig, SpanLoop.DaysInSpan);
            rig.Call("OnPopupConfirmed");
            return rig;
        }

        // 첫 문항에서 보기 하나를 지우고 답해 정답이 보이는 채예요. E급은 보기가 2개라 지울 것이 없어요.
        private static TownRig CodingTestRig()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            jobs.ReachSeason(Career.Developer);
            jobs.School.Gauges.Set(JobPrepRules.CareerAbility(Career.Developer, Education.HighSchool), 100);
            TownRig rig = TownRig.WithPlay(jobs);
            rig.Call("ShowCompanyPick");
            rig.Call("OnCompanyApply", "C");
            rig.Call("OnQuizHelp", JobPresenter.CodingTitle);
            rig.Call("OnQuizAnswered", JobPresenter.CodingTitle, LeftOption(jobs.Job.Current.CodingTest));
            return rig;
        }

        private static TownRig PromotionExamRig()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            TownRig rig = TownRig.WithPlay(jobs, ExamYearWork(jobs));
            rig.Call("NextSlot"); // 승진 시험 안내 카드
            rig.Call("StartExam");
            rig.Call("OnExamAnswered", 1);
            return rig;
        }

        // 지우지 않은 보기예요. 첫 보기(0)는 picked의 기본값과 같아서 빼요.
        private static int LeftOption(InterviewSession run) => Enumerable.Range(1, run.Current.Options.Count - 1)
            .First(option => !run.Current.Removed.Contains(option));

        // 맡긴 일이 있는 팀원 둘, 업무함의 일, 떠 있는 사건과 줄 선 사건, 큰 글자, 코인을 준 기록, 본 말 풀이가 모두 있어요.
        private static TownRig BusyWorkRig()
        {
            TownRig rig = WorkingRig();
            WorkSession work = WorkOf(rig);
            work.Team.Hire();
            int junior = work.Team.Hire().NameIndex;
            var overtime = new InboxItem(WorkEventKind.ForcedOvertime, 5);
            work.Inbox.Add(overtime);
            Assert.That(work.Delegate(overtime, junior), Is.True);
            work.Team.Assign(0, Dept.Planning); // 올해 바꾼 후배도 저장해요 (부서 없음이면 어느 직급이든 맞아요)
            work.Team.Assign(0, Dept.None);
            work.Inbox.Add(new InboxItem(WorkEventKind.DeadlineOvertime, 7, junior));
            work.Events.Clear();
            work.Events.Restore(new WorkEventsSaveData
            {
                has_active = true, active_kind = (int)WorkEventKind.ForcedOvertime, active_day = 9,
                active_remaining = WorkEvents.LifeSeconds,
                queue = { (int)WorkEventKind.DeadlineOvertime }, queue_days = { 10 },
            });
            rig.Saves.Data.account.settings.large_text = true;
            rig.Saves.Data.account.seen_words = 1;
            rig.Saves.Data.account.purchases.Add(
                new PurchaseData { transaction_id = "t1", product_id = "outfit_premium_campus", bought_at = 1L });
            rig.Get<LifeCoins>("_coins").ForPromotion(2); // 취업 코인은 첫 출근 때 이미 받았어요
            return rig;
        }

        // 놓친 수업 사건 하나가 "할 일"에 있어요.
        private static TownRig SchoolEventRig()
        {
            TownRig rig = TownRig.AtAcademy();
            var events = rig.Get<SchoolEvents>("_schoolEvents");
            int kind = (int)SchoolEventKind.Class;
            events.Restore(new List<int> { kind, 20, 0, 1, kind, 40, 0, 1 });
            events.Choose(events.Missed[0], 0, rig.Session);
            return rig;
        }

        private static TownRig RefusedLeaveRig()
        {
            TownRig rig = TownRig.Build();
            EnterUniversity(rig, "female");
            rig.Call("OnLeaveDeclined");
            return rig;
        }

        private static TownRig GradedRig()
        {
            TownRig rig = RefusedLeaveRig();
            rig.Session.Choose(rig.Session.BeginSlot().Affordable[0]); // 2학년 1학기 칸
            rig.Call("NextSlot"); // 다음 칸의 카드를 저장해서 옛 세이브도 같은 카드예요
            return rig;
        }

        private static TownRig ReservedDropoutRig()
        {
            TownRig rig = TownRig.AtAcademy();
            rig.Session.ReserveDropout();
            return rig;
        }

        // 고1 끝에 자퇴해 고3까지 보내고 검정고시에 붙은 뒤 수능 결과를 보고 있어요. 고교 칸 중간이 아니라서,
        // 자퇴 칸을 지운 세이브도 같은 화면으로 이어져요.
        private static TownRig GedRig()
        {
            PrototypeRulesData rules = TestData.Rules();
            var school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), rules, new SystemRandom(7));
            school.Start(rules.allowance_per_slot.Length - 1, "female", TestData.GeneralHigh);
            school.ReserveDropout();
            PlaySchoolSlots(school, GameCalendar.SlotsPerYear);
            school.ApplyDropout();
            PlaySchoolSlots(school, 2 * GameCalendar.SlotsPerYear);
            school.Gauges.Set(GaugeType.Language, DropoutRules.PassSum);
            Assert.That(school.TakeGed(), Is.True);
            TownRig rig = TownRig.Build();
            rig.UseSchool(school, rules);
            rig.Call("BuildSessions");
            rig.Set("_lifeActive", true);
            rig.Get<AdmissionSession>("_admissionSession").ChooseTrack(SuneungRules.Science);
            rig.Call("ShowExamResult");
            return rig;
        }

        private static void PlaySchoolSlots(SchoolLifeSession school, int slots)
        {
            for (int i = 0; i < slots; i++)
            {
                PlaySchoolSlot(school);
            }
        }

        private static TownRig ReservedRig()
        {
            TownRig rig = TownRig.AtAcademy();
            rig.Loop.Reserve(rig.Session.OptionsAt(Place.Academy, rig.Session.SlotsDone + 1)[0]);
            return rig;
        }

        private static TownRig PhoneRig()
        {
            TownRig rig = TownRig.AtAcademy();
            var phone = rig.Get<Phone>("_phone");
            for (int i = 0; i < Phone.MarketMonthDays; i++)
            {
                phone.PassDay(PhoneStage.High, false, false);
            }

            phone.AddAllowance(1000);
            phone.AddPhoto(PhotoKind.Entrance, 17);
            phone.RecordTaps(3);
            phone.Buy(0);
            phone.ReportDue = true;
            return rig;
        }

        // 가게를 열었다가 접고 진로를 다시 고르는 해예요. 가게 칸마다 값이 있어요 (게시판 13).
        private static TownRig LeftShopRig()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            jobs.Job.ShopUnlocked = true;
            jobs.Job.ChooseCareer(Career.Shop);
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                jobs.Do(JobPrepRules.RestId);
            }

            jobs.Job.OpenShop();
            jobs.Job.LeaveShop();
            TownRig rig = TownRig.WithPlay(jobs);
            var shop = new ShopSession(rig.Session, new LoanLedger(), new ConstantRandom(0.5));
            shop.Restore(new LifeData
            {
                shop_state = (int)ShopState.Left, shop_kind = (int)ShopKind.Cafe, shop_place_ppb = 1_040_000_000,
                shop_stage = 1, shop_regulars = 5, shop_year_profit = 7, shop_slump = true, shop_loss_streak = 2,
                shop_loss_card = true, shop_years = { 5L }, shop_loan_balance = 1000, shop_loan_months = 30,
                shop_debt = 9, shop_start_slot = 3, shop_months = 4, shop_repay = 5,
                shop_spot = (int)ShopSpot.Station,
                shop_inbox_kinds = { (int)WorkEventKind.PartTimer }, shop_inbox_days = { 3 },
            });
            rig.Set("_shop", shop);
            return rig;
        }

        // 사직하고 재취준 해에 자영업을 골라 첫 칸을 지나는 중이에요 (결정 693).
        private static TownRig ResignedShopRig()
        {
            JobPlay jobs = EndingFlowTests.Hired(out WorkSession work);
            jobs.Job.ShopUnlocked = true;
            TownRig rig = EndingFlowTests.Rig(jobs, work);
            work.Events.Clear();
            work.RequestResign();
            EndingFlowTests.SettleOnly(rig, jobs);
            jobs.Job.ChooseCareer(Career.Shop);
            rig.Call("NextSlot");
            return rig;
        }

        private static TownRig OldAgeRig()
        {
            TownRig rig = EndingFlowTests.Retired(out _, out _);
            var finance = rig.Get<FinanceSession>("_finance");
            finance.SetSpending(2);
            finance.TakeChildHelp();
            rig.Call("NextSlot");
            return rig;
        }
    }
}
