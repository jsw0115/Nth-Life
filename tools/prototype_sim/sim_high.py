# MVP 수치 초안 고교~취업 시뮬레이터 (결정 64, 67, v2는 결정 87~94, 98, v3는 결정 108~111, 111은 계산 변화 없음,
# v4는 28차 결정 251, 253, 254, 258, 268, 269: 고교 특화 +1, 지식·성향 답변 보정, 대학 면접, 수능 경계 다시 맞춤)
# v5는 달력 개편(한 해 4칸, 칸 날수 122·62·122·59, 결정 387·390): 수치 파일에 slot_days가 있을 때만 칸마다 값(용돈·감소·
# 보기 효과·돈·강제 휴식)을 날수에 비례해 나눠요. 입원 회복은 나누지 않아요(결정 402). 계절학기는 대학이라 넣지 않아요.
# 사용법: python3 -I sim_high.py params_high_draft_v5.json   (v1~v4: params_high_draft_v1.json ~ _v4.json)
#         기준 점수를 맞출 때: python3 -I sim_high.py params_high_draft_v3.json --percentiles
# 초1~중3은 data/prototype/ 게임 데이터와 tools/data_export/verify_prototype.py 규칙을 그대로 써요
# (sim.py와 결과가 같다고 확인한 규칙). sim.py와 params_draft_v2.json은 바꾸지 않아요.
# v1 파일에는 v2 키(tracks, practical 등)가, v2 파일에는 v3 키(track_weights, arts_grades)가, v3 파일에는
# v4 키(high_specialty, university_interview, knowledge_correct)가, v4 파일에는 v5 키(slot_days)가 없어서
# 예전 파일로 돌리면 예전 결과가 똑같이 나와요.
import json
import os
import random
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'data_export'))
import verify_prototype as proto  # noqa: E402

H = json.load(open(sys.argv[1], encoding='utf-8'))
R = proto.Rules(os.path.join(HERE, '..', '..', 'data', 'prototype'))
SURV = ['stamina', 'mental', 'health']
MID_TARGETS = ['school_science_high', 'school_foreign_language_high', 'school_arts_high', 'school_vocational_high']
N = 2000
V2 = 'tracks' in H
SLOT_DAYS = H.get('slot_days')  # v5: 한 해 칸 날수. 없으면 칸마다 값이 같아요 (v1~v4)
BASE_SLOTS = 3  # 한 해 합계를 맞추는 옛 칸 수 (Assets/_Project/Scripts/Life/SlotWeight.cs BaseSlots)


def pool(cat):
    return [c for c in H['choices'] if c['cat'] == cat]


def apply(s, eff, st):
    R.apply(s, {('highest_ability' if k == 'top' else k): v for k, v in eff.items()}, st)


def suneung_keys(track):
    # 수능 영역별 능력치 목록. 같은 능력치가 두 영역에 쓰이면 두 번 들어가요.
    if not V2:
        return ['language', 'math_science']
    keys = ['language', 'math_science', 'language', H['suneung']['track_inquiry'][track]]
    if track in H['practical']['tracks']:
        keys.append('art')
    return keys


def suneung_weights(track):
    # v3: 진로 성향별 영역 비중 (결정 109). 실기용 미술은 비중 1.
    w = H['suneung'].get('track_weights', {}).get(track)
    if w is None:
        return None
    return w + ([1] if track in H['practical']['tracks'] else [])


def make_scorer(keys, weights=None):
    weights = weights or [1] * len(keys)

    def score(s, o):
        e = o['eff']
        top = e.get('top', 0) if R.highest(s) in keys else 0
        return top + sum(w * e.get(k, 0) for k, w in zip(keys, weights))
    return score


def pick(s, aff, scorer):
    best = max(aff, key=lambda o: scorer(s, o))
    if scorer(s, best) == 0:
        best = max(aff, key=lambda o: sum(o['eff'].get(k, 0) for k in SURV))
    return best


def specialty_of(target, passed):
    # v4: 특목고에 입학한 학생만 그 학교의 특화 능력치가 있어요 (결정 258). 일반고는 없음
    return H.get('high_specialty', {}).get(target) if passed else None


def add_specialty(s, spec, choice):
    if spec and choice['cat'] in ('study', 'arts'):
        s[spec] += H['high_specialty_gain']


