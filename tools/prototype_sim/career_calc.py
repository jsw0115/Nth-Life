# 새 직업 셋(연구원·공무원·자영업)의 수치를 회사원·개발자와 비교해요 (결정 585, 구현설계_고객게시판 18장·E-14).
# 사용법: python3 -I career_calc.py params_life_draft_v9.json   (v7까지는 'careers'가 없어서 쓸 수 없어요)
# 수치 파일에 careers.shop.spots가 있으면(v9, 결정 701) 끝에 가게 자리 비교가 더 나와요. v8 출력은 그대로예요.
# life_calc.py의 월급·자산 식을 가져다 써요. 기존 파일은 바꾸지 않아요.
# 자영업만 무작위예요. 시드가 고정이라 결과가 매번 같아요 (가게 종류마다 표본 samples개, 표본마다 시드 "종류/번호").
# 은퇴 때 돈 = 저축으로 모은 돈 + 퇴직금(자영업은 가게를 넘기고 받는 돈). 성과급·지출 이벤트·투자 손실·학자금은 넣지 않아요.
# "N달치"는 은퇴 때 돈 ÷ 기준 월급이에요. LASTS(60세 은퇴면 210달)보다 많으면 100세까지 돈이 안 떨어져요 (생활비 70%, 연금 30%).
import contextlib
import functools
import io
import math
import os
import random
import runpy

with contextlib.redirect_stdout(io.StringIO()):
    here = os.path.dirname(os.path.abspath(__file__))
    L = runpy.run_path(os.path.join(here, 'life_calc.py'))
    OLD = runpy.run_path(os.path.join(here, 'living_loan_calc.py'))

P = L['P']
C = P['careers']
S = {**C['shop'], **C['shop']['plans'][C['shop']['pick']]}  # 권장안의 불경기를 얹은 자영업 규칙
RATE, RETIRE, START = P['returns'][C['rate_name']], P['retire_age'], 24
FLOOR = L['base_monthly']()  # 자영업 기준 월급의 하한: 최저임금 월 환산액
LASTS = 12 * ((OLD['END'] - RETIRE) * (1 - P['save_rate']) - (OLD['END'] - OLD['PENSION_AGE']) * OLD['PENSION'])
monthly_pay = functools.lru_cache(None)(lambda company, years, edu: L['monthly_pay'](company, years, edu)[0])


def eok(value):
    return f'{value / 1e8:.1f}억'


def civil_ranks(plan, delay=0):
    # 해마다 오르는 월급을 "한 해짜리 직급"으로 펴면 life_calc.py의 식을 그대로 쓸 수 있어요. delay는 첫 승진이 늦는 햇수
    rows = []
    for name, mult, stay in plan['ranks']:
        for _ in range(stay + (0 if rows else delay) if stay else 60 - len(rows)):
            rows.append([name, plan['start'] * mult * (1 + plan['raise'] * len(rows)), 1])
    return rows


def path(company, start, edu, ranks, retire=RETIRE):
    # (총수입, 은퇴 때 돈, 마지막 월급). 둘 다 퇴직금(마지막 월급 × 근속)을 더한 값이에요
    pays = [L['monthly_pay'](company, year, edu, ranks)[0] for year in range(retire - start)]
    severance = pays[-1] * len(pays)
    assets = L['life'](company, start, False, RATE, edu, retire=retire, ranks=ranks)[0]
    return sum(pays) * 12 + severance, assets + severance, pays[-1]


def cell(result):
    total, net, last = result
    return f'총수입 {eok(total)} / 은퇴 때 {eok(net)} / 마지막 월급 {last:,}원({net / last:.0f}달치)'


def print_salaried():
    rows = {'회사원': P['ranks'], '개발자 CTO': C['tech_ranks'], '개발자 대표': P['ceo']['ranks']}
    rows.update({f'연구원 {k}안': v for k, v in C['researcher']['plans'].items()})
    print(f'월급 받는 직업, 대졸 {START}세 입사, 학자금 없음, 승진 누락 없음, {C["rate_name"]}(연 {RATE:.1%})')
    print('  회사(연구소) 등급 = 대학 등급')
    for name, ranks in rows.items():
        cells = [f'{g} {eok(t)}/{eok(n)}' for g in P['company_multiplier']
                 for t, n, _ in [path(g, START, 'university', ranks)]]
        print(f'  {name} (총수입/은퇴 때): ' + ' · '.join(cells))
    print(f'  C급 대졸 한 줄: 회사원 {cell(path("C", START, "university", P["ranks"]))}')
    for key, ranks in C['researcher']['plans'].items():
        print(f'    연구원 {key}안: {cell(path("C", START, "university", ranks))}')


