using System;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.Save
{
    /// <summary>
    /// 학교 세션의 칸 사이 값(게이지·성향·돈·기록·이월)을 담고 되살려요 (구현계획_저장 S14, <c>life.school</c>).
    /// 되살리기는 막 만든 세션에만 돼요. 이 파일에 판 저장의 나머지 섹션이 Task마다 더해져요.
    /// </summary>
    public sealed class SchoolSection : ILifeSection
    {
        private readonly SchoolLifeSession _session;

        /// <summary>담고 되살릴 세션을 받아요.</summary>
        public SchoolSection(SchoolLifeSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <inheritdoc />
        public string Name => "학교";

        /// <inheritdoc />
        public void Capture(LifeData life) => life.school = _session.ToSave();

        /// <inheritdoc />
        public void Restore(LifeData life) => _session.Restore(life.school);
    }

    /// <summary>
    /// 학교 세션의 칸 중간 값(지금 칸의 보기 id, 쌓는 효과)을 담고 되살려요 (<c>life.school_slot</c>). 보기 id를 찾으니
    /// 대학이 더한 보기까지 붙은 뒤인 대학·취준·직장 다음 차례에 등록해요 (S14).
    /// </summary>
    public sealed class SlotSection : ILifeSection
    {
        private readonly SchoolLifeSession _session;

        /// <summary>담고 되살릴 세션을 받아요.</summary>
        public SlotSection(SchoolLifeSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <inheritdoc />
        public string Name => "학교 칸 중간";

        /// <inheritdoc />
        public void Capture(LifeData life) => life.school_slot = _session.ToSlotSave();

        /// <inheritdoc />
        public void Restore(LifeData life) => _session.RestoreSlot(life.school_slot);
    }
}
