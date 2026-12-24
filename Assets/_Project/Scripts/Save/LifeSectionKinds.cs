using System;
using NthLife.Characters;
using NthLife.Core;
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

    /// <summary>핸드폰을 담고 되살려요 (게시판 3-5, <c>life.phone_*</c>).</summary>
    public sealed class PhoneSection : ILifeSection
    {
        private readonly Phone _phone;

        public PhoneSection(Phone phone)
        {
            _phone = phone ?? throw new ArgumentNullException(nameof(phone));
        }

        /// <inheritdoc />
        public string Name => "핸드폰";

        /// <inheritdoc />
        public void Capture(LifeData life) => _phone.Save(life);

        /// <inheritdoc />
        public void Restore(LifeData life) => _phone.Restore(life);
    }

    /// <summary>학교 사건을 담고 되살려요 (게시판 2, <c>life.school_events</c>). 직장 사건 섹션과 따로예요.</summary>
    public sealed class SchoolEventsSection : ILifeSection
    {
        private readonly SchoolEvents _events;

        /// <summary>담고 되살릴 사건을 받아요.</summary>
        public SchoolEventsSection(SchoolEvents events)
        {
            _events = events ?? throw new ArgumentNullException(nameof(events));
        }

        /// <inheritdoc />
        public string Name => "학교 사건";

        /// <inheritdoc />
        public void Capture(LifeData life)
        {
            life.school_events = _events.ToSave();
            life.school_events_done = _events.Done;
        }

        /// <inheritdoc />
        public void Restore(LifeData life) => _events.Restore(life.school_events, life.school_events_done);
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

    /// <summary>
    /// 입시 세션을 담고 되살려요 (<c>life.education.admission</c>). 학교 칸 사이(<see cref="SchoolSection"/>) 다음 차례예요:
    /// 수능 결과 단계에는 학교 세션의 학교가 있어야 해요 (S14).
    /// </summary>
    public sealed class AdmissionSection : ILifeSection
    {
        private readonly AdmissionSession _session;

        /// <summary>담고 되살릴 입시 세션을 받아요.</summary>
        public AdmissionSection(AdmissionSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <inheritdoc />
        public string Name => "입시";

        /// <inheritdoc />
        public void Capture(LifeData life) => life.education.admission = _session.ToSave();

        /// <inheritdoc />
        public void Restore(LifeData life) => _session.Restore(life.education.admission);
    }

    /// <summary>
    /// 대학 세션(연애·이별 포함)을 담고 되살려요 (<c>life.education.university</c>). 대학이 더한 보기와 칸 거르기를 다시
    /// 붙이니 칸 중간(<see cref="SlotSection"/>)보다 앞, 입시 다음 차례예요 (S14).
    /// </summary>
    public sealed class UniversitySection : ILifeSection
    {
        private readonly UniversitySession _session;

        /// <summary>담고 되살릴 대학 세션을 받아요.</summary>
        public UniversitySection(UniversitySession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <inheritdoc />
        public string Name => "대학";

        /// <inheritdoc />
        public void Capture(LifeData life) => life.education.university = _session.ToSave();

        /// <inheritdoc />
        public void Restore(LifeData life) => _session.Restore(life.education.university);
    }

    /// <summary>
    /// 학자금 대출 장부 하나를 담고 되살려요 (<c>life.loans</c>). 대학을 시작했으면 직장이 같은 객체를 받으니 한 번만 담아요.
    /// 직장 쪽은 Task 4a에서 같은 객체를 받아 써요.
    /// </summary>
    public sealed class LoanSection : ILifeSection
    {
        private readonly LoanLedger _ledger;

        /// <summary>담고 되살릴 장부를 받아요.</summary>
        public LoanSection(LoanLedger ledger)
        {
            _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
        }

        /// <inheritdoc />
        public string Name => "대출";

        /// <inheritdoc />
        public void Capture(LifeData life) => life.loans = _ledger.ToSave();

        /// <inheritdoc />
        public void Restore(LifeData life) => _ledger.Restore(life.loans);
    }

    /// <summary>
    /// 취업 준비와 지원 시즌(시험 문항 포함)을 담고 되살려요 (<c>life.job</c>). 진로 보기를 다시 더하고 붙어 있었으면 칸
    /// 알림·보기 거르기를 다시 붙이니 대학(<see cref="UniversitySection"/>)·대출 다음, 칸 중간(<see cref="SlotSection"/>)보다
    /// 앞 차례예요 (S14).
    /// </summary>
    public sealed class JobSection : ILifeSection
    {
        private readonly JobSearchSession _session;

        /// <summary>담고 되살릴 취업 준비 세션을 받아요.</summary>
        public JobSection(JobSearchSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <inheritdoc />
        public string Name => "취준";

        /// <inheritdoc />
        public void Capture(LifeData life) => life.job = _session.ToSave();

        /// <inheritdoc />
        public void Restore(LifeData life) => _session.Restore(life.job);
    }

    /// <summary>
    /// 자영업 가게를 담고 되살려요 (<c>life.shop_*</c>). 학교·학자금 장부·취준 다음 차례예요. 가게가 없는 판은 아무것도 안 해요.
    /// </summary>
    public sealed class ShopSection : ILifeSection
    {
        private readonly Func<ShopSession> _current;
        private readonly Func<ShopSession> _create;

        /// <summary>지금 가게(없으면 null)와, 빈 가게를 만들어 붙이는 동작을 받아요.</summary>
        public ShopSection(Func<ShopSession> current, Func<ShopSession> create)
        {
            _current = current ?? throw new ArgumentNullException(nameof(current));
            _create = create ?? throw new ArgumentNullException(nameof(create));
        }

        /// <inheritdoc />
        public string Name => "가게";

        /// <inheritdoc />
        public void Capture(LifeData life) => _current()?.ToSave(life);

        /// <inheritdoc />
        public void Restore(LifeData life)
        {
            if (life.shop_state != (int)ShopState.NotOpened)
            {
                _create().Restore(life);
            }
        }
    }

    /// <summary>
    /// 직장 세션(입사 값·뼈대·승진·워라밸·주말·개발자·승진 시험 문항)을 담고 되살려요 (<c>life.work_start</c>·<c>career</c>·
    /// <c>work_life</c>·<c>dev</c>). 직장은 있을 때만 있어서(<c>work_start.has_start</c>) 지금 직장(없으면 null)을 돌려주는 함수와,
    /// 입사 값으로 막 만든 세션을 컨트롤러에 붙여 돌려주는 함수를 받아요. 만드는 쪽은 대학을 시작했으면 대학의 장부와 같은
    /// 객체를, 아니면 새 장부를 학자금으로 줘야 해요(대출 섹션 <see cref="LoanSection"/>이 그 객체를 한 번만 되살려서,
    /// 그 뒤 차례예요). 취준 다음, 사건(<see cref="EventsSection"/>)·칸 중간(<see cref="SlotSection"/>)보다 앞 차례예요 (S14).
    /// 직장을 만들기 전에 학교 칸의 육아 칸과 남은 육아 칸이 맞는지 봐요 (<see cref="WorkSession.CheckParentingMatches"/>).
    /// </summary>
    public sealed class WorkSection : ILifeSection
    {
        private readonly Func<WorkSession> _current;
        private readonly Func<WorkStart, WorkSession> _create;

        /// <summary>지금 직장과, 입사 값으로 직장을 만들어 붙이는 동작을 받아요.</summary>
        public WorkSection(Func<WorkSession> current, Func<WorkStart, WorkSession> create)
        {
            _current = current ?? throw new ArgumentNullException(nameof(current));
            _create = create ?? throw new ArgumentNullException(nameof(create));
        }

        /// <inheritdoc />
        public string Name => "직장";

        /// <inheritdoc />
        public void Capture(LifeData life)
        {
            WorkSession work = _current();
            life.career = new CareerData();
            life.work_life = new WorkLifeSaveData();
            life.dev = new DevSaveData();
            life.work_start = new WorkStartSaveData();
            if (work != null)
            {
                work.ToSave(life.career, life.work_life, life.dev);
                life.work_start = work.StartToSave();
            }
        }

        /// <inheritdoc />
        public void Restore(LifeData life)
        {
            WorkSession.CheckParentingMatches(life.work_life, life.school, life.school_slot);
            if (!life.work_start.has_start)
            {
                return;
            }

            WorkSession work = _create(WorkStart.From(life.work_start))
                ?? throw new InvalidOperationException("직장 세션을 만들지 못했어요.");
            work.Restore(life.career, life.work_life, life.dev);
        }
    }

    /// <summary>
    /// 지금 일의 사건 일정·줄·떠 있는 사건(<c>life.pending_events</c>)을 담고 되살려요. 장사 중인 가게면 가게의
    /// <see cref="ShopSession.Events"/>, 아니면 직장의 <see cref="WorkSession.Events"/>예요. 직장(<see cref="WorkSection"/>)과
    /// 가게(<see cref="ShopSection"/>) 다음 차례예요 (S14). 둘 다 없는데 사건이 있으면 InvalidOperationException이에요.
    /// </summary>
    public sealed class EventsSection : ILifeSection
    {
        private readonly Func<WorkSession> _current;
        private readonly Func<ShopSession> _shop;

        /// <summary>지금 직장(없으면 null)과 지금 가게(없으면 null)를 돌려주는 함수를 받아요.</summary>
        public EventsSection(Func<WorkSession> current, Func<ShopSession> shop = null)
        {
            _current = current ?? throw new ArgumentNullException(nameof(current));
            _shop = shop;
        }

        /// <inheritdoc />
        public string Name => "사건";

        /// <inheritdoc />
        public void Capture(LifeData life)
        {
            WorkEvents events = Current();
            life.pending_events = events != null ? events.ToSave() : new WorkEventsSaveData();
        }

        /// <inheritdoc />
        public void Restore(LifeData life)
        {
            WorkEvents events = Current();
            if (events != null)
            {
                events.Restore(life.pending_events);
                return;
            }

            WorkEventsSaveData data = life.pending_events;
            if (data.has_active || data.pending_days.Count > 0 || data.queue.Count > 0)
            {
                throw new InvalidOperationException("직장이 없는데 직장 사건이 저장되어 있어요.");
            }
        }

        private WorkEvents Current()
        {
            ShopSession shop = _shop?.Invoke();
            return shop != null && shop.IsRunning ? shop.Events : _current()?.Events;
        }
    }

    /// <summary>
    /// 돈 세션(예금·적금·복권·주식·신문·소식, <c>life.finance</c>)을 담고 되살려요. 돈 세션은 있을 때만 있어서(<c>has_finance</c>)
    /// 지금 돈 세션(없으면 null)을 돌려주는 함수와, 되살린 돈 세션과 저장 칸을 받아 컨트롤러에 잇는 동작을 받아요. 돈 세션은
    /// 학교 세션의 돈·나이를 쓰니 학교 다음, 칸 중간(<see cref="SlotSection"/>)보다 앞이에요 (S14). 되살릴 때 무작위를 뽑지
    /// 않아요. 컨트롤러가 들고 있는 당첨 카드 상금·돈 칩 글자(<c>lottery_prize</c>·<c>lottery_float</c>)는 받는 동작이 저장
    /// 칸에서 읽어요 (Task 5a).
    /// </summary>
    public sealed class FinanceSection : ILifeSection
    {
        private readonly SchoolLifeSession _school;
        private readonly IRandom _random;
        private readonly Func<FinanceSession> _current;
        private readonly Action<FinanceSession, FinanceSaveData> _attach;

        /// <summary>학교 세션·난수(되살린 돈 세션이 쓸 것), 지금 돈 세션, 되살린 돈 세션을 받는 동작을 받아요.</summary>
        public FinanceSection(SchoolLifeSession school, IRandom random, Func<FinanceSession> current,
            Action<FinanceSession, FinanceSaveData> attach)
        {
            _school = school ?? throw new ArgumentNullException(nameof(school));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _current = current ?? throw new ArgumentNullException(nameof(current));
            _attach = attach ?? throw new ArgumentNullException(nameof(attach));
        }

        /// <inheritdoc />
        public string Name => "돈";

        /// <inheritdoc />
        public void Capture(LifeData life)
        {
            FinanceSession finance = _current();
            life.finance = finance != null ? finance.ToSave() : new FinanceSaveData();
        }

        /// <inheritdoc />
        public void Restore(LifeData life)
        {
            if (life.finance.has_finance)
            {
                _attach(FinanceSession.Resume(_school, _random, life.finance), life.finance);
            }
        }
    }

    /// <summary>
    /// 주거 장부와 신용 등급(<c>life.housing</c>·<c>life.credit_grade</c>)을 담고 되살려요. 장부는 돈 세션 안에 있어서 돈 섹션
    /// (<see cref="FinanceSection"/>) 바로 다음 차례예요. 돈 세션이 없으면 기본 칸을 담고, <c>has_housing</c>인데 돈 세션이 없으면
    /// InvalidOperationException이에요. 돈 세션이 있는데 <c>has_housing</c>이 거짓이면 예전 세이브라서 본가·3등급에 이사 물음을
    /// 이미 한 것으로 이어요 (H11). 되살린 뒤 [집 쉬기] 회복 배율은 단계대로 학교 세션에 다시 걸어요 (구현계획_주거 Task 5).
    /// </summary>
    public sealed class HousingSection : ILifeSection
    {
        private readonly SchoolLifeSession _school;
        private readonly Func<FinanceSession> _current;

        /// <summary>회복 배율을 걸 학교 세션과 지금 돈 세션(없으면 null)을 돌려주는 함수를 받아요.</summary>
        public HousingSection(SchoolLifeSession school, Func<FinanceSession> current)
        {
            _school = school ?? throw new ArgumentNullException(nameof(school));
            _current = current ?? throw new ArgumentNullException(nameof(current));
        }

        /// <inheritdoc />
        public string Name => "주거";

        /// <inheritdoc />
        public void Capture(LifeData life)
        {
            FinanceSession finance = _current();
            life.housing = finance != null ? finance.Housing.ToSave() : new HousingSaveData();
            life.credit_grade = finance != null ? finance.Housing.Credit.ToSave() : new CreditSaveData();
        }

        /// <inheritdoc />
        public void Restore(LifeData life)
        {
            FinanceSession finance = _current();
            if (finance == null && life.housing.has_housing)
            {
                throw new InvalidOperationException("돈 세션이 없는데 주거 장부가 저장되어 있어요.");
            }

            if (finance == null)
            {
                return;
            }

            if (!life.housing.has_housing)
            {
                finance.Housing.AskMove();
                return;
            }

            finance.Housing.Restore(life.housing, life.credit_grade);
            finance.ApplyRestBonus();
        }
    }

    /// <summary>
    /// 가족 장부(<c>life.family</c>)를 담고 되살려요. 장부는 돈 세션 안에 있어서 주거 섹션(<see cref="HousingSection"/>) 바로
    /// 다음 차례예요. 돈 세션이 없으면 기본 칸을 담고, <c>has_family</c>인데 돈 세션이 없으면 InvalidOperationException이에요.
    /// 돈 세션이 있는데 <c>has_family</c>가 거짓이면 예전 세이브라서 대학의 연애 중 여부와 이별 횟수를 이어받아요 (F13,
    /// 대학을 안 갔으면 미혼). 주거 섹션이 가족보다 먼저 쉬기 덤을 맞춰서, 되살린 뒤 쉬기 덤을 한 번 더 합쳐요 (구현계획_가족 Task 4).
    /// </summary>
    public sealed class FamilySection : ILifeSection
    {
        private readonly Func<FinanceSession> _current;
        private readonly UniversitySession _university;

        /// <summary>지금 돈 세션(없으면 null)을 돌려주는 함수와, 예전 세이브가 연애 상태를 이어받을 대학을 받아요.</summary>
        public FamilySection(Func<FinanceSession> current, UniversitySession university)
        {
            _current = current ?? throw new ArgumentNullException(nameof(current));
            _university = university ?? throw new ArgumentNullException(nameof(university));
        }

        /// <inheritdoc />
        public string Name => "가족";

        /// <inheritdoc />
        public void Capture(LifeData life)
        {
            FinanceSession finance = _current();
            life.family = finance != null ? finance.Family.ToSave() : new FamilySaveData();
        }

        /// <inheritdoc />
        public void Restore(LifeData life)
        {
            FinanceSession finance = _current();
            if (finance == null && life.family.has_family)
            {
                throw new InvalidOperationException("돈 세션이 없는데 가족 장부가 저장되어 있어요.");
            }

            if (finance == null)
            {
                return;
            }

            if (life.family.has_family)
            {
                finance.RestoreFamily(life.family);
            }
            else
            {
                finance.Family.TakeOver(_university.Dating, _university.Breakups);
            }

            finance.ApplyRestBonus();
        }
    }

    /// <summary>
    /// 겉모습(<c>life.look</c>)을 담고 되살려요. <see cref="Appearance"/>는 되살릴 때 새로 만들어 컨트롤러에 넘겨서,
    /// 지금 값을 돌려주는 함수와 새 값을 받는 동작을 받아요 (S14).
    /// </summary>
    public sealed class LookSection : ILifeSection
    {
        private readonly Func<Appearance> _current;
        private readonly Action<Appearance> _apply;

        /// <summary>지금 겉모습과 되살린 겉모습을 받는 동작을 받아요.</summary>
        public LookSection(Func<Appearance> current, Action<Appearance> apply)
        {
            _current = current ?? throw new ArgumentNullException(nameof(current));
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
        }

        /// <inheritdoc />
        public string Name => "겉모습";

        /// <inheritdoc />
        public void Capture(LifeData life) => life.look = _current().ToSave();

        /// <inheritdoc />
        public void Restore(LifeData life) => _apply(Appearance.From(life.look));
    }

    /// <summary>
    /// 이번 판에서 이미 준 코인 기록(<c>life.life_coins</c>)을 담고 되살려요. 되살리면 같은 해·엔딩 코인을 다시 주지 않아요.
    /// 기록은 새로 만들어 컨트롤러에 넘겨서, 지금 기록을 돌려주는 함수와 새 기록을 받는 동작을 받아요 (S14).
    /// </summary>
    public sealed class CoinsSection : ILifeSection
    {
        private readonly Func<LifeCoins> _current;
        private readonly Action<LifeCoins> _apply;

        /// <summary>지금 기록과 되살린 기록을 받는 동작을 받아요.</summary>
        public CoinsSection(Func<LifeCoins> current, Action<LifeCoins> apply)
        {
            _current = current ?? throw new ArgumentNullException(nameof(current));
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
        }

        /// <inheritdoc />
        public string Name => "코인";

        /// <inheritdoc />
        public void Capture(LifeData life) => life.life_coins = _current().ToSave();

        /// <inheritdoc />
        public void Restore(LifeData life)
        {
            LifeCoinsSaveData data = life.life_coins;
            _apply(new LifeCoins(data.paid_years, data.ending_paid, data.moments, data.paid_level));
        }
    }

    /// <summary>
    /// 채운 엔딩 장부(<c>life.retirement</c>)를 담고 되살려요 (결정 144·145). 장부는 새로 만들어 컨트롤러에 넘겨서, 지금
    /// 장부를 돌려주는 함수와 새 장부를 받는 동작을 받아요. 모르는 엔딩 이름이면 ArgumentException이에요. 노후 세션은
    /// 학교·돈·직장 칸에서 다시 만들 수 있어서 담는 것이 없어요.
    /// </summary>
    public sealed class RetirementSection : ILifeSection
    {
        private readonly Func<EndingLedger> _current;
        private readonly Action<EndingLedger> _apply;

        /// <summary>지금 장부와 되살린 장부를 받는 동작을 받아요.</summary>
        public RetirementSection(Func<EndingLedger> current, Action<EndingLedger> apply)
        {
            _current = current ?? throw new ArgumentNullException(nameof(current));
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
        }

        /// <inheritdoc />
        public string Name => "은퇴";

        /// <inheritdoc />
        public void Capture(LifeData life)
        {
            life.retirement = new RetirementSaveData();
            foreach (EndingKind kind in _current().Filled)
            {
                life.retirement.filled.Add(kind.ToString());
            }
        }

        /// <inheritdoc />
        public void Restore(LifeData life)
        {
            var ledger = new EndingLedger();
            ledger.Record(life.retirement.filled.ConvertAll(Parse));
            _apply(ledger);
        }

        // 이름만 받아요: Enum.Parse만 쓰면 "1" 같은 번호도 통과해요.
        private static EndingKind Parse(string name) => Enum.IsDefined(typeof(EndingKind), name)
            ? (EndingKind)Enum.Parse(typeof(EndingKind), name)
            : throw new ArgumentException($"모르는 엔딩이에요: {name}", nameof(name));
    }

    /// <summary>
    /// 컨트롤러의 하루 흐름(배속·기간 종류·칸 쉬는 시간·돌고 있는 칸 이름·결과 계열·발표자의 칸 시작 값, <c>life.day_flow</c>)을
    /// 담고 되살려요 (S14·S18). 컨트롤러가 들고 있는 값이라 담는 함수와 받는 동작을 받아요. 맨 마지막 차례예요: 직장이 붙은 뒤의
    /// 발표자 값을 덮어써야 해요. 값의 꼴(배열 길이, 시간, 기간 종류)은 여기서 보고, 배속처럼 화면이 정하는 값은 받는 쪽이 봐요.
    /// 기간이 끝난 뒤 동작(<c>span_end</c>)은 Task 5b예요.
    /// </summary>
    public sealed class FlowSection : ILifeSection
    {
        private readonly Func<DayFlowSaveData> _capture;
        private readonly Action<DayFlowSaveData> _restore;

        /// <summary>지금 흐름을 담아 돌려주는 함수와 저장한 흐름을 받는 동작을 받아요.</summary>
        public FlowSection(Func<DayFlowSaveData> capture, Action<DayFlowSaveData> restore)
        {
            _capture = capture ?? throw new ArgumentNullException(nameof(capture));
            _restore = restore ?? throw new ArgumentNullException(nameof(restore));
        }

        /// <inheritdoc />
        public string Name => "흐름";

        /// <inheritdoc />
        public void Capture(LifeData life) => life.day_flow = _capture();

        /// <inheritdoc />
        public void Restore(LifeData life)
        {
            DayFlowSaveData data = life.day_flow ?? throw new ArgumentNullException(nameof(life));
            bool shaped = data.before != null && data.before.Length == LifeSaveSizes.Gauges
                && data.running_title != null && data.result_category != null;
            bool timed = data.delay >= 0f && !float.IsInfinity(data.delay) && !float.IsNaN(data.delay);
            if (!shaped || !timed || !Enum.IsDefined(typeof(LeaveKind), data.span_kind))
            {
                throw new ArgumentException("하루 흐름 세이브의 값이 맞지 않아요.", nameof(life));
            }

            _restore(data);
        }
    }
}