def print_civil():
    print('공무원 (대학·회사 등급과 상관없이 같은 월급, 게임용 초안이고 실제 봉급표가 아니에요)')
    for key, plan in C['civil']['plans'].items():
        ranks = civil_ranks(plan)
        pays = [f'{ranks[y][0]} {L["monthly_pay"]("E", y, None, ranks)[0]:,}' for y in (0, 5, 10, 16, 24, 35)]
        print(f'  {key}안 시작 ×{plan["start"]}, 해마다 +{plan["raise"]:.1%}: ' + ' → '.join(pays) + '원')
        for start in (START, START + 1, START + 2, START + 4):
            print(f'    대졸 {start}세 임용: {cell(path("E", start, None, ranks))}')
        late = civil_ranks(plan, P['education']['high']['first_promo_delay'])
        print(f'    고졸 20세 임용(첫 승진 2년 늦음, 결정 123): {cell(path("E", 20, None, late))}')
    print(f'  견줄 고졸 20세 회사원: C급 {cell(path("C", 20, "high", P["ranks"]))}')
    print(f'                        E급 {cell(path("E", 20, "high", P["ranks"]))}')


def pass_chance(right, line):
    # 필기: 연습 점수를 더해 커트라인을 넘을 확률 (이항 분포)
    e = C['civil']['exam']
    n, need = e['questions'], math.ceil((line - e['practice'] * e['practice_score']) / 10)
    return sum(math.comb(n, k) * right ** k * (1 - right) ** (n - k) for k in range(max(0, need), n + 1))


def interview_chance(right, base):
    # 면접: 회사 면접 식(HiringRules)의 기댓값. 1~95%에서 자르는 것은 경우마다 해요
    e = C['civil']['exam']
    n, shown, total = e['interview_questions'], base + round((e['ability'] - 50) * 0.2), 0
    for k in range(n + 1):
        chance = math.comb(n, k) * right ** k * (1 - right) ** (n - k)
        for style, odds in ((3, e['style_right']), (-2, 1 - e['style_right'])):
            total += chance * odds * max(1, min(95, shown + 4 * k - 3 * (n - k) + style)) / 100
    return total


def exam_odds(written, interview, carry, years):
    # 그해까지 합격할 확률. carry면 필기에 붙고 면접에 떨어진 다음 해 한 번은 필기를 건너뛰어요
    fresh, waived, passed, odds = 1.0, 0.0, 0.0, []
    for _ in range(years):
        won = (fresh * written + waived) * interview
        failed = fresh * written * (1 - interview)
        fresh = fresh * (1 - written) + waived * (1 - interview) + (0 if carry else failed)
        waived = failed if carry else 0
        passed += won
        odds.append(passed)
    return odds


def print_exam():
    e = C['civil']['exam']
    print(f'공채 합격률 (능력 {e["ability"]}, 연습 {e["practice"]}, 해마다 한 번. 줄마다 한 문항을 맞힐 확률)')
    office = [f'{right:.0%} → {interview_chance(right, 50 + e["practice"]):.0%}' for right in e['right']]
    print('  견줄 값: C대 회사원이 C급 회사 한 곳에 붙을 확률 ' + ' · '.join(office) + ' (한 지원 시즌에 여섯 곳까지)')
    for key, plan in e['plans'].items():
        note = ', 필기 합격은 다음 해 한 번 더 써요' if plan['carry'] else ''
        print(f'  {key}안: 필기 {plan["line"]}점 이상 → 면접 기본 {plan["base"]}%{note}')
        for right in e['right']:
            written, interview = pass_chance(right, plan['line']), interview_chance(right, plan['base'])
            odds = exam_odds(written, interview, plan['carry'], max(e['years']))
            cells = ' · '.join(f'{y}년 안 {odds[y - 1]:.0%}' for y in e['years'])
            print(f'    {right:.0%}: 필기 {written:.0%} × 면접 {interview:.0%} → {cells}')


def saved(profit):
    # 한 달에 남는 돈. 생활비는 월급과 같은 70%이고, 적자 달에도 하한의 70%는 써요
    keep = P['save_rate']
    return profit - max(profit * (1 - keep), FLOOR * (1 - keep))


