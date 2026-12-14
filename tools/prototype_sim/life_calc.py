# MVP 수치 초안 인생 전체 계산 예 (결정 116, 120). 무작위 없음, 결과가 매번 같아요.
# 사용법: python3 -I life_calc.py params_life_draft_v6.json   (v1~v5: params_life_draft_v1.json ~ _v5.json)
# v6은 D-20(유산 단계 몰림) 비교를 더했어요 (결정 493·512): 60세 → 100세 순자산과 안마다 다음 집 단계.
# v5까지 파일에는 'legacy' 키가 없어서 예전 결과가 그대로 나와요.
# v5는 대졸 +10%를 대학 등급별 가산(28차 결정 255)으로 바꿨어요. v4까지 파일에는 university_bonus 키가 없어서
# 예전 결과가 그대로 나와요.
# v4는 v3에 대표가 60세 뒤에도 일하는 계산 예(결정 161, 195)를 더했어요. v3까지 파일에는 'ceo' 키가 없어서
# 예전 결과가 그대로 나와요.
# v3는 15차 결정(148, 150, 151, 147)의 대졸 +10%, 장학금, 경로별 상환 비율, 연금을 더했어요.
# v2는 13차 결정(121, 123, 124, 132)의 학력 보정·전문대·등록금을 더했어요. v1 파일에는 그 키가 없어서
# 예전 결과가 그대로 나와요.
# 인생 전체 시뮬레이터가 아니에요(결정 120). 연봉 → 저축·학자금 상환 → 자산 → 파이어족 조건의
# 대표 경로와 주택 대출 상환액만 계산해요. 승진 누락·지출 이벤트·투자 손실은 넣지 않았어요.
import json
import sys

P = json.load(open(sys.argv[1], encoding='utf-8'))


def base_monthly():
    # 신입 월급 하한 = 최저임금 시급 × 월 환산 시간 (기획서 8장 "신입 월급 하한")
    return P['min_wage_hourly_2027'] * P['monthly_hours']


def edu_rule(edu):
    # v2: 학력별 월급 보정·첫 승진 지연·학기 수 (결정 123, 124). v1에는 없어서 빈 규칙이에요
    return P.get('education', {}).get(edu, {})


def pay_bonus(company, edu, univ=None):
    # v5: 대졸 가산은 대학 등급에 따라요 (결정 255). 대학 등급을 안 주면 회사와 같은 등급으로 계산해요
    if edu == 'university' and 'university_bonus' in P:
        return P['university_bonus'][univ or company]
    return edu_rule(edu).get('pay_bonus', 0)


def monthly_pay(company, years, edu=None, ranks=None, univ=None):
    # 승진 누락 없이 직급마다 정한 햇수를 채우면 바로 승진한다고 가정해요. ranks가 없으면 회사원 직급표
    e, ranks = edu_rule(edu), ranks or P['ranks']
    pay = base_monthly() * P['company_multiplier'][company] * (1 + pay_bonus(company, edu, univ))
    left, delay = years, e.get('first_promo_delay', 0)
    for name, mult, stay in ranks:
        stay, delay = (stay + delay if stay else 0), 0
        if stay == 0 or left < stay:
            return round(pay * mult), name
        left -= stay
    return round(pay * ranks[-1][1]), ranks[-1][0]


def tuition_loan(tier):
    # 학기당 등록금 대출 = 등록금 − (v3) 집안 형편별 연간 국가장학금의 절반 (결정 150)
    s = P['student_loan']
    grant = s.get('scholarship_by_tier', {}).get(str(tier), 0) / 2
    return round(max(0, s.get('tuition_per_semester', 0) - grant))


def loan_principal(has_loan, edu=None, tier=None):
    # 생활비 대출 + (v2) 등록금 대출, 학기 수는 학력에 따라 (결정 132)
    s = P['student_loan']
    semesters = edu_rule(edu).get('semesters', s['semesters'])
    return (s['per_semester'] + tuition_loan(tier)) * semesters if has_loan else 0


def goals():
    f = P['fire']
    return P.get('track_goals') or [f['assets_candidate'], f['assets']]


