using System;
using System.Linq;
using System.Reflection;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Save;
using NthLife.Tests;
using NthLife.UI.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 장면 빌더가 만드는 그대로의 컨트롤러로 마을을 돌려 보는 테스트 도우미예요. 사설 메서드는 반사로 불러요.
    /// 지도는 Update가 돌지 않아서 <see cref="StepMap"/>으로 걸려요. 반복은 모두 횟수 제한이 있어요.
    /// </summary>
    internal sealed class TownRig : IDisposable
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private const int MaxSteps = 400;
        private const float MapStep = 0.1f;
        private const int MaxSeeds = 50;
        private const string BuilderMethod = "CreateCanvas";

        // 반사로 쓰는 컨트롤러 사설 멤버를 모두 여기에만 적어요 (이름, 메서드인지). Build가 먼저 모두 있는지 보고, 없으면
        // "PrototypeGameController.<이름> not found"로 실패해요. Get·Set·Call은 이 표에 있는 이름만 받아요.
        private static readonly (string Name, bool IsMethod)[] s_members =
        {
            ("_grade", false), ("_result", false), ("_loop", false), ("_session", false), ("_rules", false), ("_presenter", false),
            ("_work", false), ("_shop", false),
            ("_shopRandom", false), ("_workPresenter", false), ("_speed", false), ("_locked", false),
            ("_shopEventRandom", false), ("RefreshHud", true), ("WorkTodo", true),
            ("_workCard", false), ("_moneyMenu", false), ("_moneyTab", false), ("_moneyPresenter", false),
            ("_finance", false), ("_job", false),
            ("Start", true), ("BeginLife", true), ("OnChoicePicked", true), ("NewLoop", true), ("ShowOnly", true),
            ("NextSlot", true), ("PassFreeDay", true), ("NewWord", true),
            ("Advance", true), ("ShowDay", true), ("ShowHint", true), ("TapPlace", true),
            ("OnResultConfirmed", true), ("OnSpeedPressed", true), ("StartSpan", true), ("FinishPlaceSlot", true),
            ("PopupOpen", true), ("TimeRuns", true), ("ClearWork", true), ("OnYearEndConfirmed", true),
            ("OpenWorkEvent", true), ("AttachFinance", true), ("OpenMoneyMenu", true), ("CloseMoneyMenu", true),
            ("ShowFinanceNews", true), ("ShowLotteryResult", true), ("OnMoneyPut", true), ("OnMoneyTake", true),
            ("OnMoneyJoin", true), ("OnMoneyCancel", true), ("OnMoneyBuy", true), ("OnMoneySell", true),
            ("OnMoneyNewspaper", true), ("OnMoneyPayLiving", true),
            ("OnMoneyTicket", true), ("OnRejoinHired", true), ("NewMoneyActions", true),
            ("TickWorkEvents", true), ("OnTransferHired", true),
            ("BeforeWorkSettle", true), ("AfterWorkSettle", true), ("RejoinJobSearchIfResigned", true),
            ("_saves", false), ("_closet", false), ("OpenMenu", true), ("OpenShop", true), ("OpenSettings", true),
            ("OnSettingToggled", true), ("OnOutfitChanged", true),
            ("OnApplicationPause", true), ("OpenCloset", true),
            ("_closetView", false), ("_start", false), ("ShowFinal", true), ("OnStopHere", true),
            ("_clock", false), ("_achievements", false), ("_attendanceNews", false), ("_achievementNews", false),
            ("OpenAchievements", true), ("OnTitleTapped", true), ("CheckWorkAchievements", true),
            ("TryResumeLife", true), ("SaveLife", true), ("LifeSectionsFor", true), ("BuildSessions", true),
            ("_admissionSession", false), ("_admissionPresenter", false), ("_university", false),
            ("_universityPresenter", false), ("_jobPresenter", false), ("_quizRun", false), ("_examRun", false),
            ("_span", false), ("_nightWalk", false), ("_quiz", false), ("_examResult", false), ("_trackPick", false),
            ("_applyResult", false), ("StartWork", true), ("ShowJoin", true), ("ShowCompanyPick", true),
            ("OnCompanyApply", true), ("OnQuizAnswered", true), ("ShowInterviewResult", true), ("StartExam", true),
            ("OnExamAnswered", true), ("OnSeekTransfer", true), ("ShowTrackPick", true), ("ShowExamResult", true),
            ("OnJobMilitary", true), ("StartJobSearch", true), ("get_CanSaveLife", true), ("StartTour", true),
            ("StartLife", true), ("OnOfferInterview", true), ("_companyPick", false),
            ("_spanEnd", false), ("_claimedEvent", false), ("_lifeActive", false), ("_random", false),
            ("_afterPopup", false), ("_tapRush", false), ("_familyEvent", false), ("_graduation", false),
            ("_careerPick", false), ("_hire", false), ("_leavePick", false),
            ("ClaimWorkEvent", true), ("OnDeadlineStart", true), ("OnOvertimeDeclined", true),
            ("OnLeaveTaken", true), ("OnServeMilitary", true), ("OnEnrollNext", true), ("OnPopupConfirmed", true),
            ("OnApplied", true), ("RefreshTown", true), ("_afterTransfer", false),
            ("RunOffline", true), ("_yearEnd", false), ("_offlineRunning", false), ("_choice", false),
            ("_hospital", false), ("_delay", false), ("_resultCategory", false), ("OnLeaveDeclined", true),
            ("OnBubbleTapped", true), ("OnPlaceTapped", true), ("_planBar", false),
            ("_phone", false), ("_phoneView", false), ("_taps", false), ("ShowPhone", true), ("OnPhoneTodo", true),
            ("OnMoneyJoin", true), ("OnMoneyPut", true), ("OnPhoneDay", true),
            ("SkipPastPhotos", true),
            ("OnTermSettled", true), ("OnMovePicked", true), ("OnMoneyPayShop", true), ("ShowCard", true), ("OnHospitalConfirmed", true), ("Update", true),
            ("OnHouseBuy", true), ("OnHouseSell", true), ("OnHouseBought", true), ("AddHousingLines", true),
            ("ClearSpan", true), ("_atOffice", false), ("_offlineRepaid", false),
            ("_offlineSubsidy", false), ("_familyRandom", false),
            ("_delegateRandom", false), ("_loveNote", false), ("RollFamilyAtSlotEnd", true),
            ("_endings", false), ("_earlyEnd", false), ("NewRetirement", true),
            ("_final", false), ("CloseWorkCard", true),
            ("_enrollResult", false), ("OnGradeAction", true), ("OnDeadlineSnack", true),
            ("OnSchoolPicked", true), ("_admission", false), ("_name", false), ("AbandonLife", true),
            ("ShowAlbum", true), ("_suneungPlay", false), ("ShowExamArea", true),
            ("_rival", false), ("_rivalNames", false), ("_partner", false), ("_cryRandom", false),
            ("OnSleepChanged", true), ("OnBubbleTapped", true), ("ShowHeadMark", true), ("_celebrate", false),
            ("OpenFamilyMenu", true), ("ShowFamilyCardIfDue", true), ("ShowFamilyCards", true),
            ("_familyFloats", false), ("ShowOldAge", true),
            ("_loveRandom", false), ("_saveNotice", false), ("ShowRivalStep", true),
            ("_schoolEventsOff", false), ("_schoolEvents", false),
            ("OnWithdraw", true), ("StartInterviewQuiz", true), ("OnNextYear", true),
            ("OnSchoolDay", true), ("ConfirmMockTrade", true),
            ("OnProposeMenu", true), ("OnProposed", true), ("ShowFamilyAtHome", true),
            ("OnQuizNext", true), ("OnQuizHelp", true), ("OnExamNext", true), ("OnExamHelp", true),
            ("OnWorkDay", true), ("get_JobSeekingYear", true), ("PassJobSeekingDayOffline", true),
            ("OnCareerPicked", true), ("Facts", true), ("SettlementFacts", true), ("RetireMenuButton", true),
            ("get_RetiredPay", true),
            ("OpenCompanyCard", true), ("OpenLifePoints", true), ("SyncTeamRest", true), ("ShowInbox", true),
            ("OnRushFinished", true), ("_sound", false), ("LateUpdate", true), ("ShowYearEnd", true),
            ("ShowFamilyFloats", true), ("ShowAchievementNews", true),
            ("_pendingTier", false), ("OnGenderChosen", true), ("ShowGraduation", true),
            ("_termBill", false), ("_assets", false), ("_coins", false), ("ShowWaitingSlot", true), ("_store", false),
            ("OnMenuPressed", true), ("TargetTerm", true), ("StepName", true),
            ("get_CurrentPhoneStage", true), ("OnRetake", true), ("_pathPick", false), ("ShowPathPick", true),
            ("_ads", false), ("_signIn", false), ("_dailyRandom", false),
            ("OnApply", true), ("OnJunior", true), ("OnMajorAnswered", true), ("OnMajorNext", true),
        };

        /// <summary>시계를 따로 주지 않을 때 쓰는 날짜예요 (2026-12-09 수요일). 테스트가 실제 날짜에 기대지 않게 해요.</summary>
        public static readonly DateTime DefaultDay = new DateTime(2026, 12, 9);

        private GameObject _canvas;

        public PrototypeGameController Controller { get; private set; }

        /// <summary>세이브 파일 대신 쓰는 메모리 저장소예요. 실제 persistentDataPath는 건드리지 않아요 (결정 299).</summary>
        public MemorySaveStore Files { get; private set; }

        /// <summary>컨트롤러가 쥔 세이브 창구.</summary>
        public GameSaveStore Saves => Get<GameSaveStore>("_saves");

        /// <summary>메모리 저장소에 쓴 내용을 새 창구로 다시 불러와요 (앱을 껐다 켠 것과 같아요).</summary>
        public GameSaveStore Reload() => NewSaves(Files, true);

        /// <summary>메모리 저장소를 감싼 창구를 만들어요. load가 true면 바로 불러와요.</summary>
        public static GameSaveStore NewSaves(MemorySaveStore files, bool load)
        {
            var saves = new GameSaveStore(new SaveSystem(files, new UnitySaveSerializer(), SaveKeys.App));
            if (load)
            {
                saves.Load();
            }

            return saves;
        }

        public TownMap Map => Get<GradeView>("_grade").Map;

        public TownLoop Loop => Get<TownLoop>("_loop");

        public SchoolLifeSession Session => Get<SchoolLifeSession>("_session");

        public GradeView Grade => Get<GradeView>("_grade");

        /// <summary>
        /// 컨트롤러와 화면을 만들고 Start까지 불러요 (시작 화면). 반사로 쓸 멤버를 먼저 모두 확인해요.
        /// 세이브는 항상 메모리 저장소(files, 없으면 빈 것)에 이어서, 실제 폴더에는 쓰지 않아요.
        /// </summary>
        public static TownRig Build(MemorySaveStore files = null, IClock clock = null)
        {
            CheckMembers();
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            MethodInfo create = typeof(PrototypeSceneBuilder).GetMethod(
                BuilderMethod, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(create, Is.Not.Null, $"PrototypeSceneBuilder.{BuilderMethod} not found");
            var controller = (PrototypeGameController)create.Invoke(null, new object[] { assets });
            var rig = new TownRig { Controller = controller, Files = files ?? new MemorySaveStore() };
            rig.Set("_saves", NewSaves(rig.Files, false));
            rig.Set("_clock", clock ?? new FakeClock { Today = DefaultDay, UtcNow = DefaultDay }); // 실제 날짜는 안 써요
            // 가족 굴림은 늘 "아무 일 없음"이에요: 가족 테스트만 바꿔요. Start(켤 때 꺼 둔 진행 포함)보다 먼저 넣어요.
            rig.Set("_familyRandom", new ConstantRandom(0.99));
            rig.Set("_delegateRandom", new PlayRandom()); // 수능 [맡기기]의 놀이 점수는 늘 65예요
            // 흐름 테스트는 라이벌 없이 돌려요 (카드가 끼지 않게). RivalFlowTests만 이름 목록을 되돌려요.
            rig.Set("_rivalNames", Array.Empty<string>());
            rig.Set("_schoolEventsOff", true); // 학교 사건도 끄고 돌려요. SchoolEventFlowTests만 켜요
            rig.Controller.BuildViews();
            rig._canvas = rig.Get<GradeView>("_grade").transform.root.gameObject;
            rig.Call("Start");
            return rig;
        }

        /// <summary>
        /// 새 인생(일반고, 가장 넉넉한 형편)을 시작하고, 첫 칸에서 학원 보기를 골라 학원에 도착해요. 보기를 뽑는 난수는
        /// 고정 시드라서, 첫 칸에 학원 보기가 나오는 첫 시드를 차례로 찾아요(매번 같은 시드).
        /// </summary>
        public static TownRig AtAcademy(MemorySaveStore files = null, IClock clock = null)
        {
            TownRig rig = Build(files, clock);
            ChoiceData academy = null;
            for (int seed = 0; seed < MaxSeeds && academy == null; seed++)
            {
                academy = rig.BeginSeeded(seed);
            }

            Assert.That(academy, Is.Not.Null, "첫 칸에 학원 보기가 나오는 시드가 있어요");
            rig.Call("OnChoicePicked", academy);
            rig.StepMap();
            Assert.That(rig.Loop.Place, Is.EqualTo(Place.Academy));
            Assert.That(rig.Loop.Arrived, Is.True);
            return rig;
        }

        // 그 시드의 세션으로 새 인생을 시작하고 첫 칸의 학원 보기를 돌려줘요 (없으면 null).
        private ChoiceData BeginSeeded(int seed)
        {
            var rules = Get<PrototypeRulesData>("_rules");
            var session = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), rules, new SystemRandom(seed));
            Set("_session", session);
            Set("_presenter", new PrototypePresenter(session, rules, TestData.Schools()));
            Call("BeginLife", rules.allowance_per_slot.Length - 1, "female", TestData.GeneralHigh);
            return Loop.Slot.Affordable.FirstOrDefault(c => Places.Of(c) == Place.Academy);
        }

        /// <summary>직장 판(WorkPlay)의 세션을 컨트롤러에 넣고 첫 직장 칸을 시작해 집에 도착해요.</summary>
        public static TownRig AtWork(WorkPlay play, MemorySaveStore files = null)
        {
            TownRig rig = Enter(play.School, play.Rules, play.Work, play.Presenter(), null, null, files);
            rig.StepMap();
            Assert.That(rig.Loop.Arrived, Is.True);
            return rig;
        }

        /// <summary>
        /// 한 해를 마친 직장 판을 돈 세션과 함께 컨트롤러에 넣고 결산 카드를 띄운 채로 둬요 (칸은 시작하지 않아요).
        /// </summary>
        public static TownRig AtYearEnd(WorkPlay play, FinanceSession finance) =>
            Enter(play.School, play.Rules, play.Work, play.Presenter(), finance, null);

        /// <summary>
        /// 취업 세션까지 이은 판이에요: 사직을 내고 한 해를 마친 직장을 돈 세션과 함께 넣어요. 연말 결산 뒤 취준 해로 돌아가는
        /// 재입사 흐름(OnRejoinHired)을 돌려 볼 수 있어요.
        /// </summary>
        public static TownRig AtYearEnd(JobPlay jobs, WorkSession work, FinanceSession finance) =>
            Enter(jobs.School, jobs.Rules, work, new WorkPresenter(jobs.School, work, jobs.Rules), finance, jobs.Job);

        /// <summary>
        /// 취업 판(JobPlay)의 세션 모두(학교·입시·대학·취준, 있으면 직장)를 컨트롤러에 넣고 마을을 띄워요. 칸은 시작하지
        /// 않아요. 판 저장·이어 하기 테스트가 실제 판과 같은 짝(대학 장부·취준·직장)으로 저장하게 해요 (구현계획_저장 Task 5a).
        /// </summary>
        public static TownRig WithPlay(JobPlay jobs, WorkSession work = null)
        {
            TownRig rig = Build();
            rig.Call("BeginLife", 0, "male", TestData.GeneralHigh); // 모습·화면을 갖춘 뒤 세션을 바꿔요
            rig.Set("_rules", jobs.Rules);
            rig.UseSchool(jobs.School, jobs.Rules);
            rig.Set("_admissionSession", jobs.Admission);
            rig.Set("_admissionPresenter", new AdmissionPresenter(
                jobs.School, jobs.Admission, jobs.Rules, TestData.Schools(), TestData.Universities()));
            rig.Set("_university", jobs.Univ);
            rig.Get<PrototypePresenter>("_presenter").SetUniversity(jobs.Univ);
            rig.Set("_universityPresenter", new UniversityPresenter(jobs.School, jobs.Univ, jobs.Rules));
            rig.Set("_job", jobs.Job);
            rig.Set("_jobPresenter", new JobPresenter(jobs.School, jobs.Job, jobs.Rules));
            rig.UseWork(work, jobs.Rules);
            rig.Set("_loop", rig.Call("NewLoop"));
            rig.Call("ShowOnly", rig.Grade);
            return rig;
        }

        /// <summary>그 학교 세션과 발표자를 넣어요.</summary>
        public void UseSchool(SchoolLifeSession school, PrototypeRulesData rules)
        {
            Set("_session", school);
            Set("_presenter", new PrototypePresenter(school, rules, TestData.Schools()));
        }

        private void UseWork(WorkSession work, PrototypeRulesData rules)
        {
            Get<PrototypePresenter>("_presenter").SetWork(work);
            Set("_work", work);
            Set("_workPresenter", work != null ? new WorkPresenter(Session, work, rules) : null);
        }

        /// <summary>
        /// 그 저장소의 판을 새 컨트롤러로 이어 해요 (앱을 껐다 켠 것과 같아요). 빈 저장소로 켠 뒤 저장소를 바꿔 이어 하기를
        /// 직접 불러요. 이어 하기에 성공해야 해요.
        /// </summary>
        public static TownRig Resumed(MemorySaveStore files)
        {
            TownRig rig = Build();
            rig.Set("_saves", NewSaves(files, true));
            rig.Set("_attendanceNews", string.Empty); // Build가 빈 저장소에 찍은 도장이에요. 이 파일의 소식이 아니에요.
            Assert.That((bool)rig.Call("TryResumeLife"), Is.True, "저장한 판을 이어 해요");
            return rig;
        }

        private static TownRig Enter(SchoolLifeSession school, PrototypeRulesData rules, WorkSession work,
            WorkPresenter workPresenter, FinanceSession finance, JobSearchSession job, MemorySaveStore files = null)
        {
            TownRig rig = Build(files);
            rig.Call("BeginLife", 0, "male", TestData.GeneralHigh); // 모습·화면을 갖춘 뒤 세션을 바꿔요
            rig.Set("_rules", rules);
            rig.UseSchool(school, rules);
            rig.Get<PrototypePresenter>("_presenter").SetWork(work);
            rig.Set("_work", work);
            rig.Set("_workPresenter", workPresenter);
            rig.Set("_job", job);
            // 취준 세션이 없는 직장 판은 게임에서 생기지 않는 판이라 저장할 수 없어요. 판 저장은 끄고 계정만 써요 (Task 5b).
            rig.Set("_lifeActive", job != null);
            rig.Set("_loop", rig.Call("NewLoop"));
            if (finance != null)
            {
                rig.Call("AttachFinance", finance);
            }

            rig.Call("ShowOnly", rig.Get<GradeView>("_grade"));
            rig.Call("NextSlot");
            return rig;
        }

        /// <summary>표의 멤버가 컨트롤러에 모두 있는지 봐요. 없으면 그 이름을 대며 실패해요.</summary>
        public static void CheckMembers()
        {
            foreach ((string name, bool isMethod) in s_members)
            {
                string missing = Missing(name, isMethod);
                Assert.That(missing, Is.Null, missing);
            }
        }

        /// <summary>컨트롤러에 그 사설 멤버가 없으면 "PrototypeGameController.<이름> not found", 있으면 null이에요.</summary>
        public static string Missing(string name, bool isMethod)
        {
            bool found = isMethod
                ? typeof(PrototypeGameController).GetMethods(Private).Any(m => m.Name == name)
                : typeof(PrototypeGameController).GetField(name, Private) != null;
            return found ? null : $"PrototypeGameController.{name} not found";
        }

        public T Get<T>(string field) => (T)Field(field).GetValue(Controller);

        public void Set(string field, object value) => Field(field).SetValue(Controller, value);

        public object Call(string method, params object[] args)
        {
            if (method == "AttachFinance" && args.Length == 1 && args[0] is FinanceSession finance)
            {
                finance.Housing.AskMove(); // 미리 만든 돈 세션은 첫 입사를 거치지 않아서 이사 카드가 필요 없어요 (H7)
            }

            return Method(method, args.Length).Invoke(Controller, args);
        }

        private static FieldInfo Field(string name)
        {
            Listed(name, false);
            FieldInfo info = typeof(PrototypeGameController).GetField(name, Private);
            Assert.That(info, Is.Not.Null, $"PrototypeGameController.{name} not found");
            return info;
        }

        private static MethodInfo Method(string name, int argCount)
        {
            Listed(name, true);
            MethodInfo info = typeof(PrototypeGameController).GetMethods(Private)
                .SingleOrDefault(m => m.Name == name && m.GetParameters().Length == argCount);
            Assert.That(info, Is.Not.Null, $"PrototypeGameController.{name} not found");
            return info;
        }

        private static void Listed(string name, bool isMethod) =>
            Assert.That(s_members.Contains((name, isMethod)), Is.True, $"TownRig 멤버 표에 {name}이 없어요");

        /// <summary>배속 버튼을 그 배속(1·2·4)이 될 때까지 눌러요.</summary>
        public void PressSpeedTo(int speed)
        {
            for (int i = 0; i < 3 && Get<int>("_speed") != speed; i++)
            {
                Call("OnSpeedPressed");
            }

            Assert.That(Get<int>("_speed"), Is.EqualTo(speed));
        }

        /// <summary>한 프레임처럼 시간을 흘리고(Advance) 날짜 줄·말풍선·안내를 그려요. 지도는 걷지 않아요.</summary>
        public void Frame(float seconds)
        {
            Call("Advance", seconds);
            Call("ShowDay");
            Call("ShowHint");
        }

        /// <summary>직장의 낮(회사 장면)이 끝나는 18시까지 시간을 보내요 (E-01).</summary>
        public void GoOffWork()
        {
            for (int i = 0; i < 2000 && Loop.ClockMinutes < 18 * 60; i++)
            {
                Frame(TownLoop.MaxStep / 10f);
            }
        }

        /// <summary>칸 안에서 꼭 하루를 지나요 (DayClock과 같은 방법). 지도는 걷지 않아요.</summary>
        public void PassDay()
        {
            TownLoop loop = Loop;
            float saved = loop.Speed;
            float remaining = (loop.DayIndex + 1) * GameCalendar.DaySeconds - loop.Elapsed;
            loop.Speed = Math.Max(remaining, 1e-3f) / TownLoop.MaxStep * 1.0001f;
            Frame(TownLoop.MaxStep);
            loop.Speed = saved;
        }

        /// <summary>조건이 될 때까지 하루씩 지나요 (한 해를 넘으면 실패).</summary>
        public void PassDaysUntil(Func<bool> done)
        {
            for (int i = 0; i <= GameCalendar.DaysInYear && !done(); i++)
            {
                PassDay();
            }

            Assert.That(done(), Is.True, "한 해 안에 조건이 돼요");
        }

        /// <summary>칸 사이 쉬는 시간을 흘려 다음 칸이 시작될 때까지 기다려요.</summary>
        public void WaitForNextSlot()
        {
            for (int i = 0; i < MaxSteps && Loop.Slot == null; i++)
            {
                Frame(TownLoop.MaxStep);
            }

            Assert.That(Loop.Slot, Is.Not.Null, "쉬는 시간이 끝나면 다음 칸이 시작돼요");
        }

        /// <summary>줄 서 있는 떠오르는 글자를 모두 흘려보내요 (게시판 61).</summary>
        public void DrainFloats()
        {
            for (int i = 0; i < 8 && Map.FloatText.Length > 0; i++)
            {
                Map.Step(TownMap.FloatSeconds);
            }
        }

        /// <summary>지도가 도착할 때까지 걸려요.</summary>
        public void StepMap()
        {
            for (int i = 0; i < MaxSteps && Map.Walking; i++)
            {
                Map.Step(MapStep);
            }

            Assert.That(Map.Walking, Is.False, "지도가 도착해요");
        }

        /// <summary>
        /// 해가 바뀐 때(끝난 해와 다음 칸의 시간 글자가 달라요) 상단 시간 칩이 다음 칸(새 해)을 가리키는지 봐요 (결정 575).
        /// </summary>
        public void AssertTimeChipIsNextSlot(string because)
        {
            var presenter = Get<PrototypePresenter>("_presenter");
            string next = presenter.Grade(false).Hud.Time;
            Assert.That(presenter.Grade(true).Hud.Time, Is.Not.EqualTo(next), "해가 바뀐 때예요: " + because);
            Assert.That(Grade.Hud.TimeText, Is.EqualTo(next), because);
        }

        /// <summary>생존 게이지를 가득 채워 다음 칸이 멈추거나 입원하지 않게 해요.</summary>
        public void Refill()
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                Session.Gauges.Set(type, 100);
            }
        }

        public void Dispose()
        {
            if (Controller != null)
            {
                UnityEngine.Object.DestroyImmediate(Controller.gameObject);
            }

            if (_canvas != null)
            {
                UnityEngine.Object.DestroyImmediate(_canvas);
            }
        }
    }
}