def weigh(value, slot, carry, key):
    # SlotWeight.Apply와 같아요: (값 x 날수 x 3 + 이월)을 한 해 날수로 나눠 0 쪽으로 자르고, 나머지는 이월에 남겨요
    days = sum(SLOT_DAYS)
    total = value * SLOT_DAYS[slot % len(SLOT_DAYS)] * BASE_SLOTS + carry.get(key, 0)
    quotient = abs(total) // days * (1 if total >= 0 else -1)
    carry[key] = total - quotient * days
    return quotient


def slot_cost(cost, slot):
    # SlotWeight.Ceiling: 돈을 낼 수 있는지 볼 때는 올림이에요
    days = sum(SLOT_DAYS)
    return -(-cost * SLOT_DAYS[slot % len(SLOT_DAYS)] * BASE_SLOTS // days)


def apply_weighed(s, eff, st, slot, carry, spec=None, choice=None):
    # 칸 하나의 효과를 먼저 적용해 보고 게이지마다 변화량을 칸 날수에 비례해 나눠 더해요 (EffectPlan.Weighed)
    before = dict(s)
    apply(s, eff, st)
    if choice is not None:
        add_specialty(s, spec, choice)
    for k in before:
        s[k] = before[k] + weigh(s[k] - before[k], slot, carry, k)


def high_school(s, st, tier, rng, scorer, forced, spec=None):
    money, cert = 0, 0
    carry = {}
    for slot in range(H['years'] * H['slots_per_year']):
        if SLOT_DAYS:
            money += weigh(H['allowance'][tier], slot, carry, 'money')
            for k, v in R.r['decay_per_slot'].items():
                s[k] += weigh(-v, slot, carry, k)
        else:
            money += H['allowance'][tier]
            for k, v in R.r['decay_per_slot'].items():
                s[k] -= v
        if forced:
            apply(s, R.r['hospital'], st)  # 입원 회복은 칸 날수로 나누지 않아요 (결정 402)
            forced = False
        else:
            opts = [rng.choices(pool(c), [o.get('weight', 1) for o in pool(c)])[0] for c in ('study', 'play', 'arts')]
            cost_of = (lambda o: slot_cost(o['cost'], slot)) if SLOT_DAYS else (lambda o: o['cost'])
            aff = [o for o in opts if cost_of(o) <= money] or [{'cat': 'play', 'cost': 0, 'eff': {'stamina': 15}}]
            if min(s[k] for k in SURV) < R.r['warning_threshold']:
                if SLOT_DAYS:
                    apply_weighed(s, R.r['forced_rest'], st, slot, carry)
                else:
                    apply(s, R.r['forced_rest'], st)
            else:
                o = pick(s, aff, scorer)
                if SLOT_DAYS:  # v5: 자격증도 칸 날수에 비례해 나누고 이월해요 (결정 390·397)
                    cert += weigh(o.get('certificate', 0), slot, carry, 'cert')
                else:
                    cert += o.get('certificate', 0)
                if SLOT_DAYS:
                    money += weigh(o.get('earn', 0) - o['cost'], slot, carry, 'money')
                    apply_weighed(s, o['eff'], st, slot, carry, spec, o)
                else:
                    money += o.get('earn', 0) - o['cost']
                    apply(s, o['eff'], st)
                    add_specialty(s, spec, o)
                st['tend'] += {'study': 1, 'play': -1}.get(o['cat'], 0)
                st['talent'] += o['cat'] == 'arts'
        for k in R.abil:
            s[k] = max(0, min(100, s[k]))
        for k in SURV:
            s[k] = min(100, s[k])
            if s[k] <= 0:
                s[k] = 0
                st['zeros'] += 1
                if st['zeros'] >= 2:
                    return None
                forced = True
    return cert


def area_ability(s, key):
    if key.startswith('best_of'):
        return max(s['language'], s['math_science'])
    return s[key]


def suneung(s, rng, track):
    c = H['suneung']
    keys = list(c['areas'].values())
    if V2:
        keys[3] = c['track_inquiry'][track]
    weights = c.get('track_weights', {}).get(track, [1] * len(keys))
    total = 0
    for key, w in zip(keys, weights):
        mini = rng.uniform(c['minigame_min'], c['minigame_max']) * 100
        total += w * round(c['minigame_weight'] * mini + c['ability_weight'] * area_ability(s, key))
    score = total / sum(weights)
    if V2 and track in H['practical']['tracks']:
        p = H['practical']
        practical = max(s[k] for k in p['abilities'])
        score = p['weight_suneung'] * score + p['weight_practical'] * practical
    return score


def grade_of(score, track=None):
    # v3: 예체능 전공 점수는 따로 등급 기준 (결정 108)
    grades = H['suneung']['grades']
    if 'arts_grades' in H and V2 and track in H['practical']['tracks']:
        grades = H['arts_grades']
    return next(g for g, cut in grades if score >= cut)


def run_target(target):
    track = H['tracks'][target] if V2 else None
    keys = suneung_keys(track)
    scores, tech70, certs, early, admitted, vocational_n = [], 0, 0, 0, 0, 0
    for tier in range(5):
        rng = random.Random('고교' + target + str(tier))
        for _ in range(N):
            passed, ended, s = proto.play(R, target, tier, rng)
            if ended:
                early += 1
                continue
            admitted += passed
            st = {'tend': s.pop('tend'), 'talent': s.pop('talent'), 'zeros': s.pop('zeros')}
            forced = s.pop('forced')
            vocational = passed and target == 'school_vocational_high'
            admission_tech = s['technical']
            scorer = make_scorer(['technical']) if vocational else make_scorer(keys, suneung_weights(track))
            cert = high_school(s, st, tier, rng, scorer, forced, specialty_of(target, passed))
            if cert is None:
                early += 1
            elif vocational:
                vocational_n += 1
                check = s['technical'] if H.get('vocational_preferred_at') == 'graduation' else admission_tech
                tech70 += check >= 70
                certs += cert
            else:
                scores.append(suneung(s, rng, track))
    return dict(track=track, scores=scores, tech70=tech70, certs=certs, early=early,
                admitted=admitted, vocational_n=vocational_n)


def clamp(rate):
    return max(H['interview']['min'], min(H['interview']['max'], rate))


def interview(company, uni, ability, career=0, cert=0, vocational=False, match=0, miss=0, coding=None, major=False,
              known=0, wrong=0):
    # 표시 합격률 = 기본 + 스펙 보정 (기획서 5-7). 최종 합격률 = 표시 + 답변 보정
    # match·miss는 성향 답, known·wrong은 지식 문제 맞음·틀림 (v4, 결정 253)
    c = H['interview']
    shown = c['base'][company] + c['university'][uni] + (c['vocational_preferred'] if vocational else 0)
    shown += round((ability - c['ability_center']) * c['ability_factor'])
    shown += min(career * c['career_per_year'], c['career_max']) + min(cert * c['certificate_each'], c['certificate_max'])
    if coding is not None:
        shown += round((coding - c['coding_center']) * c['coding_factor'])
    if major:
        shown += c['major_match']
    final = shown + match * c['answer_match'] + miss * c['answer_miss']
    final += known * c.get('knowledge_correct', 0) + wrong * c.get('knowledge_wrong', 0)
    return clamp(shown), clamp(final)


def university_rate(gap, correct, miss):
    # v4 대학 면접 (결정 254, 268). gap: below(아래 등급), same, above(한 등급 위), college(전문대)
    u, c = H['university_interview'], H['interview']
    base = u['college'] if gap == 'college' else u['base'][gap]
    final = base + correct * c['knowledge_correct'] + miss * c['knowledge_wrong']
    return clamp(base), clamp(final)


def describe(name, res, total):
    line = f'[{name} 목표] 입학 {round(res["admitted"]/total*100)}% / 조기 종료 {round(res["early"]/total*100,1)}%'
    scores = res['scores']
    if scores:
        n = len(scores)
        counts = {}
        for sc in scores:
            g = grade_of(sc, res['track'])
            counts[g] = counts.get(g, 0) + 1
        dist = ' '.join(f"{g} {round(counts.get(g,0)/n*100)}%" for g, _ in H['suneung']['grades'])
        label = f'수능({res["track"]})' if V2 else '수능'
        line += f' / {label} {n}명 평균 {sum(scores)/n:.1f}점: {dist}'
    if res['vocational_n']:
        when = '졸업' if H.get('vocational_preferred_at') == 'graduation' else '입학'
        line += (f' / 취업학교 {res["vocational_n"]}명: {when} 때 기술 70 이상(회사 우대)'
                 f' {round(res["tech70"]/res["vocational_n"]*100)}%, 졸업 때 자격증 평균 {res["certs"]/res["vocational_n"]:.1f}개')
    return line


def print_percentiles(results):
    if 'arts_grades' in H:
        print('  [수능만 본 학생: 과학고·외고 목표]')
        print_group(results, MID_TARGETS[:2])
        print('  [예체능 전공 점수: 예술고 목표]')
        print_group(results, MID_TARGETS[2:3])
        return
    print_group(results, MID_TARGETS[:3])


def print_group(results, targets):
    pooled = sorted(sc for t in targets for sc in results[t]['scores'])
    track = results[targets[0]]['track']
    n = len(pooled)
    for q in (5, 10, 30, 50, 70, 90, 95):
        print(f'  하위 {q}%: {pooled[min(n - 1, int(n * q / 100))]:.2f}점')
    counts = {}
    for sc in pooled:
        counts[grade_of(sc, track)] = counts.get(grade_of(sc, track), 0) + 1
    order = [g for g, _ in H['suneung']['grades']]
    b_or_better = sum(counts.get(g, 0) for g in order[:order.index('B') + 1])
    print(f'  합친 {n}명: B 이상 {b_or_better/n*100:.1f}%, S {counts.get("S", 0)/n*100:.1f}%')


def print_university_cases():
    print('대학 면접 합격률 (지원 등급, 문항 수 → 기본 %, 모두 맞음 %, 모두 틀림 %):')
    names = {'below': '아래 등급', 'same': '같은 등급', 'above': '한 등급 위'}
    for grade, n in H['university_interview']['questions'].items():
        for gap, name in names.items():
            base, best = university_rate(gap, n, 0)
            print(f'  {grade} {n}문항, {name} → {base}%, {best}%, {university_rate(gap, 0, n)[1]}%')
    n = H['university_interview']['questions']['E']
    base, best = university_rate('college', n, 0)
    print(f'  전문대 {n}문항 → {base}%, {best}%, {university_rate("college", 0, n)[1]}%')


def print_answer_cases():
    # v4: (회사, 대학, 능력치, 경력, 자격증, 취업학교 우대, 지식 맞음, 틀림, 성향 맞음, 틀림, 코딩 테스트, 전공 일치)
    head = '회사 등급, 대학, 능력치, 경력, 자격증, 취업학교 우대, 지식 맞음/틀림, 성향 맞음/틀림, 코딩 테스트, 전공 일치'
    print(f'면접 합격률 예 ({head} → 표시 %, 최종 %):')
    for case in H['interview_cases']:
        company, uni, ability, career, cert, voc, known, wrong, match, miss, coding, major = case
        shown, final = interview(company, uni, ability, career, cert, voc, match, miss, coding, major, known, wrong)
        print(f'  {tuple(case)} → 표시 {shown}%, 최종 {final}%')


def print_interview_cases():
    head = '회사 등급, 대학, 능력치, 경력, 자격증, 취업학교 우대, 답변 맞음/틀림'
    cases = [('S', 'S', 80, 0, 0, False, 3, 0), ('A', 'B', 70, 0, 0, False, 2, 1), ('C', 'C', 50, 0, 0, False, 2, 1),
             ('E', 'E', 30, 0, 0, False, 1, 2), ('D', 'none', 75, 0, 2, True, 2, 1), ('B', 'none', 75, 0, 3, True, 3, 0),
             ('S', 'A', 85, 5, 0, False, 4, 0), ('A', 'C', 70, 3, 1, False, 3, 1)]
    if V2:
        head += ', 코딩 테스트 점수, 전공 일치'
        cases = [c + (80, True) for c in cases[:4]] + [c + (None, False) for c in cases[4:6]] + \
                [cases[6] + (90, True), cases[7] + (50, False)]
    if 'arts_grades' in H:
        # v3: 일반고를 나와 바로 취업한 학생은 기술 능력치로 보정, 취업학교 우대는 없음 (결정 110)
        cases.append(('C', 'none', 60, 0, 0, False, 2, 1, None, False))
    print(f'면접 합격률 예 ({head} → 표시 %, 최종 %):')
    for case in cases:
        shown, final = interview(*case)
        print(f'  {case} → 표시 {shown}%, 최종 {final}%')


def main():
    total = 5 * N
    results = {t: run_target(t) for t in MID_TARGETS}
    for t in MID_TARGETS:
        print(describe(R.schools[t]['name'], results[t], total))
    if '--percentiles' in sys.argv:
        print('과학고·외고·예술고 목표 학생의 수능(예체능은 실기 포함) 점수 분포:')
        print_percentiles(results)
    m = H['military']
    pay = sum(p * m['months_per_rank'] for p in m['pay_per_rank'])
    print(f'병역 봉급 총액(게임 속 {m["months"]}개월): {pay}만 원, 체력 최대치 +{m["stamina_max_bonus"]}')
    if 'knowledge_correct' in H['interview']:
        print_answer_cases()
        print_university_cases()
    else:
        print_interview_cases()


main()
