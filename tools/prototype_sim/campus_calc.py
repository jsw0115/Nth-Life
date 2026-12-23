# 대학 휴학 균형과 학점 초안 계산 (고객 게시판 22·23, 제안). 무작위 없음, 결과가 매번 같아요.
# 사용법: python3 -I campus_calc.py params_campus_draft_v1.json
# life_calc.py는 대학을 입사 나이와 대출 원금으로만 세서, 대학 칸이 필요한 두 가지만 여기서 따로 계산해요.
# 휴학 해에는 용돈·자연 감소·등록금이 없어요 (SpanLoop.cs, EffectPlan). 돈은 만 원이에요.
import json
import sys
from itertools import product

P = json.load(open(sys.argv[1], encoding='utf-8'))
HIRE = P['hiring']
SHARE = [d * 3 / sum(P['slot_days']) for d in P['slot_days']]  # 칸 하나의 몫. 한 해 합은 3 (SlotWeight.cs)
TERMS = SHARE[0] + SHARE[2]
SUMMER, WINTER = SHARE[1], SHARE[3]


def study_year():
    # 보통 해 (가정): 두 학기 전공 공부, 여름 알바, 겨울 집에서 쉬기
    job = P['part_time']
    return {'money': 3 * P['allowance'] + SUMMER * job['money'], 'major': TERMS * P['major_gain'],
            'stamina': 3 * P['decay_stamina'] + SUMMER * job['stamina'] + WINTER * P['rest_stamina']}


def job_year():
    # 휴학하지 않고 그해 네 칸을 모두 알바로 보낸 해
    job = P['part_time']
    return {'money': 3 * (P['allowance'] + job['money']), 'major': 0,
            'stamina': 3 * (P['decay_stamina'] + job['stamina'])}


def graduate(years, leave):
    s = dict(P['start'], money=0, major=0, career=0)
    for change in years + [leave]:
        for k, v in change.items():
            s[k] += v
    return s


def loan():
    return 8 * max(0, P['tuition'] - P['grant_per_term'][P['tier'] - 1])


def print_leaves():
    year = study_year()
    rows = [('휴학 안 함', [year] * 4, {}, 0), ('휴학 안 함, 한 해를 알바로', [year] * 3 + [job_year()], {}, 0)]
    rows += [(name, [year] * 4, leave, 1) for name, leave in P['leaves']]
    base = graduate([year] * 4, {})
    print(f'졸업 때 비교 (형편 {P["tier"]}단계, 등록금은 모두 대출이라 빚 {loan()}만 원은 어느 길이나 같음, %p는 휴학 안 함과의 차이):')
    for name, years, leave, late in rows:
        s = graduate(years, leave)
        major = (s['major'] - base['major']) * P['ability_factor'] + s['career']
        office = (s['language'] - base['language']) * P['ability_factor'] + s['career']
        print(f'  [{name}] 돈 {s["money"]:,.0f}만, 언어 {s["language"]:.0f}, 전공 능력 +{s["major"]:.0f}, '
              f'기술 {s["technical"]:.0f}, 체력 {s["stamina"]:.0f}, 합격률 개발자 {major:+.1f}%p · 회사원 {office:+.1f}%p, 졸업 {late}년 늦음')
    pay = expected_pay('C', 0)[1] * 12
    print(f'  1년 늦게 취업해서 못 번 첫해 연봉 (C급 대학 기대값): {pay:,.0f}만, 그중 저축 {P["save_rate"]:.0%}는 {pay * P["save_rate"]:,.0f}만')


def rates(grade, bonus):
    # 표시 합격률 (HiringRules.RateParts). 전공 일치, 코딩 테스트·답변 보정 0
    own = HIRE['university'][HIRE['grades'].index(grade)] + HIRE['major_match']
    own += round((HIRE['ability'] - 50) * P['ability_factor']) + bonus
    return [max(1, min(95, b + own)) / 100 for b in HIRE['base']]


