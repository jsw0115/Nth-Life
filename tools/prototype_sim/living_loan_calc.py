# 노후 생활비 대출 밸런스 비교 (MISMATCH-095, 구현계획_노후생활비후속). 무작위 없음, 결과가 매번 같아요.
# 사용법: python3 -I living_loan_calc.py params_life_draft_v7.json (v6: params_life_draft_v6.json)
# v7은 생활비 단계(100·80·60%)와 자녀 도움을 더했어요 (게시판 77). 'spending'이 없는 v6은 예전 결과가 그대로 나와요.
# life_calc.py의 월급·자산 식을 가져다 써요. 기존 파일은 바꾸지 않아요.
# 달마다 연금 − 생활비 − 대출 납입을 셈해요. 칸 단위(4·2·4·2번) 대신 달 단위라 카드가 뜨는 달은 게임과 몇 달 다를 수 있어요.
# 복권·예금 이자·주가·건강 관리 값·주택 대출은 넣지 않아요. 은퇴할 때(v6까지는 60세) 가진 돈은 모두 현금이에요.
import contextlib
import io
import os
import runpy

with contextlib.redirect_stdout(io.StringIO()):
    L = runpy.run_path(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'life_calc.py'))

RETIRE, END, PENSION_AGE, PENSION = 60, 100, 65, 0.3
RATE = 0.05  # 신용 3등급: 바탕 4.0% + 1.0%p (HousingRules)
GAP_MONTHS = 60  # 노후에서 한 번에 받는 부족분 (결정 534)


def payment(principal, months):
    r = RATE / 12
    return round(principal * r / (1 - (1 + r) ** -months))


def run(cash, last, living_percent, term, level=100, gift=0, start=RETIRE):
    # term은 달 수, None이면 100세까지예요. (돈이 처음 모자란 나이, 빚으로 끝난 나이, 100세 때 남은 현금 − 빚)
    # level은 생활비 단계(%), gift는 처음 모자랄 때 대출보다 먼저 한 번 받는 자녀 도움(원), start는 은퇴 나이예요
    # (게시판 77). 생활비는 게임(RetirementSession.LivingAt)과 같은 차례로 버림해요.
    living, balance, due, monthly, first = last * living_percent // 100 * level // 100, 0, 0, 0, None
    total = (END - start) * 12

    def income(month):
        return int(last * PENSION) if start + month // 12 >= PENSION_AGE else 0

    def installment():
        all_left = balance + round(balance * RATE / 12)
        return all_left if due <= 1 else min(monthly, all_left)

    for m in range(total):
        age = start + m // 12
        short = cash + income(m) - living - (installment() if balance else 0)
        if short < 0 and gift and not (balance and due <= 1):
            cash, short, gift = cash + gift, short + gift, 0
        if short < 0 and not (balance and due <= 1):  # 마감 달에는 카드가 없어요 (결정 543)
            first = first or age
            gap = sum(living - income(i) for i in range(m, min(m + GAP_MONTHS, total)))
            borrow = max(gap - cash, -short)
            due = due if balance else (term or total - m)  # 100세를 넘는 마감은 안 와요 (남은 빚은 유산에서 빼요)
            balance, cash = balance + borrow, cash + borrow
            monthly = payment(balance, due)
        cash += income(m) - living
        if balance:
            pay, interest = installment(), round(balance * RATE / 12)
            if cash >= pay:
                cash, balance = cash - pay, balance + interest - pay
            else:
                balance += interest
            due -= 1
            if due <= 0 and balance:
                return first, age, cash - balance
    return first, None, cash - balance


def cell(result):
    first, ended, left = result
    if ended:
        return f'{first}세에 빌림 → {ended}세에 빚 종료'
    if first:
        return f'{first}세에 빌림 → 100세까지 감 (남은 {left / 1e8:.1f}억)'
    return f'안 모자람 (남은 {left / 1e8:.1f}억)'


def main():
    P = L['P']
    last = L['monthly_pay']('C', RETIRE - 1 - 24, 'university')[0]
    print(f'C급 대졸, 은퇴 직전 월급 {last:,}원, 연금 {int(last * PENSION):,}원(65세부터), 금리 연 {RATE:.0%}')
    print('대표 경로(params의 profiles)가 60세에 가진 돈과 지금 규칙(생활비 70%, 5년):')
    for name, company, start, has_loan, *rest in P['profiles']:
        edu, tier, share = (rest + [None, None, None])[:3]
        at_retire, _ = L['wealth_at_end']([name, company, start, has_loan, edu, tier, share], 0.045, None)
        pay = L['monthly_pay'](company, RETIRE - 1 - start, edu)[0]
        print(f'  [{name}] {at_retire / 1e8:.1f}억: {cell(run(at_retire, pay, 70, 60))}')
    print('빚으로 끝나는 경계 (C급 대졸, 생활비 70%, 5년):')
    for cash in (500_000_000, 1_000_000_000, 1_400_000_000, 1_500_000_000):
        print(f'  현금 {cash / 1e8:g}억: {cell(run(cash, last, 70, 60))}')
    print('60세에 가진 돈이 적을 때 (C급 대졸):')
    for cash in (0, 100_000_000, 300_000_000):
        print(f'  현금 {cash / 1e8:g}억')
        for living in (70, 50, 30):
            for label, term in (('5년', 60), ('10년', 120), ('100세까지', None)):
                print(f'    생활비 {living}%, 기한 {label}: {cell(run(cash, last, living, term))}')
    print_spending(P)


def run_out(result):
    return f'{result[0]}세' if result[0] else f'안 떨어짐({result[2] / 1e8:.1f}억)'


def print_spending(P):
    # v7: 생활비 단계마다 돈이 처음 떨어지는(대출 카드가 뜨는) 나이. 괄호는 100세 때 남은 현금이에요
    s = P.get('spending')
    if not s:
        return
    print(f'생활비 단계마다 돈이 떨어지는 나이 (자녀 도움 {s["child_help"]:,}원 한 번 없음 → 있음):')
    cases = [list(c) for c in s['cases']]
    for name, company, start, has_loan, *rest in P['profiles']:
        edu, tier, share = (rest + [None, None, None])[:3]
        at_retire, _ = L['wealth_at_end']([name, company, start, has_loan, edu, tier, share], 0.045, None)
        cases.append([name, at_retire, L['monthly_pay'](company, RETIRE - 1 - start, edu)[0], RETIRE])
    for name, cash, last, age in cases:
        cells = [f'{level}% {run_out(run(cash, last, 70, 60, level, 0, age))} → '
                 f'{run_out(run(cash, last, 70, 60, level, s["child_help"], age))}' for level in s['levels']]
        print(f'  [{name}] {age}세 {cash:,}원, 월급 {last:,}원: ' + ' / '.join(cells))


def check():
    assert run(10 ** 10, 2_000_000, 70, 60)[:2] == (None, None)
    assert run(0, 2_000_000, 70, 60)[:2] == (60, 64)  # 60세 첫 달에 빌리면 60번째 달(64세)이 마감
    assert payment(12_000_000, 60) == 226_455
    assert run(0, 2_000_000, 70, 60, 60)[0] == 60 and run(0, 2_000_000, 70, 60, 100, 1_400_000)[0] == 60
    assert run(84_000_000, 2_000_000, 70, 60)[0] == 65  # 월 140만 원 × 60달: 65세 첫 달부터 모자라요
    assert run(84_000_000, 2_000_000, 70, 60, 80)[0] == 67  # 65세에 남은 1,680만 원 ÷ (112만 − 60만) = 32달


check()
main()
