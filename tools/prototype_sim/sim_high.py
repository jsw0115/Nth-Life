# MVP 수치 초안 고교~취업 시뮬레이터 (결정 64, 67, v2는 결정 87~94, 98, v3는 결정 108~111, 111은 계산 변화 없음,
# v4는 28차 결정 251, 253, 254, 258, 268, 269: 고교 특화 +1, 지식·성향 답변 보정, 대학 면접, 수능 경계 다시 맞춤)
# v5는 달력 개편(한 해 4칸, 칸 날수 122·62·122·59, 결정 387·390): 수치 파일에 slot_days가 있을 때만 칸마다 값(용돈·감소·
# 보기 효과·돈·강제 휴식)을 날수에 비례해 나눠요. 입원 회복은 나누지 않아요(결정 402). 계절학기는 대학이라 넣지 않아요.
# v6는 고객 게시판 6·15 (제안, 초안): draw_rule이 있으면 학교가 키우는 능력의 공부 카드를 더 자주 뽑고(boost), 해마다 첫 카드
# 칸에는 꼭 넣고(guarantee), 바로 앞에 보여 준 카드를 빼요(skip_last). 어느 규칙이든 카드 한 장에 난수 한 번이에요.
# --game은 지금 게임처럼 고1부터(능력치 10, data/prototype_high) 시작하는 모형으로 규칙 후보를 비교해요.
# 사용법: python3 -I sim_high.py params_high_draft_v6.json   (v1~v5: params_high_draft_v1.json ~ _v5.json)
#         기준 점수를 맞출 때: python3 -I sim_high.py params_high_draft_v3.json --percentiles
#         뽑기 규칙 후보 비교: python3 -I sim_high.py params_high_draft_v6.json --game [후보 번호 ...]
# 초1~중3은 data/prototype/ 게임 데이터와 tools/data_export/verify_prototype.py 규칙을 그대로 써요
# (sim.py와 결과가 같다고 확인한 규칙). sim.py와 params_draft_v2.json은 바꾸지 않아요.
# v1 파일에는 v2 키(tracks, practical 등)가, v2 파일에는 v3 키(track_weights, arts_grades)가, v3 파일에는
# v4 키(high_specialty, university_interview, knowledge_correct)가, v4 파일에는 v5 키(slot_days)가, v5 파일에는
# v6 키(draw_rule, game)가 없어서 예전 파일로 돌리면 예전 결과가 똑같이 나와요.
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
CATEGORIES = ('study', 'play', 'arts')
MID_TARGETS = ['school_science_high', 'school_foreign_language_high', 'school_arts_high', 'school_vocational_high']
N = 2000
V2 = 'tracks' in H
SLOT_DAYS = H.get('slot_days')  # v5: 한 해 칸 날수. 없으면 칸마다 값이 같아요 (v1~v4)
BASE_SLOTS = 3  # 한 해 합계를 맞추는 옛 칸 수 (Assets/_Project/Scripts/Life/SlotWeight.cs BaseSlots)


def pool(cat):
    return [c for c in H['choices'] if c['cat'] == cat]


def teaches(card, spec):
    # 학교가 키우는 능력(spec)을 바로 올리는 공부 카드인지. 대회 출전(top)은 넣지 않아요
    return card['cat'] == 'study' and any(card['eff'].get(k, 0) > 0 for k in spec)


def narrow(cards, spec, rule, first=False, can_pay=None, last=()):
    # v6: 뽑을 후보와 가중치. 차례는 보장 → 지난 카드 빼기 → 가중치예요. 규칙이 없으면 후보와 가중치가 그대로예요
    rule = rule or {}
    mine = [c for c in cards if teaches(c, spec)]
    if rule.get('guarantee') and first and mine:
        cards = [c for c in mine if can_pay is None or can_pay(c)] or mine
    if rule.get('skip_last'):
        cards = [c for c in cards if c['name'] not in last] or cards
    boost = rule.get('boost', 1)
    return cards, [c.get('weight', 1) * (boost if boost != 1 and teaches(c, spec) else 1) for c in cards]


def draw(rng, cards, *args, **kwargs):
    return rng.choices(*narrow(cards, *args, **kwargs))[0]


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
    money, cert, last = 0, 0, ()
    carry, rule = {}, H.get('draw_rule')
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
            cost_of = (lambda o: slot_cost(o['cost'], slot)) if SLOT_DAYS else (lambda o: o['cost'])
            first = slot % H['slots_per_year'] == 0
            opts = [draw(rng, pool(c), [spec] if spec else [], rule, first, lambda o: cost_of(o) <= money, last)
                    for c in CATEGORIES]
            last = [o['name'] for o in opts]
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