def life(company, start_age, has_loan, rate, edu=None, tier=None, share=None, retire=None, ranks=None):
    # 해마다: 연봉 × 저축 비율을 모으고, 학자금은 이자를 붙인 뒤 연봉 × 상환 비율만큼 갚아요
    assets, loan, s = 0.0, float(loan_principal(has_loan, edu, tier)), P['student_loan']
    loan_done, ages = None, {}
    share = s['repay_share'] if share is None else share
    for age in range(start_age, retire or P['retire_age']):
        monthly, _ = monthly_pay(company, age - start_age, edu, ranks)
        saving = monthly * 12 * P['save_rate']
        if loan > 0:
            repay = min(loan * (1 + s['rate']), monthly * 12 * share)
            loan = loan * (1 + s['rate']) - repay
            saving -= repay
            if loan <= 1:
                loan, loan_done = 0, age + 1
        assets = assets * (1 + rate) + saving
        for goal in goals():
            if goal not in ages and assets >= goal:
                ages[goal] = age + 1
    return round(assets), loan_done, ages


def mortgage_monthly(credit):
    # 원리금 균등 상환: 월 상환액 = 원금 × r / (1 − (1 + r)^−n)
    h = P['house']
    r = (h['base_rate'] + P['credit_add'][credit]) / 12
    n, principal = h['years'] * 12, h['price'] * h['ltv']
    return round(principal * r / (1 - (1 + r) ** -n))


def age_text(ages, goal):
    return f'{ages[goal]}세' if goal in ages else '정년 전 못 넘음'


def print_profile(name, company, start, has_loan, edu=None, tier=None, share=None):
    print(f'  [{name}]')
    for label, rate in P['returns'].items():
        assets, loan_done, ages = life(company, start, has_loan, rate, edu, tier, share)
        loan = f'학자금 상환 끝 {loan_done}세' if has_loan else '학자금 없음'
        reach = ' / '.join(f'{g:,}원 넘는 나이 {age_text(ages, g)}' for g in goals())
        print(f'    {label}(연 {rate:.1%}): 60세 자산 {assets:,}원 / {loan} / {reach}')


def print_ceo():
    # v4: 대표는 정년이 없어서(결정 161) 은퇴 나이를 바꿔 가며 계산해요. 연금은 65세, 65세 뒤 은퇴면 은퇴 나이부터
    c, pn = P.get('ceo'), P.get('pension')
    if not c:
        return
    print('대표가 60세 뒤에도 일할 때 (결정 195, 예금 절반 + 주식 절반 기준):')
    rate = P['returns']['예금 절반 + 주식 절반']
    for name, company, start, has_loan, edu, tier, share in c['profiles']:
        print(f'  [{name}] 대표가 되는 나이 {start + sum(r[2] for r in c["ranks"])}세')
        for retire in c['retire_ages']:
            assets, _, _ = life(company, start, has_loan, rate, edu, tier, share, retire, c['ranks'])
            last, rank = monthly_pay(company, retire - 1 - start, edu, c['ranks'])
            begin = max(pn['start_age'], retire)
            print(f'    {retire}세 은퇴: 자산 {assets:,}원 / 마지막 직급 {rank}, 월급 {last:,}원 / '
                  f'연금 {begin}세부터 월 {round(last * pn["rate"]):,}원 / 소득 공백 {begin - retire}년')


def print_rebirth():
    # 환생석: 무료 경로(출석·광고)만으로 며칠 모아야 하는지 (엔딩 뱃지·업적은 빼고 계산)
    r = P['rebirth']
    daily = sum(r['daily_free'].values())
    print(f'환생석 하루 무료 획득(출석 + 광고 상한): {daily}개')
    for tier, cost in enumerate(r['family_tier_cost'], 1):
        print(f'  집안 형편 {tier}단계 고르기 {cost}개 → 무료로 {-(-cost // daily)}일, '
              f'첫 엔딩 뱃지 1개({r["first_ending_badge"]}개)를 더하면 {-(-max(0, cost - r["first_ending_badge"]) // daily)}일')
    print(f'  재능 카드 1장 {r["talent_card_cost"]}개')


