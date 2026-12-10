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

    /// <summary>
    /// 마을 루프(장소·칸 안 날·보기·말풍선)를 담고 되살려요 (<c>life.town</c>). 칸 중간(<see cref="SlotSection"/>) 다음
    /// 차례예요: 마을의 칸은 세션이 되살린 칸과 같은 객체라서요 (S14). 배속은 컨트롤러가 따로 되살려요.
    /// </summary>
    public sealed class TownSection : ILifeSection
    {
        private readonly TownLoop _town;

        /// <summary>담고 되살릴 마을을 받아요.</summary>
        public TownSection(TownLoop town)
        {
            _town = town ?? throw new ArgumentNullException(nameof(town));
        }

        /// <inheritdoc />
        public string Name => "마을";

        /// <inheritdoc />
        public void Capture(LifeData life) => life.town = _town.ToSave();

        /// <inheritdoc />
        public void Restore(LifeData life) => _town.Restore(life.town);
    }

    /// <summary>
    /// 휴학·병역 기간 루프를 담고 되살려요 (<c>life.span</c>). 기간 루프는 있을 때만 있어서(S15 <c>has_span</c>) 지금 루프를
    /// 돌려주는 함수와, 저장을 받아 루프를 되살려 컨트롤러에 붙이는 함수를 받아요. 끝 동작은 주인(<c>SpanOwner</c>)에서
    /// 다시 만드는 쪽(컨트롤러·대학·취준)이 <see cref="SpanLoop.Resume"/>으로 이어요 (S6).
    /// </summary>
    public sealed class SpanSection : ILifeSection
    {
        private readonly Func<SpanLoop> _current;
        private readonly Action<SpanSaveData> _resume;

        /// <summary>지금 기간 루프(없으면 null)와 되살리는 동작을 받아요.</summary>
        public SpanSection(Func<SpanLoop> current, Action<SpanSaveData> resume)
        {
            _current = current ?? throw new ArgumentNullException(nameof(current));
            _resume = resume ?? throw new ArgumentNullException(nameof(resume));
        }

        /// <inheritdoc />
        public string Name => "기간";

        /// <inheritdoc />
        public void Capture(LifeData life)
        {
            SpanLoop span = _current();
            life.span = span != null ? span.ToSave() : new SpanSaveData();
        }

        /// <inheritdoc />
        public void Restore(LifeData life)
        {
            if (life.span.has_span)
            {
                _resume(life.span);
            }
        }
    }
}
