# MVP 수치 초안 고교~취업 시뮬레이터 (결정 64, 67, v2는 결정 87~94, 98, v3는 결정 108~111, 111은 계산 변화 없음)
# 사용법: python3 -I sim_high.py params_high_draft_v3.json   (v1·v2: params_high_draft_v1.json, _v2.json)
#         기준 점수를 맞출 때: python3 -I sim_high.py params_high_draft_v3.json --percentiles
# 초1~중3은 data/prototype/ 게임 데이터와 tools/data_export/verify_prototype.py 규칙을 그대로 써요
# (sim.py와 결과가 같다고 확인한 규칙). sim.py와 params_draft_v2.json은 바꾸지 않아요.
# v1 파일에는 v2 키(tracks, practical 등)가, v2 파일에는 v3 키(track_weights, arts_grades)가 없어서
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


def high_school(s, st, tier, rng, scorer, forced):
    money, cert = 0, 0
    for _ in range(H['years'] * H['slots_per_year']):
        money += H['allowance'][tier]
        for k, v in R.r['decay_per_slot'].items():
            s[k] -= v
        if forced:
            apply(s, R.r['hospital'], st)
            forced = False
        else:
            opts = [rng.choices(pool(c), [o.get('weight', 1) for o in pool(c)])[0] for c in ('study', 'play', 'arts')]
            aff = [o for o in opts if o['cost'] <= money] or [{'cat': 'play', 'cost': 0, 'eff': {'stamina': 15}}]
            if min(s[k] for k in SURV) < R.r['warning_threshold']:
                apply(s, R.r['forced_rest'], st)
            else:
                o = pick(s, aff, scorer)
                money += o.get('earn', 0) - o['cost']
                cert += o.get('certificate', 0)
                apply(s, o['eff'], st)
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
            cert = high_school(s, st, tier, rng, scorer, forced)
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


def interview(company, uni, ability, career=0, cert=0, vocational=False, match=0, miss=0, coding=None, major=False):
    # 표시 합격률 = 기본 + 스펙 보정 (기획서 5-7). 최종 합격률 = 표시 + 답변 보정
    c = H['interview']
    shown = c['base'][company] + c['university'][uni] + (c['vocational_preferred'] if vocational else 0)
    shown += round((ability - c['ability_center']) * c['ability_factor'])
    shown += min(career * c['career_per_year'], c['career_max']) + min(cert * c['certificate_each'], c['certificate_max'])
    if coding is not None:
        shown += round((coding - c['coding_center']) * c['coding_factor'])
    if major:
        shown += c['major_match']
    final = shown + match * c['answer_match'] + miss * c['answer_miss']
    return clamp(shown), clamp(final)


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
    print_interview_cases()


main()