def print_pension():
    # v3: 연금 월액 = 정년 직전 월급 × 비율, 수급 시작 나이부터 (결정 147, 기획서 8장 65세)
    pn = P.get('pension')
    if not pn:
        return
    seen = set()
    for _, company, start, _, *rest in P['profiles']:
        edu = rest[0] if rest else None
        if (company, edu) in seen:
            continue
        seen.add((company, edu))
        last, _ = monthly_pay(company, P['retire_age'] - 1 - start, edu)
        label = {'university': '대졸', 'college': '전문대', 'high': '고졸'}.get(edu, edu)
        print(f'  연금 [{company}급, {label}]: 정년 직전 월급 {last:,}원 → {pn["start_age"]}세부터 월 {round(last * pn["rate"]):,}원')


def print_salary_table():
    # v5: 회사 등급 × 대학 등급 신입 월급. 마지막 칸은 전문대·고졸·검정고시
    if 'university_bonus' not in P:
        return
    print('신입 월급, 회사 × 대학 등급 (원):')
    for company in P['company_multiplier']:
        cells = [f"{g} {monthly_pay(company, 0, 'university', univ=g)[0]:,}" for g in P['university_bonus']]
        print(f'  {company}사: ' + ' / '.join(cells) + f' / 가산 없음 {monthly_pay(company, 0)[0]:,}')


def wealth_at_end(profile, work_rate, retire_rate, living=('', 0, 0)):
    # v6: 60세 자산 + 퇴직금(직전 월급 × 근속) → 해마다 수익 + 연금(65세부터) − 노후 보기 값 − 생활비. 0 아래로는 안 가요
    # retire_rate가 None이면 일할 때 수익률이 이어져요. living은 (이름, 직전 월급 비율, 고정 월액)
    _, company, start, has_loan, *rest = profile
    edu, tier, share = (rest + [None, None, None])[:3]
    d, retire, pn = P['legacy'], P['retire_age'], P['pension']
    assets, _, _ = life(company, start, has_loan, work_rate, edu, tier, share)
    last, _ = monthly_pay(company, retire - 1 - start, edu)
    at_retire = assets = assets + last * (retire - start)
    rate = work_rate if retire_rate is None else retire_rate
    spend = round(last * living[1]) + living[2]
    for age in range(retire, d['end_age']):
        income = round(last * pn['rate']) * 12 if age >= pn['start_age'] else 0
        assets = max(0.0, assets * (1 + rate) + income - d['choice_cost_yearly'] - spend * 12)
    return round(at_retire), round(assets)


def home_tier(net, thresholds):
    # 1~5단계. 게임의 LegacyRules.TierOf(0~4)와 같은 '이상' 비교예요
    return sum(net >= t for t in thresholds) + 1


def after_tax(net, rule):
    # 상속 재산 전체에 매긴 세금을 뺀 값. 구간은 [위 끝(None이면 끝없음), 세율]
    taxable, tax, low = max(0, net - rule['deduction']), 0, 0
    for high, rate in rule['brackets']:
        high = high or float('inf')
        tax += max(0, min(taxable, high) - low) * rate
        low = high
    return net - tax


