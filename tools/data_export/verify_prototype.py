# 게임 데이터 형식(data/prototype/*.json)으로 sim.py와 같은 규칙·같은 시드를 돌려서
# sim.py 출력과 한 글자도 다르지 않은지 확인해요.
# 사용법: python3 -I verify_prototype.py <데이터 폴더> <sim.py> <params 파일>
# 예: python3 -I verify_prototype.py ../../data/prototype ../prototype_sim/sim.py ../prototype_sim/params_draft_v2.json
# 이 파일의 진행 순서는 docs/게임_흐름.md 4장 "한 칸 처리 순서"와 같아요.
import json
import os
import random
import subprocess
import sys

SCHOOL_ORDER = ['school_science_high', 'school_foreign_language_high',
                'school_arts_high', 'school_vocational_high']


def load(folder, name):
    with open(os.path.join(folder, name), encoding='utf-8') as f:
        return json.load(f)


class Rules:
    def __init__(self, folder):
        self.r = load(folder, 'prototype_rules.json')
        self.choices = load(folder, 'choices.json')['choices']
        self.schools = {s['id']: s for s in load(folder, 'schools.json')['schools']}
        self.abil = self.r['ability_order']

    def pool(self, cat, stage):
        return [c for c in self.choices if c['category'] == cat and c['stage'] == stage]

    def highest(self, s):
        return max(self.abil, key=lambda a: s[a])

    def mult(self, k, v, st):
        r, m = self.r, 1.0
        th = r['tendency_threshold']
        if k in self.abil and v > 0:
            if st['tend'] >= th and k in r['diligent_abilities']:
                m *= r['diligent_ability_multiplier']
            if st['tend'] <= -th:
                m *= r['free_ability_multiplier']
            if st['talent'] >= r['talent_threshold'] and k in r['talent_abilities']:
                m *= r['talent_ability_multiplier']
        if k == 'mental':
            if v < 0 and st['tend'] >= th:
                m *= r['diligent_mental_loss_multiplier']
            if v > 0 and st['tend'] <= -th:
                m *= r['free_mental_gain_multiplier']
        return m

    def apply(self, s, eff, st):
        for k, v in eff.items():
            if k == 'highest_ability':
                k = self.highest(s)
            s[k] += round(v * self.mult(k, v, st))


def pick_for_target(R, s, aff, target_key):
    def score(o):
        e = o['effects']
        top = e.get('highest_ability', 0) if R.highest(s) == target_key else 0
        return top + e.get(target_key, 0)
    pick = max(aff, key=score)
    if score(pick) == 0:
        pick = max(aff, key=lambda o: sum(o['effects'].get(k, 0) for k in ('stamina', 'mental', 'health')))
    return pick


def play(R, target, tier, rng):
    r = R.r
    surv = ['stamina', 'mental', 'health']
    s = {a: r['start_ability'] for a in R.abil}
    s.update({k: r['start_survival'] for k in surv})
    st = {'tend': 0, 'talent': 0}
    money, zeros, forced = r['start_money'], 0, False
    elem_slots = r['elementary_years'] * r['slots_per_year']
    target_key = next(iter(R.schools[target]['requires']))
    for slot in range(r['years'] * r['slots_per_year']):
        stage = 'elementary' if slot < elem_slots else 'middle'
        money += r['allowance_per_slot'][tier]
        for k, v in r['decay_per_slot'].items():
            s[k] -= v
        if forced:
            R.apply(s, r['hospital'], st)
            forced = False
        else:
            opts = []
            for cat in ('study', 'play', 'arts'):
                p = R.pool(cat, stage)
                opts.append(rng.choices(p, [c['weight'] for c in p])[0])
            aff = [o for o in opts if o['cost']['money'] <= money]
            if not aff:
                fb = r['fallback_choice']
                aff = [{'category': fb['category'], 'cost': {'money': 0}, 'effects': fb['effects']}]
            low = min(surv, key=lambda k: s[k])
            if s[low] < r['warning_threshold']:
                R.apply(s, r['forced_rest'], st)
            else:
                pick = pick_for_target(R, s, aff, target_key)
                money -= pick['cost']['money']
                R.apply(s, pick['effects'], st)
                if stage == r['tendency_stage']:
                    if pick['category'] == 'study':
                        st['tend'] += 1
                    elif pick['category'] == 'play':
                        st['tend'] -= 1
                if pick['category'] == r['talent_category']:
                    st['talent'] += 1
        for k in R.abil:
            s[k] = max(r['gauge_min'], min(r['gauge_max'], s[k]))
        for k in surv:
            s[k] = min(r['gauge_max'], s[k])
            if s[k] <= 0:
                zeros += 1
                s[k] = 0
                if zeros >= r['zero_limit']:
                    return False, True, dict(s, zeros=zeros, **st)
                forced = True
    return s[target_key] >= R.schools[target]['requires'][target_key], False, dict(s, zeros=zeros, **st)


def run(R, n=4000):
    lines = []
    for t in SCHOOL_ORDER:
        name = R.schools[t]['name']
        row = []
        for tier in range(5):
            rng = random.Random(name + str(tier))
            ok = end = 0
            for _ in range(n):
                passed, early, _ = play(R, t, tier, rng)
                ok += passed
                end += early
            row.append(f'형편{tier+1} {round(ok/n*100)}%' + (f'(조기종료 {round(end/n*100,1)}%)' if end else ''))
        lines.append(f'{name}: ' + ' / '.join(row))
    return '\n'.join(lines)


def main():
    if len(sys.argv) != 4:
        sys.exit('사용법: python3 -I verify_prototype.py <데이터 폴더> <sim.py> <params 파일>')
    ours = run(Rules(sys.argv[1]))
    sim = subprocess.run([sys.executable, '-I', sys.argv[2], sys.argv[3]],
                         capture_output=True, text=True, check=True).stdout.strip()
    print(ours)
    if ours == sim:
        print('일치: 게임 데이터 형식으로 돌린 결과가 sim.py 결과와 같아요.')
    else:
        print('불일치: sim.py 결과는 아래와 같아요.\n' + sim)
        sys.exit(1)


if __name__ == '__main__':
    main()
