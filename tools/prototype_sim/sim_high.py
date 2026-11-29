# MVP 수치 초안 고교~취업 시뮬레이터 (결정 64, 67)
# 사용법: python3 -I sim_high.py params_high_draft_v1.json
# 초1~중3은 data/prototype/ 게임 데이터와 tools/data_export/verify_prototype.py 규칙을 그대로 써요
# (sim.py와 결과가 같다고 확인한 규칙). sim.py와 params_draft_v2.json은 바꾸지 않아요.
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


def pool(cat):
    return [c for c in H['choices'] if c['cat'] == cat]


def apply(s, eff, st):
    R.apply(s, {('highest_ability' if k == 'top' else k): v for k, v in eff.items()}, st)


def score_suneung(s, o):
    e = o['eff']
    top = e.get('top', 0) if R.highest(s) in ('language', 'math_science') else 0
    return top + e.get('language', 0) + e.get('math_science', 0)


def score_vocational(s, o):
    e = o['eff']
    top = e.get('top', 0) if R.highest(s) == 'technical' else 0
    return top + e.get('technical', 0)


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


def suneung(s, rng):
    c = H['suneung']
    total = 0
    for key in c['areas'].values():
        ability = max(s['language'], s['math_science']) if key.startswith('best_of') else s[key]
        mini = rng.uniform(c['minigame_min'], c['minigame_max']) * 100
        total += round(c['minigame_weight'] * mini + c['ability_weight'] * ability)
    score = total / len(c['areas'])
    return next(g for g, cut in c['grades'] if score >= cut), score


def run_target(target):
    grades, tech70, certs, early, admitted, scores = {}, 0, 0, 0, 0, []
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
            cert = high_school(s, st, tier, rng, score_vocational if vocational else score_suneung, forced)
            if cert is None:
                early += 1
            elif vocational:
                tech70 += admission_tech >= 70
                certs += cert
            else:
                g, sc = suneung(s, rng)
                grades[g] = grades.get(g, 0) + 1
                scores.append(sc)
    return grades, tech70, certs, early, admitted, scores


def clamp(rate):
    return max(H['interview']['min'], min(H['interview']['max'], rate))


def interview(company, uni, ability, career=0, cert=0, vocational=False, match=0, miss=0):
    # 표시 합격률 = 기본 + 스펙 보정 (기획서 5-7). 최종 합격률 = 표시 + 답변 보정
    c = H['interview']
    shown = c['base'][company] + c['university'][uni] + (c['vocational_preferred'] if vocational else 0)
    shown += round((ability - c['ability_center']) * c['ability_factor'])
    shown += min(career * c['career_per_year'], c['career_max']) + min(cert * c['certificate_each'], c['certificate_max'])
    final = shown + match * c['answer_match'] + miss * c['answer_miss']
    return clamp(shown), clamp(final)


def main():
    total = 5 * N
    for t in MID_TARGETS:
        grades, tech70, certs, early, admitted, scores = run_target(t)
        name = R.schools[t]['name']
        line = f'[{name} 목표] 입학 {round(admitted/total*100)}% / 조기 종료 {round(early/total*100,1)}%'
        if grades:
            n = sum(grades.values())
            dist = ' '.join(f"{g} {round(grades.get(g,0)/n*100)}%" for g, _ in H['suneung']['grades'])
            line += f' / 수능 {n}명 평균 {sum(scores)/n:.1f}점: {dist}'
        vocational_n = total - early - sum(grades.values())
        if vocational_n:
            line += (f' / 취업학교 {vocational_n}명: 입학 때 기술 70 이상(회사 우대) {round(tech70/vocational_n*100)}%,'
                     f' 졸업 때 자격증 평균 {certs/vocational_n:.1f}개')
        print(line)
    m = H['military']
    pay = sum(p * m['months_per_rank'] for p in m['pay_per_rank'])
    print(f'병역 봉급 총액(게임 속 {m["months"]}개월): {pay}만 원, 체력 최대치 +{m["stamina_max_bonus"]}')
    print('면접 합격률 예 (회사 등급, 대학, 능력치, 경력, 자격증, 취업학교 우대, 답변 맞음/틀림 → 표시 %, 최종 %):')
    cases = [('S', 'S', 80, 0, 0, False, 3, 0), ('A', 'B', 70, 0, 0, False, 2, 1), ('C', 'C', 50, 0, 0, False, 2, 1),
             ('E', 'E', 30, 0, 0, False, 1, 2), ('D', 'none', 75, 0, 2, True, 2, 1), ('B', 'none', 75, 0, 3, True, 3, 0),
             ('S', 'A', 85, 5, 0, False, 4, 0), ('A', 'C', 70, 3, 1, False, 3, 1)]
    for case in cases:
        shown, final = interview(*case)
        print(f'  {case} → 표시 {shown}%, 최종 {final}%')


main()
