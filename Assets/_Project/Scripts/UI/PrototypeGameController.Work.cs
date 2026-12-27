using NthLife.Characters;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 직장 흐름을 화면에 이어요 (직장 뼈대 구현 계획 Task 6, 설계 3-1). 입사(SCR-37) [첫 출근하기] → 직장 마을(한 해
    /// 4칸, 25일마다 월급) → (심사 해) 승진 시험 → 연말 결산 카드 → (누락) 동기 단톡방 → (개발자 시니어) 트랙 고르기
    /// → (4단계 개발자) 서버 증설 → 다음 해, 은퇴 결산 뒤에는 노후예요 (구현계획_승진시험 Task 5, 엔딩대물림 Task 5).
    /// 결산·문항 화면이 떠 있는 동안은 마을이 안 보이고, 카드가 마을 위에 떠 있는 동안은 PopupOpen이라 날짜가 흐르지
    /// 않아요. 그래서 시험을 본 뒤 결산까지 직장 사건이 뜨거나 놓쳐지지 않아요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        [SerializeField] private YearEndView _yearEnd;
        [SerializeField] private WorkCardPopup _workCard;
        [SerializeField] private TapRushPopup _tapRush;

        private WorkSession _work;
        private WorkPresenter _workPresenter;
        private InterviewSession _examRun; // 지금 풀고 있는 승진 시험 (없으면 null)
        private int _heldPay; // 대출 카드를 기다리는 월급날의 순수입 (돈 칩 글자용, 꺼 둔 동안 멈췄으면 0). 저장하지 않아요

        // 사직하고 다시 들어가기 전인 취준 해(가게를 접은 뒤도)예요. 입사 전(직장 없음)·장사 중·노후는 아니에요: 노후는
        // RetirementSession이 생활비 대출을 내요. 이 해에는 월급날마다 생활비 대출 납입만 흘러요 (결정 548).
        private bool JobSeekingYear => !ShopRunning
            && (_work != null ? _work.Resigned && !Retired : _shop != null && _shop.State == ShopState.Left);

        private ScreenView[] WorkViews() => new ScreenView[] { _yearEnd, _workCard, _tapRush, _moneyMenu };

        // 새 판마다 직장을 비워요. 이전 판의 직장 세션은 같은 고교 세션에서 떼어 내요.
        private void ClearWork()
        {
            _work?.Detach();
            _work = null;
            HideWorkPopups();
            _workPresenter = null;
            ClearFinance();
            _examRun = null;
            _presenter.SetWork(null);
        }

        // [첫 출근하기]: 취업 세션을 먼저 떼어 낸 뒤 직장을 시작해요 (WorkFlow.Start). 학자금은 대학 장부를 이어 써요.
        private void StartWork()
        {
            NewWork(WorkStart.From(_job.Hire), _university.Started ? _university.Loan : new LoanLedger());
            WorkFlow.Start(_job, _work);
            JoinFinance();
            Debug.Log($"[Prototype] 첫 출근: {_work.CompanyName} {_work.RankName}, 월급 {_work.MonthlyPay}원");
            GoToWorkFirst();
            PayMoment(CoinMoment.Hired, "취업"); // 첫 출근의 첫 저장에 코인도 함께 담겨요 (게시판 30)
            _grade.SetStatus(string.Empty);
            RefreshTown();
            ShowOnly(_grade);
            NextSlot();
            _celebrate = CelebrateSeconds;
            ShowMoveCardIfDue(); // 첫 입사에만 "독립할까요?" (구현계획_주거 H7)
        }

        // 첫 일이면 돈 세션을 만들고 대학 연애를 이어받아요 (F3). 가게를 접고 온 사람은 돈 세션을 이어 써요.
        private void JoinFinance()
        {
            if (_finance == null)
            {
                BeginFinance();
                TakeOverUniversityLove();
                return;
            }

            AttachFinance(_finance);
            if (_finance.Family.Relation == Relation.Unmarried)
            {
                _work.HobbyCostCut = FamilyRules.UnmarriedHobbyCostCut;
            }
        }

        // 첫 칸은 회사("더 일하기")예요. 지쳤으면 시간이 멈추지 않게 있던 곳에 둬요 (게시판 55).
        private void GoToWorkFirst()
        {
            if (_session.Gauges.LowestSurvival() >= _rules.warning_threshold)
            {
                _loop.Tap(Place.Work);
            }
        }

        // 입사 값과 학자금 장부로 직장 세션·발표자를 만들어 붙여요. 새 직장(StartWork)과 이어 하기(직장 섹션)가 같이 써요.
        // 이어 하기는 일을 시작하지(Begin) 않고 직장 섹션이 값을 되살려요 (S14).
        private WorkSession NewWork(WorkStart start, LoanLedger loan)
        {
            _work = new WorkSession(_session, start, loan);
            _workPresenter = new WorkPresenter(_session, _work, _rules);
            _presenter.SetWork(_work);
            return _work;
        }

        // 칸을 시작하기 전에 직장 쪽 화면(트랙, 서버 증설, 업무함 정리, 승진 시험, 연말 결산)이 있으면 띄우고 true예요.
        private bool ShowWorkStep()
        {
            DropLowOffer();
            WorkStep step = WorkFlow.BeforeSlot(_work);
            if (step != WorkStep.None)
            {
                ShowWork(step);
            }

            return step != WorkStep.None;
        }

        // 화면 하나를 띄워요 (None이면 아무것도 안 해요).
        private void ShowWork(WorkStep step)
        {
            System.Action show = step switch
            {
                WorkStep.Track => ShowTrackChoice,
                WorkStep.Servers => ShowServerOffer,
                WorkStep.TransferOffer => ShowTransferOffer,
                WorkStep.Inbox => ShowInbox,
                WorkStep.Exam => ShowExamIntro,
                WorkStep.YearEnd => ShowYearEnd,
                WorkStep.Ending => ShowEnding,
                WorkStep.OldAge => ShowOldAge,
                _ => null,
            };
            show?.Invoke();
        }

        // 카드는 미리 보기 숫자라서 상환 비율을 바꿔 다시 그려도 돈이 바뀌지 않아요 (구현 계획 W7).
        private void ShowYearEnd()
        {
            HearPromotion();
            _yearEnd.Bind(_workPresenter.YearEnd(
                percent => Guarded(() => OnRepayPicked(percent)), () => Guarded(OnYearEndConfirmed)));
            ShowOnly(_yearEnd);
        }

        private void OnRepayPicked(int percent)
        {
            _work.SetRepayPercent(percent);
            ShowYearEnd();
        }

        // [확인]: 결산을 하고 마을로 돌아가요. 시험·트랙은 ShowWorkStep이 결산 앞뒤에 띄우므로 여기서 Settle이 예외를
        // 내지 않아요. 누락이면 동기 단톡방을 먼저 띄우고, 닫으면 다음 칸이에요. 사직 결산이면 취업 세션을 다시 붙여
        // 다음 칸이 취준 해(같은 진로)로 시작해요 (C11).
        private void OnYearEndConfirmed()
        {
            (string company, int performance) = BeforeWorkSettle();
            YearEndReport report = _work.Settle();
            AfterWorkSettle(company, performance, report);
            if (report.Retired)
            {
                SettleCrisisNow();
            }

            SyncTeamRest(); // 사직·정년퇴직 결산이면 팀이 비어서 의자 덤도 0이에요
            CheckWorkAchievements(); // 승진·첫 배포·완납은 결산에서 정해져요
            RejoinJobSearchIfResigned(report);
            PayPromotion(report); // 업적이 계정만 저장한 뒤, 판과 함께 저장하기 바로 앞이에요 (게시판 30)
            SaveLifeIfAllowed(); // 결산 확인 (S3 ③)
            Debug.Log($"[Prototype] 연말 결산: {report.Promotion}, {_work.RankName}, 근속 {_work.TotalYears}년, "
                + $"승진 점수 {report.Score:F1}");
            _grade.SetStatus(string.Empty);
            RefreshTown();
            ShowOnly(_grade);
            ShowYearNews(report);
        }

        // 결산 뒤 알림 카드예요: 누락이면 동기 단톡방, 승진이면 승진 알림, 은퇴면 송별회고 닫으면 다음으로 가요
        // (설계 3-2-5, 게시판 76). 알릴 것이 없으면 바로 다음 칸이에요.
        private void ShowYearNews(YearEndReport report)
        {
            if (WorkFlow.OpensGroupChat(report))
            {
                ShowGroupChat();
                return;
            }

            if (report.Promotion == PromotionOutcome.Promoted && !report.Retired)
            {
                _celebrate = CelebrateSeconds;
                ShowPromotion();
                return;
            }

            ShowFarewellOrNext(report);
        }

        // 새 자리로 옮기는 장면의 사람은 지금 내 모습이에요 (게시판 3-2-5).
        private void ShowPromotion()
        {
            WorkCardData card = BossPresenter.Promoted(_work, () => Guarded(OnGroupChatClosed));
            if (card.Move != null)
            {
                card.Move.Dress = _grade.Map.DressLikeMe;
            }

            ShowCard(card);
        }

        // 승진 코인이에요. 결산을 확인한 저장이 함께 써요 (게시판 30).
        private void PayPromotion(YearEndReport report)
        {
            if (report.Promotion == PromotionOutcome.Promoted)
            {
                PayCoins(_coins.ForPromotion(_work.Level), "승진");
            }
        }

        // 다음 칸으로 가요. 은퇴면 노후, 트랙·서버 증설을 골라야 하면 그 카드가 떠요(ShowWorkStep). 카드가 떠 있으면
        // 칼퇴 안내는 PopupOpen이라 기다렸다가 마지막 카드를 닫은 뒤(ResumeAfterWorkStep) 떠요 (두 팝업이 겹치지 않게).
        private void NextAfterYearEnd()
        {
            NextSlot();
            ShowKaltoeIfPending(); // 승진으로 칼퇴 문화가 열렸을 수 있어요 (구현계획_직장말풍선 E9)
        }

        // 승진 시험 안내 카드 [시험 보기] (결정 263·344). 마을 위에 떠 있는 동안은 날짜가 흐르지 않아요.
        private void ShowExamIntro()
        {
            ShowCard(_workPresenter.ExamIntro(() => Guarded(StartExam)));
        }

        // 오를 직급(Level + 1)의 난이도로 10문항을 뽑아요. 보기 수는 회사 등급대로예요 (결정 263).
        // 문항은 직장 세션이 들고 있어서 판 저장에 같이 담겨요 (결정 386, 구현계획_저장 S16).
        private void StartExam()
        {
            _examRun = InterviewSession.PromotionExam(
                _quizBank, _work.Career, _work.CompanyGrade, _work.Level + 1, _random,
                _session.Gauges.Get(_work.CareerAbility), _job.RecentQuestions);
            _job.RememberQuestions(_examRun);
            _work.ExamRun = _examRun;
            SaveLifeIfAllowed(); // 뽑은 문항 (S16)
            ShowExamQuestion();
        }

        // 이어 하기: 승진 시험을 풀다 꺼졌어요 (점수를 아직 넣지 않음). 되살린 문항을 다시 가리켜 다음 문항부터 이어요.
        private bool ExamPending => _work?.ExamRun != null && !_work.ExamTaken;

        private void ResumeExam()
        {
            _examRun = _work.ExamRun;
            AfterExamStep();
        }

        private void ShowExamQuestion()
        {
            _quiz.Bind(_workPresenter.ExamQuiz(_examRun, index => Guarded(() => OnExamAnswered(index)),
                () => Guarded(OnExamHelp), () => Guarded(OnExamNext)));
            ShowOnly(_quiz);
        }

        // 문항마다 답 바로 뒤, 정답을 보여 주기 전에 저장해요 (결정 386, 게시판 9). 코딩 테스트의 OnQuiz…와 같아요.
        private void OnExamAnswered(int index)
        {
            int right = _examRun.CorrectCount;
            if (_examRun.TryAnswer(index))
            {
                HearAnswer(_examRun, right);
                SaveLifeIfAllowed();
                AfterExamStep();
            }
        }

        private void OnExamNext()
        {
            if (_examRun.Next())
            {
                AfterExamStep();
            }
        }

        private void OnExamHelp()
        {
            if (_examRun.RemoveWrong(_helpRandom))
            {
                SaveLifeIfAllowed();
                ShowExamQuestion();
            }
        }

        // 마지막 문항의 정답까지 보면 점수를 넣고(특급 주사위는 여기서 한 번, P11) 결과 카드를 마을 위에 띄워요.
        private void AfterExamStep()
        {
            if (_examRun.Showing)
            {
                ShowExamQuestion();
                return;
            }

            FinishExam();
        }

        private void FinishExam()
        {
            _work.RecordExam(_examRun.Score);
            SaveLifeIfAllowed(); // 점수를 넣은 바로 뒤 (S3 ③)
            Debug.Log($"[Prototype] 승진 시험: {_work.ExamScore}점");
            ShowOnly(_grade);
            ShowCard(_workPresenter.ExamResult(
                _work.ExamScore, () => Guarded(OnExamResultClosed), _work.ExamScore - _examRun.Score));
        }

        // [결산 보기]: 마을로 돌아가지 않고 곧바로 결산 카드예요 (시험과 결산 사이에 칸이 시작되지 않아요).
        private void OnExamResultClosed()
        {
            _workCard.Hide();
            _examRun = null;
            ShowYearEnd();
        }

        // 누락한 해의 동기 단톡방 카드 (결정 361). [확인]을 누르면 다음 칸이에요 (승진 알림도 같은 [확인]이에요).
        private void ShowGroupChat()
        {
            ShowCard(_workPresenter.GroupChat(() => Guarded(OnGroupChatClosed)));
        }

        private void OnGroupChatClosed()
        {
            _workCard.Hide();
            NextAfterYearEnd();
        }

        // 개발자가 시니어가 된 결산 뒤 트랙 고르기 카드 (P6). 고를 때까지 다음 칸이 시작되지 않아요.
        private void ShowTrackChoice()
        {
            ShowCard(_workPresenter.TrackChoice(track => Guarded(() => OnTrackPicked(track))));
        }

        // 트랙을 고르면 다음 칸으로 가요. 증설 카드가 또 있으면 그 카드가 떠요.
        private void OnTrackPicked(WorkTrack track)
        {
            _work.ChooseTrack(track);
            Debug.Log($"[Prototype] 트랙: {track}, {_work.RankName}");
            ResumeAfterWorkStep();
        }

        // 4단계 개발자가 된 결산 뒤 서버 증설 카드 (구현계획_개발자특화 Task 6, Q2 A). 고를 때까지 다음 칸이 시작되지 않아요.
        private void ShowServerOffer()
        {
            ShowCard(_workPresenter.ServerOffer(
                () => Guarded(() => OnServersPicked(true)), () => Guarded(() => OnServersPicked(false))));
        }

        // 증설은 한 번만 고르고 되돌릴 수 없어요. 증설하면 올해 아직 안 뜬 서버 장애 하나가 빠져요 (D8).
        private void OnServersPicked(bool expand)
        {
            _work.ChooseServers(expand);
            Debug.Log($"[Prototype] 서버 증설: {(expand ? "증설" : "그대로")}");
            ResumeAfterWorkStep();
        }

        // 트랙·증설 카드를 닫고 다음 칸으로 가요. 카드가 또 뜨면(ShowWorkStep) 칼퇴 안내는 PopupOpen이라 기다렸다가 마지막
        // 카드를 닫은 뒤 떠요. 같은 결산 뒤에 카드가 둘이어도 칼퇴 안내와 겹치지 않아요.
        private void ResumeAfterWorkStep()
        {
            _workCard.Hide();
            SaveLifeIfAllowed(); // 트랙·증설·제안 거절 (S3 ③)
            RefreshTown();
            NextSlot();
            ShowKaltoeIfPending();
        }

        // 하루가 지날 때마다 불려요. 25일이면 월급에서 생활비를 뗀 금액을 "+₩"로 띄워요 (설계 3-3).
        // 직장 사건 일정도 하루 넘겨요. 꺼 둔 진행이 도는 동안은 그쪽이 하루를 처리해서 쉬어요 (구현계획_오프라인 Task 4).
        // 직장이 없으면 취준 해의 생활비 대출만 봐요 (PassJobSeekingDay, 결정 548).
        private void OnWorkDay(int dayInSlot)
        {
            if (_offlineRunning)
            {
                return; // 꺼 둔 진행이 하루를 처리해요
            }

            if (Employed == null)
            {
                PassFreeDay(dayInSlot);
                return;
            }

            int slotInYear = _session.SlotsDone % _rules.slots_per_year;
            int net = _work.PassDay(slotInYear, dayInSlot);
            ShopMonth? shopMonth = _shop?.PassDay(slotInYear, dayInSlot); // 접은 가게의 남은 창업 대출
            _heldPay = net; // 멈추면 돈 세션의 그날은 카드 답 뒤로 미루고 이 글자를 그때 띄워요 (OnPaydayLoanTaken)
            if (!HoldPayday(net > 0))
            {
                PassFinanceDay(slotInYear, dayInSlot, net, net > 0);
                SettleShopDebt(shopMonth);
            }

            PassEventDay(slotInYear, dayInSlot);
        }

        // 직장·가게 사건은 날마다 차례로 날짜를 넘겨요. 여행·입원 칸이면 줄에서 기다려요 (구현계획_직장말풍선 E1).
        // 밤에도 기다렸다가 아침 첫날에 떠요 (결정 388, 달력 개편 1-3). 육아 칸의 사건은 사직서만 남겨요 (결정 472).
        private void PassEventDay(int slotInYear, int dayInSlot)
        {
            int day = GameCalendar.DayOfYear(slotInYear, dayInSlot);
            bool open = WorkFlow.EventsOpen(_loop.Kind, _loop.Place) && !_loop.Asleep;
            OwnerEvents.PassDay(day, open, _loop.Kind == SlotKind.Parenting);
        }

        // 취준 해의 하루예요: 월급날이면 생활비 대출만 내고, 빚으로 끝났으면 날을 멈춰 마무리 화면이에요 (ShowPaydayLoanCard,
        // 결정 548). 꺼 둔 진행이 도는 동안은 그쪽(PassFinanceDayOffline)이 내요.
        private void PassJobSeekingDay(int dayInSlot)
        {
            if (!_offlineRunning && PayLivingLoanIfJobSeeking(dayInSlot))
            {
                _loop.Held = _session.EndedByDebt;
                RefreshOpenMoneyMenu();
                if (_finance.PaydayLivingRepaid > 0)
                {
                    _grade.Hud.FloatMoney(UiText.LivingFloat(_finance.PaydayLivingRepaid)); // 월급이 없어 이 글자만 떠요
                }
            }
        }

        // 취준 해의 달력 월급날(25일)이면 생활비 대출 납입만 내고 true예요. 직장 월급날이 아니라서 카드도 HoldPayday도 거치지
        // 않아요 (결정 548, C4). 온라인과 꺼 둔 동안이 같이 써요.
        private bool PayLivingLoanIfJobSeeking(int dayInSlot)
        {
            if (!JobSeekingYear || _finance == null
                || GameCalendar.Date(_session.SlotsDone % _rules.slots_per_year, dayInSlot).day != WorkRules.PayDay)
            {
                return false;
            }

            _finance.PassLivingLoanPayday();
            RefreshMoneyChip(); // 마지막 납입이면 돈 칩이 꺼져요
            return true;
        }

        // 돈 세션도 하루를 지나요: 월급날 청년월세·적금 납입·신문값, 월말 이자 쌓기·그래프·추첨. 소식은 카드로 차례로 떠요
        // (결정 140·141·143). 월급 글자에 청년월세가 함께 떠야 해서 돈 세션이 먼저 지나요 (최종 리뷰 M-2). 생활비 대출 마감을
        // 넘겨 빚으로 끝났으면 날을 멈춰 그 자리에서 끝내요 (L9: 칸 끝까지 흘리지 않아요, ShowPaydayLoanCard).
        private void PassFinanceDay(int slotInYear, int dayInSlot, int net, bool payday)
        {
            LotteryResult lottery = _finance?.PassDay(slotInYear, dayInSlot, payday);
            _loop.Held = _session.EndedByDebt;
            ShowPay(net);
            ShowLotteryResult(lottery);
            ShowFinanceNews();
            if (payday || GameCalendar.IsMonthEnd(slotInYear, dayInSlot))
            {
                RefreshOpenMoneyMenu(); // 월말에는 주가·이자·추첨이 바뀌어요
            }
        }

        // 메뉴를 보는 동안에도 시간이 흘러서 값이 바뀐 날에 다시 그려요. 매일 그리면 누르던 버튼이 사라져요 (E-10).
        private void RefreshOpenMoneyMenu()
        {
            if (_moneyMenu.gameObject.activeSelf)
            {
                RefreshMoneyMenu();
            }
        }

        // 월급날 상환이 모자라면 날을 멈춰요: 카드는 마을이 보일 때 떠요(ShowPaydayLoanCard). 멈춘 동안은 판을 저장하지 않아서
        // 다시 켜면 같은 월급날에서 다시 멈춰요 (결정 536, L13). 온라인과 꺼 둔 동안이 같이 써요.
        private bool HoldPayday(bool payday)
        {
            if (!payday || _finance == null || _finance.PaydayShort <= 0)
            {
                return false;
            }

            _loop.Held = true;
            return true;
        }

        // 멈춘 월급날의 대출 카드예요. 노후 카드와 같은 카드지만 제목은 달라요 (결정 533~536). 빚으로 끝나 멈췄으면 마무리 화면이에요.
        // 날이 지나는 중(DayPassed)이 아니라 마을을 그릴 때(ShowDay) 띄워요: 다른 카드가 떠 있으면 닫힌 뒤예요.
        private void ShowPaydayLoanCard()
        {
            if (_loop == null || !_loop.Held || !TownOpen(JobSeekingYear)) // 취준 해는 빚 종료로만 멈춰요 (결정 548)
            {
                return;
            }

            if (_session.EndedByDebt)
            {
                ShowEarlyEnd();
                return;
            }

            if (_finance.PaydayShort <= 0)
            {
                OnPaydayLoanTaken(); // 기다리는 사이 돈이 생겼으면 빌리지 않고 그 월급날을 그대로 보내요
                return;
            }

            ShowCard(EndingPresenter.LoanCard(_finance.PaydayOffer(),
                () => Guarded(OnPaydayLoanTaken), () => Guarded(OnLoanDeclined), EndingPresenter.PaydayLoanTitle));
        }

        // [대출 받기]: 모자란 만큼 빌려 멈춘 월급날(바로 앞 날)의 돈 세션을 마저 보내고 날을 다시 흘려요. 카드를 닫으며 저장해요.
        private void OnPaydayLoanTaken()
        {
            _finance.PassPaydayWithLoan(_session.SlotsDone % _rules.slots_per_year, _loop.DayIndex - 1);
            long money = _session.Money;
            _shop?.SettleDebt(); // 가게 빚은 돈 세션의 월급날 뒤예요
            CountShopPay(money);
            _loop.Held = false;
            CloseWorkCard();
            ShowPay(_heldPay);
            _heldPay = 0;
            ShowShopPay();
            ShowFinanceNews();
            RefreshOpenMoneyMenu();
        }

        // 월급이 들어온 날이면 돈 칩에 띄우고 첫 월급·누적 야근 같은 업적을 살펴요 (결정 32).
        private void ShowPay(int net)
        {
            if (net > 0)
            {
                _grade.Hud.FloatMoney(PayFloatText(net));
                CheckWorkAchievements();
            }
        }

        // 월급 글자에 청년월세 지원금과 대출 상환액(전세는 이자, 못 냈으면 그 말), 부모급여를 이어요 (최종 리뷰 B I-1, 결정 437).
        private string PayFloatText(int net)
        {
            if (_finance == null)
            {
                return UiText.PayFloat(net);
            }

            HomeLoan loan = _finance.Housing.Loan;
            long repaid = _finance.PaydayRepaid;
            return UiText.PayDayFloat(net, _finance.PaydaySubsidy, repaid, loan != null && loan.InterestOnly,
                loan != null && repaid == 0, _finance.PaydayLivingRepaid, _finance.PaydayParentBenefit);
        }

        // 새 칸 아침(BeginSlotAtDawn): 앞 칸 마지막 밤까지 날짜가 된 사건을 줄에 세워요. 밤에는 기다렸으니 깬 지금 떠요
        // (리뷰 Minor 4). 해의 첫 칸은 전날이 없어요(안 뜬 사건은 해가 끝날 때 업무함으로 가요).
        private void PassWorkEventsAtDawn()
        {
            int yesterday = GameCalendar.DayOfYear(_session.SlotsDone % _rules.slots_per_year, 0) - 1;
            if ((Employed != null || ShopRunning) && yesterday >= 0)
            {
                OwnerEvents.PassDay(yesterday, WorkFlow.EventsOpen(_loop.Kind, _loop.Place));
            }
        }

        // 닫힌 [부업]·[취미]를 눌렀을 때의 이유 (설계 3-2). 직장이 아니거나 이유가 없으면 null이에요.
        private string WorkClosedReason(Place place) => Employed != null ? _workPresenter.ClosedReason(place) : null;

        // 직장을 시작한 판의 마무리 화면에는 직장 줄을 붙여요. 조기 종료한 판도 같아요 (설계 3-7).
        private void MarkWork(FinalScreenData summary)
        {
            if (_work == null)
            {
                return;
            }

            string line = _workPresenter.FinalLine();
            summary.Enrollment = string.IsNullOrEmpty(summary.Enrollment) ? line : summary.Enrollment + "\n" + line;
        }
    }
}
