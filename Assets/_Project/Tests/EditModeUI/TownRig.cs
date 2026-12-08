using System;
using System.Linq;
using System.Reflection;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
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

        private GameObject _canvas;

        public PrototypeGameController Controller { get; private set; }

        public TownMap Map => Get<GradeView>("_grade").Map;

        public TownLoop Loop => Get<TownLoop>("_loop");

        public SchoolLifeSession Session => Get<SchoolLifeSession>("_session");

        /// <summary>컨트롤러와 화면을 만들고 Start까지 불러요 (시작 화면).</summary>
        public static TownRig Build()
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            MethodInfo create = typeof(PrototypeSceneBuilder).GetMethod(
                "CreateCanvas", BindingFlags.Static | BindingFlags.NonPublic);
            var controller = (PrototypeGameController)create.Invoke(null, new object[] { assets });
            var rig = new TownRig { Controller = controller };
            rig.Controller.BuildViews();
            rig._canvas = rig.Get<GradeView>("_grade").transform.root.gameObject;
            rig.Call("Start");
            return rig;
        }

        /// <summary>
        /// 새 인생(일반고, 가장 넉넉한 형편)을 시작하고, 첫 칸에서 학원 보기를 골라 학원에 도착해요. 보기를 뽑는 난수는
        /// 고정 시드라서, 첫 칸에 학원 보기가 나오는 첫 시드를 차례로 찾아요(매번 같은 시드).
        /// </summary>
        public static TownRig AtAcademy()
        {
            TownRig rig = Build();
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
        public static TownRig AtWork(WorkPlay play)
        {
            TownRig rig = Build();
            rig.Call("BeginLife", 0, "male", TestData.GeneralHigh); // 모습·화면을 갖춘 뒤 세션을 바꿔요
            var presenter = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            presenter.SetWork(play.Work);
            rig.Set("_session", play.School);
            rig.Set("_rules", play.Rules);
            rig.Set("_presenter", presenter);
            rig.Set("_work", play.Work);
            rig.Set("_workPresenter", play.Presenter());
            rig.Set("_loop", rig.Call("NewLoop"));
            rig.Call("ShowOnly", rig.Get<GradeView>("_grade"));
            rig.Call("NextSlot");
            rig.StepMap();
            Assert.That(rig.Loop.Arrived, Is.True);
            return rig;
        }

        public T Get<T>(string field) =>
            (T)typeof(PrototypeGameController).GetField(field, Private).GetValue(Controller);

        public void Set(string field, object value) =>
            typeof(PrototypeGameController).GetField(field, Private).SetValue(Controller, value);

        public object Call(string method, params object[] args)
        {
            MethodInfo info = typeof(PrototypeGameController).GetMethods(Private)
                .Single(m => m.Name == method && m.GetParameters().Length == args.Length);
            return info.Invoke(Controller, args);
        }

        /// <summary>한 프레임처럼 시간을 흘리고(Advance) 날짜 줄·말풍선·안내를 그려요. 지도는 걷지 않아요.</summary>
        public void Frame(float seconds)
        {
            Call("Advance", seconds);
            Call("ShowDay");
            Call("ShowHint");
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

        /// <summary>지도가 도착할 때까지 걸려요.</summary>
        public void StepMap()
        {
            for (int i = 0; i < MaxSteps && Map.Walking; i++)
            {
                Map.Step(MapStep);
            }

            Assert.That(Map.Walking, Is.False, "지도가 도착해요");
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