def grow(cash, saving):
    return cash * (1 + (RATE if cash > 0 else S['loan_rate'])) + saving


def loan_payment(principal):
    r = S['loan_rate'] / 12
    return principal * r / (1 - (1 + r) ** -S['loan_months'])


class Shop:
    """가게 한 판이에요. 해마다 cash를 불리고, 접으면 rejoin이 회사원으로 이어요."""

    def __init__(self, kind, index, ability, policy, spot=(1.0, 1.0)):
        self.k, self.rng, self.policy = S['kinds'][kind], random.Random(f'{kind}/{index}'), policy
        self.spot_sales, self.spot_rent = spot  # 자리의 매출·월세 배율 (결정 701). 상가는 1·1
        place = 1 + self.k['place'] * (2 * self.rng.random() - 1)  # 자리 운: 문을 열 때 한 번 정해지고 안 바뀌어요
        self.skill = place * (1 + (ability - 50) * S['ability_step'])
        self.due, self.left = loan_payment(self.k['cost'] * S['loan_share']), S['loan_months']
        self.cash, self.total = 0.0, -self.k['cost'] * (1 - S['loan_share'])
        self.stage = self.regular = self.streak = self.asks = self.losses = self.months = 0
        self.slump, self.closed, self.forced, self.reached, self.years = False, None, False, {}, []

    def profit(self):
        _, sales, rent, slump = S['stages'][self.stage][:4]
        self.slump = self.rng.random() < (S['slump_stay'] if self.slump else S['slump_start'])
        wave = 1 + S['noise'] * (2 * self.rng.random() - 1)
        cut = 1 - self.k['slump'] * slump if self.slump else 1
        margin = self.k['sales'] * sales * self.spot_sales * self.skill * wave * cut * (1 - self.k['material'])
        return margin - self.k['rent'] * rent * self.spot_rent

    def installment(self):
        self.left -= 1
        due = self.due if self.left >= 0 else 0
        self.total -= due
        return due

    def month(self, saving):
        # 이번 달 뒤의 한 해 저축. 여섯 달째 적자면 물어보고, 빚이 창업 자금만큼 쌓이면 어쩔 수 없이 접어요
        profit = self.profit()
        self.total += profit
        self.years[-1] += profit
        self.months += 1
        self.losses += profit < 0
        self.streak = self.streak + 1 if profit < 0 else 0
        self.regular = max(0, self.regular + (1 if profit >= 0 else -1))
        saving += saved(profit) - self.installment()
        self.forced = self.cash + saving < -self.k['cost']
        if self.streak >= S['ask_months']:
            self.asks, self.streak = self.asks + 1, 0
            burn = (FLOOR * (1 - P['save_rate']) - profit) * S['hold_months']
            stay = self.policy == '버티기' or (self.policy == '여유' and self.cash + saving >= burn)
            return saving, self.forced or not stay
        return saving, self.forced

    def year(self, age):
        self.years.append(0.0)
        saving = 0.0
        for _ in range(12):
            saving, close = self.month(saving)
            if close:
                self.closed = age
                self.cash = grow(self.cash, saving + self.k['cost'] * S['salvage'])
                self.total += self.k['cost'] * S['salvage']
                return
        self.cash = grow(self.cash, saving)
        if self.stage + 1 < len(S['stages']):
            name, _, _, _, regular, profit, cost = S['stages'][self.stage + 1]
            if self.regular >= regular and self.years[-1] >= profit * 12 and self.cash >= cost:
                self.stage, self.cash, self.reached[name] = self.stage + 1, self.cash - cost, age + 1
                self.total -= cost

    def rejoin(self, age, retire):
        # 접은 다음 해는 취업 준비(수입·생활비 없음, 지금 게임과 같음), 그 뒤 회사원 사원부터 정년까지
        self.cash = grow(self.cash, -sum(self.installment() for _ in range(12)))
        pay = 0
        for years in range(retire - age - 1):
            pay = monthly_pay(S['rejoin'], years, 'university')
            self.total += pay * 12
            self.cash = grow(self.cash, pay * 12 * P['save_rate'] - sum(self.installment() for _ in range(12)))
        severance = pay * max(0, retire - age - 1)
        self.total, self.cash = self.total + severance, self.cash + severance

    def base_pay(self, years):
        # 노후·고용 비용에 쓸 기준 월급: 마지막 몇 해의 한 달 평균 순이익, 하한은 최저임금 월 환산액
        last = self.years[-years:]
        return max(FLOOR, sum(last) / (12 * len(last)))

    def run(self, start, retire):
        for age in range(start, retire):
            self.year(age)
            if self.closed is not None:
                if age + 1 < retire:
                    self.rejoin(age + 1, retire)
                break
        else:
            # 퇴직금(마지막 월급 × 근속)과 같은 식이에요
            sale = self.base_pay(3) * (retire - start)
            self.total, self.cash = self.total + sale, self.cash + sale
        # 창업 자금 가운데 내 돈은 회사원이라면 남았을 돈이라 이자까지 빼요
        own = self.k['cost'] * (1 - S['loan_share'])
        self.net = self.cash - own * (1 + RATE) ** (retire - start)
        return self