# --- v6 --game: 지금 게임의 고교 3년 (Assets/_Project/Scripts/Life의 SchoolLifeSession·TownLoop·ChoiceSystem과 같은 규칙) ---
# 말풍선·학교 사건을 모두 놓친 학생이에요 (설계 24장 E-07).
MONEY_UNIT = 100  # SlotWeight.MoneyUnit (원)
PLACES = ('school', 'home_study', 'academy', 'playground', 'home', 'outing')


def place_of(cid, cat):
    # Places.Of와 같아요 (고교 보기만)
    if cat == 'outing':
        return 'outing'
    if 'rest_at_home' in cid:
        return 'home'
    if cat == 'study':
        home = 'workbook' in cid or 'certificate' in cid
        return 'school' if 'reading' in cid else 'home_study' if home else 'academy'
    return 'academy' if cat == 'arts' and 'exercise' not in cid else 'playground'


def game_cards(rules, override):
    # 게임 데이터의 고교 보기 + 놀러가기(Outings.cs)를 이 파일의 카드 모양으로 바꿔 계열과 장소마다 묶어요.
    # override는 카드 값 제안을 견줄 때 써요
    cards = []
    for c in rules.choices:
        if c['stage'] == 'high':
            eff = override.get(c['id'], c['effects'])
            cards.append({'name': c['title'], 'cat': c['category'], 'eff': eff, 'cost': c['cost']['money'],
                          'weight': c['weight'], 'tend': {'diligent': 1, 'free': -1}.get(c['tendency'], 0),
                          'place': place_of(c['id'], c['category'])})
    for name, cost, mental in H['game']['outings']:
        cards.append({'name': name, 'cat': 'outing', 'eff': {'mental': mental}, 'cost': cost, 'weight': 1,
                      'tend': -1, 'place': 'outing'})
    return {key: [c for c in cards if key in (c['cat'], c['place'])] for key in CATEGORIES + PLACES}


def weigh_money(value, slot, carry):
    # SlotWeight.ApplyMoney: 100원 단위로 자르고 버린 몫은 다음 칸으로
    unit = sum(SLOT_DAYS) * MONEY_UNIT
    total = value * SLOT_DAYS[slot % 4] * BASE_SLOTS + carry.get('money', 0)
    quotient = abs(total) // unit * (1 if total >= 0 else -1)
    carry['money'] = total - quotient * unit
    return quotient * MONEY_UNIT


