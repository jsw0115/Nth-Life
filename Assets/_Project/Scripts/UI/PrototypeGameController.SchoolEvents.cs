using System;
using NthLife.Core;
using NthLife.Life;

namespace NthLife.UI
{
    // 학교 사건이에요 (게시판 2·3-1). 규칙은 SchoolEvents에 있어요.
    public sealed partial class PrototypeGameController
    {
        private IRandom _schoolRandom; // 학교 사건의 뽑기는 학교 진행과 따로 써요
        private SchoolEvents _schoolEvents;
        private bool _schoolEventsOff; // 시험에서만 켜요 (다른 흐름 시험에 사건이 끼지 않게)

        private void NewSchoolEvents()
        {
            _schoolRandom = _schoolRandom ?? new SystemRandom(Environment.TickCount + 2);
            _schoolEvents = new SchoolEvents(_schoolRandom);
        }

        // 마을의 날이 지날 때마다(꺼 둔 진행도 같이) 사건을 정하고 넘겨요.
        private void OnSchoolDay(int passed)
        {
            if (!_schoolEventsOff)
            {
                _schoolEvents.PassDay(passed, _session, _loop.Kind);
            }
        }
    }
}