def shops(kind, ability=S['ability'], policy='여유', start=START, retire=RETIRE, spot=(1.0, 1.0)):
    return [Shop(kind, i, ability, policy, spot).run(start, retire) for i in range(S['samples'])]


def spread(values):
    # 하위 10% · 가운데 · 상위 10%
    ordered = sorted(values)
    return [ordered[int((len(ordered) - 1) * q)] for q in (0.1, 0.5, 0.9)]


def share(rows, test):
    return f'{sum(map(test, rows)) / len(rows):.0%}'


def spread_text(values):
    return ' · '.join(eok(v) for v in spread(values))


def shop_line(rows):
    return (f'은퇴 때 {spread_text([r.net for r in rows])} / 총수입 {spread_text([r.total for r in rows])} / '
            f'여섯 달 적자 겪음 {share(rows, lambda r: r.asks > 0)} / 폐업 {share(rows, lambda r: r.closed is not None)}')


def office_spread():
    # 견줄 회사원(C급 대졸): 심사마다 pass_rate로 붙는 판. 누락이 없으면 path와 같아요 (check)
    return [office_run(random.Random(f'회사원/{i}'), C['pass_rate']) for i in range(S['samples'])]


def office_run(rng, chance):
    cash, level, stay, pay = 0.0, 0, 0, 0
    base = monthly_pay('C', 0, 'university')
    for _ in range(START, RETIRE):
        pay = round(base * P['ranks'][level][1])
        cash, stay, need = grow(cash, pay * 12 * P['save_rate']), stay + 1, P['ranks'][level][2]
        if need and stay >= need and rng.random() < chance:
            level, stay = level + 1, 0
    return cash + pay * (RETIRE - START)


def print_shop():
    print(f'자영업 ({START}세 창업, {RETIRE}세에 넘김, 표본 {S["samples"]:,}개. 값은 하위 10% · 가운데 · 상위 10%)')
    office = path('C', START, 'university', P['ranks'])
    print(f'  견줄 값: C급 대졸 회사원 누락 없음 {eok(office[1])}, 심사마다 {C["pass_rate"]:.0%} 합격 '
          f'{spread_text(office_spread())}')
    for key, plan in S['plans'].items():
        S.update(plan)
        print(f'  {key}안: 불경기 시작 달마다 {plan["slump_start"]:.1%}, 이어질 확률 {plan["slump_stay"]:.0%}')
        for kind in S['kinds']:
            print(f'    [{kind}] {shop_line(shops(kind))}')
    S.update(S['plans'][S['pick']])
    print(f'{S["pick"]}안 자세히')
    for kind, k in S['kinds'].items():
        print(f'  [{kind}] 창업 자금 {k["cost"]:,}원, 대출 {S["loan_share"]:.0%}의 월 상환액 '
              f'{loan_payment(k["cost"] * S["loan_share"]):,.0f}원 × {S["loan_months"]}달')
        for name, normal, bad in monthly_profits(k):
            print(f'    {name}: 보통 달 {normal:,.0f}원, 불경기 달 {bad:,.0f}원')
        print_shop_detail(shops(kind))


def monthly_profits(k, spot=(1.0, 1.0)):
    # 단계마다 (이름, 보통 달 순이익, 불경기 달 순이익). 능력 50, 자리 운과 흔들림이 없을 때
    for name, sales, rent, slump, *_ in S['stages']:
        sales, rent = sales * spot[0], rent * spot[1]
        margin = k['sales'] * sales * (1 - k['material'])
        yield name, margin - k['rent'] * rent, margin * (1 - k['slump'] * slump) - k['rent'] * rent