def game_cost(card, slot):
    # SlotWeight.CeilingMoney
    return -(-card['cost'] * SLOT_DAYS[slot % 4] * BASE_SLOTS // (sum(SLOT_DAYS) * MONEY_UNIT)) * MONEY_UNIT


class Student:
    # mode: cards = 12칸 모두 카드(등급 컷을 맞춘 SuneungDistributionReport와 같음), stay = 카드 뒤 장소를 안 바꿈,
    #       seek = 장소 칸마다 집중하는 능력이 가장 많이 오를 곳을 고름
    def __init__(self, rules, cards, school, tier, focus, mode, rule, rng):
        self.R, self.cards, self.focus, self.mode, self.rule, self.rng = rules, cards, focus, mode, rule, rng
        self.growth = rules.schools[school]['growth']
        self.spec = school_spec(rules.schools[school])
        self.s = {a: rules.r['start_ability'] for a in rules.abil}
        self.s.update({k: rules.r['start_survival'] for k in SURV})
        self.st = {'tend': 0, 'talent': 0}
        self.money = rules.r['start_money_by_tier'][tier] - rules.schools[school]['tuition']
        self.allowance = rules.r['allowance_per_slot'][tier]
        self.carry, self.grown, self.last, self.place = {}, {}, (), 'home'
        self.zeros, self.hospital, self.card_year, self.learned = 0, False, -1, 0

    def run(self):
        for slot in range(self.R.r['years'] * 4):
            self.money += weigh_money(self.allowance, slot, self.carry)
            for k, v in self.R.r['decay_per_slot'].items():
                self.s[k] += weigh(-v, slot, self.carry, k)
            if self.hospital:
                self.R.apply(self.s, self.R.r['hospital'], self.st)
                self.hospital = False
            else:
                self.act(slot)
            if not self.close():
                return False
        return True

    def act(self, slot):
        year, warn = slot // 4, min(self.s[k] for k in SURV) < self.R.r['warning_threshold']
        first = year != self.card_year
        self.card_year = year
        if not first and self.mode != 'cards':
            for _ in CATEGORIES:
                self.rng.random()  # 장소 칸에서도 게임은 보이지 않는 카드 3장을 뽑아요 (SchoolLifeSession.DrawSlot)
            card = None if warn else self.pick_place(slot)
        else:
            card = self.pick_card(slot, first, warn)
        if card is None:
            self.place = 'home'
            self.gain(self.R.r['forced_rest'], slot)
        else:
            self.take(card, slot)

    def pick_card(self, slot, first, warn):
        pays = lambda c: game_cost(c, slot) <= self.money
        opts = [draw(self.rng, self.cards[cat], self.spec, self.rule, first, pays, self.last) for cat in CATEGORIES]
        self.last = [o['name'] for o in opts]
        score = lambda c: c['eff'].get(self.focus, 0)
        aff = [o for o in opts if pays(o)] or [FALLBACK]
        best = max(aff, key=score)
        if self.mode == 'cards':
            return best  # 컷 시험은 강제 휴식 없이 집중하는 능력만 보고 골라요
        if score(best) == 0:
            best = max(aff, key=lambda c: sum(c['eff'].get(k, 0) for k in SURV))
        self.place = 'home' if best['place'] == 'school' and slot % 2 else best['place']
        return None if warn else best

    def pick_place(self, slot):
        closed = lambda p: p == 'school' and slot % 2 == 1  # 방학 칸(1·3)은 학교가 쉬어요
        pools = {p: [c for c in self.cards[p] if game_cost(c, slot) <= self.money] for p in PLACES if not closed(p)}
        pools = {p: cards for p, cards in pools.items() if cards}
        if self.mode == 'seek':
            self.place = max(pools, key=lambda p: self.expected(pools[p]))
        elif closed(self.place):
            self.place = 'home'
        cards = pools.get(self.place)
        return draw(self.rng, cards, self.spec, self.weights_only()) if cards else FALLBACK

    def weights_only(self):
        # 장소 칸에는 보장과 지난 카드 빼기를 쓰지 않아요 (장소마다 카드가 1~10장뿐이에요)
        return {'boost': (self.rule or {}).get('boost', 1)}

    def expected(self, cards):
        _, weights = narrow(cards, self.spec, self.weights_only())
        return sum(w * c['eff'].get(self.focus, 0) for c, w in zip(cards, weights)) / sum(weights)

    def gain(self, eff, slot):
        before = dict(self.s)
        self.R.apply(self.s, eff, self.st)
        for k in before:
            self.s[k] = before[k] + weigh(self.s[k] - before[k], slot, self.carry, k)
        return before

    def take(self, card, slot):
        self.learned += card['eff'].get(self.focus, 0) > 0
        before = self.gain(card['eff'], slot)
        self.money += weigh_money(-card['cost'], slot, self.carry)
        for a in self.growth['abilities']:  # SchoolGrowth: 오른 만큼 x 상승률 x 학년, 소수는 모아 둬요
            up = self.s[a] - before[a]
            if up > 0:
                total = self.grown.get(a, 0.0) + up * self.growth['rate'] * (slot // 4 + 1)
                self.grown[a] = total - int(total)
                self.s[a] += int(total)
        self.st['tend'] += card['tend']
        self.st['talent'] += card['cat'] == 'arts'

    def close(self):
        for a in self.R.abil:
            self.s[a] = max(0, min(100, self.s[a]))
        for k in SURV:
            self.s[k] = min(100, self.s[k])
            if self.s[k] <= 0:
                self.s[k] = 0
                self.zeros += 1
                self.hospital = True
        return self.zeros < self.R.r['zero_limit']

    def score(self, track, play):
        # SuneungSystem.AreaScore·Grade·ArtsScore. 네 영역을 같은 놀이 점수(play)로 직접 푼 학생이에요
        c = H['suneung']
        keys = ['language', 'math_science', 'language', c['track_inquiry'][track]]
        weights = c['track_weights'][track]
        total = sum(w * ((play + self.s[k] + 1) // 2) for k, w in zip(keys, weights)) / sum(weights)
        return (total + max(self.s['art'], self.s['sports'])) / 2 if track == 'arts' else total


FOCUS_NAMES = {'math_science': '수리·과학', 'language': '언어', 'technical': '기술', 'art': '미술'}
FALLBACK = {'name': '집에서 쉬기', 'cat': 'play', 'eff': {'stamina': 15}, 'cost': 0, 'tend': -1, 'place': 'home'}


def never_shown(cards, wanted, rule, spec, years=3):
    # 카드 칸(한 해 한 번)에 wanted를 올리는 공부 카드가 3년 내내 안 뜰 확률. 지난 카드만 기억하면 돼서 정확히 셈해요 (돈은 안 봄)
    study = cards['study']
    paths = {None: 1.0}
    for _ in range(years):
        after = {}
        for last, p in paths.items():
            options, weights = narrow(study, spec, rule, True, None, [last])
            for c, w in zip(options, weights):
                if not teaches(c, wanted):
                    after[c['name']] = after.get(c['name'], 0) + p * w / sum(weights)
        paths = after
    return sum(paths.values())


def run_game(rules, cards, school, tiers, focus, track, mode, rule, count):
    # 규칙이 달라도 같은 학생은 같은 난수와 같은 놀이 실력을 써요
    low, high = H['game']['skill']
    students, scores = [], []
    for tier in tiers:
        for i in range(count):
            rng = random.Random(f'{school}{tier}{i}')
            play = rng.randint(low, high)
            student = Student(rules, cards, school, tier, focus, mode, rule, rng)
            if student.run():
                students.append(student)
                scores.append(student.score(track, play))
    return students, scores


def grade_shares(scores, track):
    cuts = H['game']['arts_cuts' if track == 'arts' else 'cuts']
    ranks = [next((i for i, cut in enumerate(cuts) if sc >= cut), len(cuts)) for sc in scores]
    return [100 * ranks.count(i) / len(ranks) for i in range(len(cuts) + 1)]


def game_line(shares, scores):
    grades = ' '.join(f'{g} {v:.0f}%' for g, v in zip('SABCDE', shares))
    return f'평균 {sum(scores)/len(scores):.1f}점, B 이상 {sum(shares[:3]):.0f}%, {grades}'


def print_cut_check(rules, cards, rule):
    # SuneungDistributionReport와 같은 학생: 형편 5단계, 학교 3곳 x 집중 3가지, 12칸 모두 카드
    for label, picks in (('수능', [('math_science', 'science'), ('language', 'humanities')]), ('예체능', [('art', 'arts')])):
        scores = []
        for school in H['game']['cut_schools']:
            for focus, track in picks:
                scores += run_game(rules, cards, school, [4], focus, track, 'cards', rule, H['game']['cut_students'])[1]
        shares = grade_shares(scores, track)
        ranked = sorted(scores)
        s, b = ranked[int(len(ranked) * 0.95)], ranked[int(len(ranked) * 0.30)]
        print(f'  컷 시험 방식(12칸 모두 카드) {label} {len(scores)}명: {game_line(shares, scores)}'
              f' / 결정 87 목표에 맞는 컷 S {s:.1f} A {(s + b) / 2:.1f} B {b:.1f}')


def school_spec(info):
    # 규칙을 쓰는 능력. 넷 이상을 키우는 학교(일반고·영재고)는 공부 카드가 거의 다 해당해서 규칙을 쓰지 않아요
    abilities = info['growth']['abilities']
    return abilities if len(abilities) <= 2 else []


def print_school(rules, cards, school, focus, track, rule):
    info = rules.schools[school]
    tiers = [t for t, money in enumerate(rules.r['start_money_by_tier']) if money >= info['tuition']]
    never = f'가 3년 내내 안 뜰 확률 {never_shown(cards, [focus], rule, school_spec(info)):.1%}'
    in_study = any(teaches(c, [focus]) for c in cards['study'])  # 미술은 공부가 아니라 예체능 카드로만 올라요
    print(f'  {info["name"]}: {FOCUS_NAMES[focus]} 공부 카드{never if in_study else "는 없음 (예체능 카드로 배움)"}')
    for mode, name in (('seek', '장소를 골라 다님'), ('stay', '장소를 안 바꿈')):
        students, scores = run_game(rules, cards, school, tiers, focus, track, mode, rule, H['game']['students'])
        missed = sum(st.learned == 0 for st in students) / len(students)
        tech = sum(st.s['technical'] >= 70 for st in students) / len(students)
        result = f'기술 70 이상 {tech:.0%}' if focus == 'technical' else game_line(grade_shares(scores, track), scores)
        print(f'    {name} {len(students)}명: 한 번도 못 배움 {missed:.1%}, {result}')


def print_game(picked):
    # picked는 game.rules의 번호(0부터). 없으면 모두 돌려요
    rules = proto.Rules(os.path.join(HERE, '..', '..', 'data', 'prototype_high'))
    # 과학고 공부 카드 가중치 13 가운데 수리·과학 4 (게시판 15의 손 계산 약 33%)
    assert abs(never_shown(game_cards(rules, {}), ['math_science'], None, []) - (9 / 13) ** 3) < 1e-9
    cuts = H['game']['cuts']
    for number, (label, rule) in enumerate(H['game']['rules']):
        if picked and number not in picked:
            continue
        H['game']['cuts'] = (rule or {}).get('cuts', cuts)
        cards = game_cards(rules, (rule or {}).get('eff', {}))
        print(f'[{number}. {label}]')
        print_cut_check(rules, cards, rule)
        for school, focus, track in H['game']['schools']:
            print_school(rules, cards, school, focus, track, rule)


def main():
    if '--game' in sys.argv:
        print_game([int(a) for a in sys.argv[sys.argv.index('--game') + 1:]])
        return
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