def spread_thresholds(nets):
    # 역산값(제안): 대표 경로의 100세 순자산을 다섯 묶음으로 고르게 나누는 값 (억 원 아래는 버림)
    # shortcut: 값이 겹치면 그 단계가 비어요 (지금 결과는 겹치지 않음). 겹치면 묶음 나누는 방법을 바꿔요
    ordered = sorted(nets)
    return [ordered[len(ordered) * k // 5] // 10 ** 8 * 10 ** 8 for k in range(1, 5)]


def legacy_points():
    # 대표 경로 × 일할 때 수익률. (경로, 일할 때 수익률) 목록
    return [(profile, rate) for rate in P['returns'].values() for profile in P['profiles']]


def legacy_options(points, retire_rate, spread):
    # [(안 묶음, [(이름, [점마다 다음 집 단계])])]. 안은 하나씩만 적용해요
    d = P['legacy']
    base = d['thresholds']
    ends = lambda living: [wealth_at_end(p, r, retire_rate, living)[1] for p, r in points]
    nets = ends(('', 0, 0))
    tiers = lambda values, th=base: [home_tier(v, th) for v in values]
    return [
        ('지금 규칙', [('', tiers(nets))]),
        ('노후 지출', [(living[0], tiers(ends(living))) for living in d['living']]),
        ('상속세', [(n, tiers([after_tax(v, rule) for v in nets])) for n, rule in d['tax']]),
        ('자녀 수로 나눔', [(f'{k}명', tiers([v // k for v in nets])) for k in d['children']]),
        ('기준 올림', [(f'×{k}', tiers(nets, [t * k for t in base])) for k in d['raise']]
         + [('역산 ' + '·'.join(f'{t / 1e8:g}억' for t in spread), tiers(nets, spread))]),
    ]


def check_legacy():
    base = P['legacy']['thresholds']
    real = P['legacy']['tax'][0][1]
    assert home_tier(99_999_999, base) == 1 and home_tier(100_000_000, base) == 2
    assert home_tier(1_500_000_000, base) == 5
    assert round(after_tax(1_500_000_000, real)) == 1_500_000_000 - 240_000_000
    assert after_tax(500_000_000, real) == 500_000_000


def print_legacy_paths(retire_rate, spread):
    d = P['legacy']
    work_rate = P['returns'][d['rate_name']]
    points = [(profile, work_rate) for profile in P['profiles']]
    options = legacy_options(points, retire_rate, spread)
    print(f'  경로별, 일할 때 {d["rate_name"]} (단계는 묶음 안의 이름 차례로 a/b/c)')
    for i, (profile, rate) in enumerate(points):
        at_retire, net = wealth_at_end(profile, rate, retire_rate)
        cells = ' | '.join(f'{group} ' + '/'.join(str(t[i]) for _, t in rows) for group, rows in options)
        empty = [x[0] for x in d['living'] if wealth_at_end(profile, rate, retire_rate, x)[1] == 0]
        gone = f' (100세 전에 돈이 다 떨어짐: {", ".join(empty)})' if empty else ''
        print(f'    [{profile[0]}] 60세 {at_retire / 1e8:.1f}억 → 100세 {net / 1e8:.1f}억 | {cells}{gone}')


def print_legacy_counts(retire_rate, spread):
    points = legacy_points()
    print(f'  단계별 경로 수 (1~5단계, 경로 × 일할 때 수익률 {len(points)}개)')
    for group, rows in legacy_options(points, retire_rate, spread):
        for name, tiers in rows:
            print(f'    {group} {name}: ' + ' '.join(str(tiers.count(t)) for t in range(1, 6)))


def print_legacy():
    d = P.get('legacy')
    if not d:
        return
    check_legacy()
    for label, retire_rate in d['retire_rate'].items():
        # 역산값(제안)은 지금 규칙의 100세 순자산으로만 정해요
        spread = spread_thresholds([wealth_at_end(p, r, retire_rate)[1] for p, r in legacy_points()])
        print(f'D-20 유산 단계 (결정 493), 노후는 {label}:')
        print_legacy_paths(retire_rate, spread)
        print_legacy_counts(retire_rate, spread)


def main():
    f = P['fire']
    print(f'신입 월급 하한(E급): {base_monthly():,}원')
    print('회사 등급별 신입 월급:', ', '.join(f'{g} {monthly_pay(g, 0)[0]:,}원' for g in P['company_multiplier']))
    print_salary_table()
    print('C급 직급별 월급:', ', '.join('{1} {0:,}원'.format(*monthly_pay('C', y)) for y in (0, 4, 8, 14, 20)))
    if 'education' in P:
        print('C급 대졸 직급별 월급:', ', '.join('{1} {0:,}원'.format(*monthly_pay('C', y, 'university'))
                                          for y in (0, 4, 8, 14, 20)))
        names = {'university': '대졸', 'college': '전문대'}
        note = ' (장학금 없을 때, 형편 5단계)' if 'scholarship_by_tier' in P['student_loan'] else ''
        print(f'학자금 대출 원금{note}:', ', '.join(f'{v} {loan_principal(True, k):,}원' for k, v in names.items()))
    else:
        print(f'학자금 대출 원금: {loan_principal(True):,}원')
    print(f'파이어족 조건: {f["max_age"]}세 이하 / 투자의 신: 자산 {P["investment_god_assets"]:,}원')
    print_results()


def print_results():
    for profile in P['profiles']:
        print_profile(*profile)
    print_pension()
    print_ceo()
    print_rebirth()
    print('주택 대출 월 상환액(원리금 균등):', ', '.join(f'{c}등급 {mortgage_monthly(c):,}원' for c in P['credit_add']))
    print_legacy()


main()