def print_shop_detail(rows):
    open_rows = [r for r in rows if r.closed is None]
    print(f'    적자 달 {sum(r.losses for r in rows) / sum(r.months for r in rows):.0%}, '
          f'폐업한 나이 {closed_ages(rows)}, 폐업한 판 은퇴 때 {spread_text([r.net for r in rows if r.closed is not None])}, '
          f'계속한 판 {spread_text([r.net for r in open_rows])}')
    print(f'    단계에 오른 판(가운데 나이): {stage_text(rows)}')
    for years in (1, 3):
        pays = ' · '.join(f'{v:,.0f}' for v in spread([r.base_pay(years) for r in open_rows]))
        print(f'    기준 월급 {years}년 평균: {pays}원, 10년 평균과 20% 넘게 다름 '
              f'{share(open_rows, lambda r: abs(r.base_pay(years) / r.base_pay(10) - 1) > 0.2)}, '
              f'100세까지 돈이 남음 {share(open_rows, lambda r: r.net >= r.base_pay(years) * LASTS)}')


def stage_text(rows):
    return ' · '.join(f'{s[0]} {share(rows, lambda r: s[0] in r.reached)}'
                      f'({spread([r.reached[s[0]] for r in rows if s[0] in r.reached])[1]}세)' for s in S['stages'][1:])


def print_shop_spots():
    print(f'가게 자리 비교 ({S["pick"]}안, 결정 701. 순이익은 능력 50·운 없음, 판은 능력 {S["ability"]}, '
          '값은 하위 10% · 가운데 · 상위 10%)')
    for spot, scale in S['spots'].items():
        print(f'  {spot}: 매출 ×{scale[0]}, 월세 ×{scale[1]}')
        for kind, k in S['kinds'].items():
            rows = shops(kind, spot=scale)
            profits = ' · '.join(f'{n} {a:,.0f}/{b:,.0f}' for n, a, b in monthly_profits(k, scale))
            print(f'    [{kind}] 보통 달/불경기 달: {profits}')
            print(f'      {shop_line(rows)}')
            print(f'      단계에 오른 판(가운데 나이): {stage_text(rows)}')


def closed_ages(rows):
    return ' · '.join(f'{v}세' for v in spread([r.closed for r in rows if r.closed is not None]))


def print_shop_choices():
    kind = list(S['kinds'])[1]
    print(f'[{kind}] 능력·정책·나이를 바꿀 때')
    for ability in (40, 80):
        print(f'  능력 {ability}: {shop_line(shops(kind, ability))}')
    for policy in ('접기', '버티기'):
        rows = shops(kind, policy=policy)
        print(f'  늘 {policy}: {shop_line(rows)} / 빚이 창업 자금만큼 쌓여 접음 {share(rows, lambda r: r.forced)}')
    print(f'  고졸 20세 창업: {shop_line(shops(kind, start=20))}')
    for retire in (65, 70):
        print(f'  {retire}세까지 함: {shop_line(shops(kind, retire=retire))}')


def check():
    # 자영업 식에 회사원 월급을 넣으면 life_calc.py의 60세 자산이 나와야 해요 (반올림 오차만 허용)
    cash = 0.0
    for year in range(RETIRE - START):
        cash = grow(cash, sum(saved(monthly_pay('C', year, 'university')) for _ in range(12)))
    assets = L['life']('C', START, False, RATE, 'university')[0]
    assert abs(cash - assets) < 10, (cash, assets)
    whole = path('C', START, 'university', P['ranks'])[1]
    assert abs(office_run(random.Random(0), 1) - whole) < 10
    assert saved(-1_000_000) == -1_000_000 - FLOOR * (1 - P['save_rate'])
    # LASTS 경계가 living_loan_calc.py의 달 단위 계산과 같아야 해요
    old_age = [OLD['run'](round(2_000_000 * LASTS) + more, 2_000_000, 70, 60)[0] for more in (0, -1)]
    assert old_age == [None, 99], old_age
    assert exam_odds(0.5, 0.5, False, 2) == [0.25, 0.4375] and exam_odds(0.5, 0.5, True, 2) == [0.25, 0.5]
    rows = civil_ranks({'start': 1, 'raise': 0.1, 'ranks': [['9급', 1.0, 2], ['7급', 2.0, 0]]})
    assert [round(r[1], 2) for r in rows[:4]] == [1.0, 1.1, 2.4, 2.6] and len(rows) == 60


check()
print_salaried()
print_civil()
print_exam()
print_shop()
print_shop_choices()
if 'spots' in S:
    print_shop_spots()