def expected_pay(grade, bonus):
    # 회사 6곳(등급마다 1곳)에 높은 곳부터 지원해 처음 붙은 곳에 가요. (붙을 확률, 기대 첫 월급)
    left, pay, raised = 1.0, 0.0, 1 + HIRE['pay_bonus'][HIRE['grades'].index(grade)]
    for rate, mult in zip(rates(grade, bonus), HIRE['company_multiplier']):
        pay += left * rate * HIRE['base_pay'] * mult * raised
        left *= 1 - rate
    return 1 - left, pay


def print_bonus():
    years = sum(mult * stay for mult, stay in HIRE['ranks'])
    bonus = P['graduation_bonus']
    print(f'합격률 +{bonus}%p의 값 (한 시즌에 6곳 지원, 답변 보정 0):')
    for grade in HIRE['shown_for']:
        (before_p, before), (after_p, after) = expected_pay(grade, 0), expected_pay(grade, bonus)
        gain = after - before
        print(f'  {grade}급 대학: 그 시즌에 취업할 확률 {before_p:.1%} → {after_p:.1%}, 기대 첫 월급 {before:.1f}만 → {after:.1f}만 '
              f'(첫해 +{gain * 12:.0f}만, 60세까지 승진하며 다니면 +{gain * 12 * years:,.0f}만)')


def term_odds(student):
    # 1학기는 카드 칸이라 공부를 골라도 전공 공부가 뜬 때(가중치 2/5)만 전공이에요. (전공, 다른 공부, 그 밖)
    w = P['study_weights']
    major = student['card'] * w['major'] / (w['major'] + w['other'])
    campus, other = student['second']
    return [(major, student['card'] - major, 1 - student['card']), (campus, other, 1 - campus - other)]


def gpa(rule, odds):
    # 학기마다 A·B·C 확률(두 학기 평균)과 졸업 학점 A·B·C 확률. 경우의 수를 모두 더해 정확해요
    letters = [sum(p for t in (0, 1) for p, pt in zip(odds[t], rule['points'][t]) if pt == want) / 2
               for want in (4, 3, 2)]
    totals = {0: 1.0}
    for term in range(8):
        after = {}
        for (total, p), (q, pt) in product(totals.items(), zip(odds[term % 2], rule['points'][term % 2])):
            after[total + pt] = after.get(total + pt, 0) + p * q
        totals = after
    a_cut, b_cut = P['graduation_cuts']
    a = sum(p for total, p in totals.items() if total / 8 >= a_cut)
    b = sum(p for total, p in totals.items() if b_cut <= total / 8 < a_cut)
    return letters, [a, b, 1 - a - b]


def percent(values):
    return '/'.join(f'{v:.0%}' for v in values)


def print_gpa():
    print('학점 비율 A/B/C (학기마다, 졸업 때)와 A 학기 다음 학기 장학금 합계 (4년, 만 원):')
    for name, rule in P['gpa_rules'].items():
        print(f'  [{name}]')
        for kind, student in P['students'].items():
            odds = term_odds(student)
            letters, final = gpa(rule, odds)
            a_terms = sum(p for t in range(7) for p, pt in zip(odds[t % 2], rule['points'][t % 2]) if pt == 4)
            money = ', '.join(f'{s}만이면 {a_terms * s:.0f}' for s in P['scholarships'])
            print(f'    {kind}: 학기 {percent(letters)}, 졸업 {percent(final)}, 장학금 {money}')
    net = [P['tuition'] - g for g in P['grant_per_term']]
    print(f'  학기 등록금에서 국가장학금을 뺀 돈 (형편 1~5단계): {net}만 원. 장학금은 이 값을 넘지 않아야 해요')


def check():
    # 한 해 몫은 3칸, 확률의 합은 1, 휴학 안 하고 한 해를 알바로 보내면 지금 알바 휴학과 돈이 같아요 (게시판 23)
    assert abs(sum(SHARE) - 3) < 1e-9
    assert job_year()['money'] - 3 * P['allowance'] == P['leaves'][0][1]['money']
    for rule, student in product(P['gpa_rules'].values(), P['students'].values()):
        assert all(abs(sum(part) - 1) < 1e-9 for part in gpa(rule, term_odds(student)))


def main():
    check()
    print_leaves()
    print_bonus()
    print_gpa()


main()
