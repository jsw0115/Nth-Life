# 문제 은행 v2 JSON의 정답을 문제 글만 보고 다시 계산하고, 해설과 보기를 검사해요 (고객 게시판 9·51).
# 사용법: cd tools/content_gen && python3 -I verify_quiz_bank.py ../../data/quiz_bank/v2 ../../data/quiz_bank/v1
# make_exam_v2.py를 가져다 쓰지 않아요. 같은 식을 두 번 쓰면 틀려도 함께 틀리기 때문이에요.
# 계산할 수 있는 시험 문항은 모두 계산해요. 면접은 계산할 수 있는 문항만 하고, 나머지는 사람이 읽어야 해요.
import ast
import io
import itertools
import json
import math
import os
import re
import sqlite3
import sys
import unicodedata
from collections import Counter, defaultdict
from contextlib import redirect_stdout
from fractions import Fraction as F

MAX_SHARE = 0.4        # 정답이 가장 긴 보기이거나 같은 순위의 수인 문항의 최대 비율
MAX_BLIND = 0.1        # 문제를 안 읽고 고르는 방법이 찍기(0.2)와 벌어져도 되는 폭. 너무 낮아도 그쪽을 피해 고르면 돼요
MIN_RANKED = 20        # 수를 고르는 문항이 이보다 적은 묶음은 순위가 우연히 몰릴 수 있어 안 봐요
MAX_TEXT = 251         # 지금 화면에 맞는 가장 긴 문제 글자 수 (JI-DEV-H-09, ScreenFitTests)
MAX_LINES = 14
MAX_CODE_WIDTH = 34    # v1에서 가장 넓은 코드 줄 (eq_d_h04). 한글은 두 칸으로 세요
MAX_OPTION = 26        # ScreenFitTests.LongestQuiz의 보기 글자 수
EXAM_QUESTIONS = 10    # 한 시험의 문항 수 (HiringRules.CodingQuestions)
RECENT_EXAMS = 2       # 최근에 낸 문제로 빼는 시험 수 (문제 id 20개)
WEEK = '월화수목금토일'


# ---- 코드 실행 ----

def split_code(text):
    parts = text.split('```\n')
    return parts[0].strip(), parts[1].rstrip('\n`') if len(parts) > 1 else ''


def execute(code):
    env, out = {}, io.StringIO()
    with redirect_stdout(out):
        exec(code, env)  # 우리 문제 은행에 적힌 코드만 실행해요
    return env, out.getvalue().splitlines()


def shown(value):
    return f'"{value}"' if isinstance(value, str) else str(value)


def only(found):
    found = list(found)
    return found[0] if len(found) == 1 else f'맞는 보기가 {len(found)}개: {found}'


def works(code, name, target):
    try:
        return str(execute(code)[0][name]) == target
    except Exception:
        return False


def first_error(lines):
    env = {}
    for i, line in enumerate(lines, 1):
        try:
            exec(line, env)
        except Exception:
            return f'{i}번째 줄'
    return '오류가 없음'


def query(tables, sql):
    db = sqlite3.connect(':memory:')
    for name, (columns, rows) in tables.items():
        db.execute(f'CREATE TABLE {name} ({", ".join(columns)})')
        db.executemany(f'INSERT INTO {name} VALUES ({", ".join("?" * len(columns))})', rows)
    return db.execute(sql).fetchall()


def table_query(code):
    rows = [line.split(' | ') for line in code.splitlines() if ' | ' in line]
    sql = '\n'.join(line for line in code.splitlines() if ' | ' not in line)
    body = [[int(c) if c.isdigit() else c for c in row] for row in rows[1:]]
    return only(r[0] for r in query({re.search(r'FROM (\w+)', sql)[1]: (rows[0], body)}, sql))


def group_query(ask, code):
    teams = re.search(r'팀 값은 (.*?)예요', ask)[1].split(', ')
    return len(query({'member': (['팀'], [[t] for t in teams])}, code))


def solve_python(q):
    # 문제의 묻는 말을 보고 푸는 방법을 골라요. 풀 수 없으면 None
    (ask, code), options = split_code(q['text']), q['options']
    value = re.search(r'실행한 뒤 `(\w+)`의 값은', ask)
    if value:
        return shown(execute(code)[0][value[1]])
    if '화면에 나오는 것은' in ask:
        return '\n'.join(execute(code)[1])
    if '화면에 나오는 순서는' in ask:
        return ' → '.join(execute(code)[1])
    if '화면에 안 나오는 말은' in ask:
        return only(o for o in options if o in code and o not in execute(code)[1])
    if '오류가 나는 줄' in ask:
        return first_error(code.splitlines())
    if '몇 배가' in ask:
        ran = [execute(code.replace('n = 10', f'n = {n}'))[0]['c'] for n in (10, 20)]
        return F(ran[1], ran[0])
    return solve_expression(ask, code, options)


def solve_expression(ask, code, options):
    truth = re.search(r'실행한 뒤 (참|거짓)\(', ask)
    if truth:
        env = execute(code)[0]
        return only(o for o in options if eval(o, env) is (truth[1] == '참'))
    blank = re.match(r'결과 `(\w)`가 (\d+)[이가] 되려면 빈칸', ask)
    if blank:
        return only(o for o in options if works(code.replace('___', o), blank[1], blank[2]))
    if 'SQL로 고르면' in ask:
        return table_query(code)
    return group_query(ask, code) if 'SQL의 결과는 몇 줄' in ask else None


# ---- 회사원 시험: 틀마다 문제에 나온 수로 다시 계산해요 ----

def numbers(text):
    return [F(n.replace(',', '')) for n in re.findall(r'\d{1,3}(?:,\d{3})+|\d+(?:\.\d+)?', text)]


def tenth(x):
    return F(math.floor(x * 10 + F(1, 2)), 10)


def clock(minutes):
    return f'{minutes // 60}시' + (f' {minutes % 60}분' if minutes % 60 else '')


def span(minutes):
    return f'{minutes // 60}시간 {minutes % 60}분'


def least(test):
    return next(n for n in itertools.count(1) if test(n))


def walk_days(day, k, days):
    # 달력을 하루씩 넘겨요. days는 세는 요일이에요
    at, left = WEEK.index(day), k
    while left:
        at = (at + 1) % 7
        left -= WEEK[at] in days
    return f'{WEEK[at]}요일'


def listed(text, pattern):
    return [(name, int(v.replace(',', ''))) for name, v in re.findall(pattern, text)]


def cheaper(options):
    # {이름: 값}에서 싼 쪽과 차이를 보기 글자로 만들어요
    (low, a), (_, b) = sorted(options.items(), key=lambda o: o[1])
    return f'{low} {int(b - a):,}원 싸요'


def branch(text):
    gap, half, hour = re.search(r'(\d+)시간 .*본사가 (오전|오후) (\d+)시', text).groups()
    at = int(hour) % 12 + (12 if half == '오후' else 0) + (int(gap) if '빨라요' in text else -int(gap))
    return f'{"오후" if at % 24 >= 12 else "오전"} {(at - 1) % 12 + 1}시'


def mix(n):
    change_rate = (n[0] * n[2] - n[1] * n[3]) / 100
    return f'{abs(change_rate)}% {"늘어요" if change_rate > 0 else "줄어요"}'


OFFICE = {
    'o_e_profit': lambda n, t: n[0] - n[1],
    'o_e_meeting_end': lambda n, t: clock(int(n[0]) * 60 + int(n[1])),
    'o_e_discount': lambda n, t: n[0] * (1 - n[1] / 100),
    'o_e_split_bill': lambda n, t: n[0] / n[1],
    'o_e_days_needed': lambda n, t: least(lambda d: d * n[1] >= n[0]),
    'o_e_stock_left': lambda n, t: n[0] - n[1],
    'o_e_round_trip': lambda n, t: n[0] + n[0],
    'o_e_unit_price': lambda n, t: n[0] * n[1],
    'o_e_percent_people': lambda n, t: n[0] * n[1] / 100,
    'o_e_total_hours': lambda n, t: n[0] * n[1],
    'o_e_change': lambda n, t: n[2] - n[0] * n[1],
    'o_e_weekday': lambda n, t: walk_days(t[4], int(n[0]), WEEK),
    'o_e_top_month': lambda n, t: max(listed(t, r'(\d월) (\d+)개'), key=lambda m: m[1])[0],
    'o_e_meeting_minutes': lambda n, t: (n[2] * 60 + n[3]) - (n[0] * 60 + n[1]),
    'o_e_boxes': lambda n, t: n[0] * n[1] + n[2],
    'o_e_duplex': lambda n, t: math.ceil(n[0] / 2) * n[1],
    'o_e_leave_days': lambda n, t: n[0] - n[1] - n[2] * n[3],
    'o_e_branch_time': lambda n, t: branch(t),
    'o_e_second_deadline': lambda n, t: sorted(listed(t, r'(\w{3}) (\d+)일'), key=lambda d: d[1])[1][0],
    'o_e_shipping': lambda n, t: n[2] * n[3] + (0 if n[2] * n[3] >= n[0] else n[1]),
    'o_n_growth_rate': lambda n, t: (n[1] / n[0] - 1) * 100,
    'o_n_team_total': lambda n, t: n[0] * n[1] * n[2],
    'o_n_average': lambda n, t: sum(n) / len(n),
    'o_n_tax': lambda n, t: n[1] * (1 + n[0] / 100),
    'o_n_hour_minute': lambda n, t: span(int(n[0])),
    'o_n_hotel_nights': lambda n, t: n[0] * n[2],
    'o_n_budget_used': lambda n, t: n[1] / n[0] * 100,
    'o_n_work_hours': lambda n, t: n[1] - n[0] - n[2],
    'o_n_double_workers': lambda n, t: n[0] * n[1] / n[2],
    'o_n_yearly_saving': lambda n, t: n[0] * n[1] / 100 * n[3],
    'o_n_ratio_gap': lambda n, t: n[0] * (n[1] - n[2]) / (n[1] + n[2]),
    'o_n_progress': lambda n, t: least(lambda d: d * n[2] >= n[0] * (1 - n[1] / 100)),
    'o_n_exchange': lambda n, t: n[1] * n[2],
    'o_n_median': lambda n, t: sorted(n)[len(n) // 2],
    'o_n_overtime': lambda n, t: n[0] * n[2] + n[0] * n[1] * n[3],
    'o_n_cheaper_shop': lambda n, t: cheaper({'A가': n[1] * n[4], 'B가': n[3] * n[4] / n[2]}),
    'o_n_travel_time': lambda n, t: span(int(n[1] / n[0] * 60)),
    'o_n_good_items': lambda n, t: n[1] * (100 - n[0]) / 100,
    'o_n_monthly_goal': lambda n, t: (n[0] - n[1]) / n[2],
    'o_n_workday': lambda n, t: walk_days(t[0], int(n[1]) - 1, WEEK[:5]),
    'o_h_margin_price': lambda n, t: n[0] / (1 - n[1] / 100),
    'o_h_break_even': lambda n, t: least(lambda k: k * n[2] >= n[0]),
    'o_h_compound': lambda n, t: n[0] * (1 + n[1] / 100) ** int(n[2]),
    'o_h_double_discount': lambda n, t: n[0] * (1 - n[1] / 100) * (1 - n[2] / 100),
    'o_h_team_average': lambda n, t: tenth((n[0] * n[1] + n[2] * n[3]) / (n[0] + n[2])),
    'o_h_before_discount': lambda n, t: n[1] / (1 - n[0] / 100),
    'o_h_total_profit': lambda n, t: (n[1] - n[0]) * n[2],
    'o_h_weighted_score': lambda n, t: tenth((n[0] * n[2] + n[1] * n[3]) / 100),
    'o_h_two_year_growth': lambda n, t: ((1 + n[1] / 100) ** 2 - 1) * 100,
    'o_h_yearly_plan': lambda n, t: n[0] * n[2] * (1 - n[3] / 100),
    'o_h_plan_diff': lambda n, t: cheaper({'갑이': n[0] + n[1] * n[4], '을이': n[2] + n[3] * n[4]}),
    'o_h_recover': lambda n, t: (100 / (100 - n[0]) - 1) * 100,
    'o_h_together': lambda n, t: 1 / (1 / n[0] + 1 / n[1]),
    'o_h_month_interest': lambda n, t: n[0] * n[1] / 100 / n[3],
    'o_h_reorder': lambda n, t: least(lambda s: s - n[0] * n[1] >= n[2]),
    'o_h_point_percent': lambda n, t: f'{n[1] - n[0]}%p, {(n[1] - n[0]) / n[0] * 100}%',
    'o_h_commission': lambda n, t: n[0] * n[1] / 100 + (n[3] - n[0]) * n[2] / 100,
    'o_h_funnel': lambda n, t: n[0] * n[1] / 100 * n[2] / 100,
    'o_h_mix_growth': lambda n, t: mix(n),
    'o_h_critical_path': lambda n, t: max(n[0] + n[1], n[2]) + n[3],
}


# ---- 연구원 시험: 틀마다 문제에 나온 수로 다시 계산해요 ----

def fraction_name(x):
    return f'{x.denominator}분의 {x.numerator}'


def share(outcomes, good):
    outcomes = list(outcomes)
    return F(sum(map(good, outcomes)), len(outcomes))


def halve(value, until):
    steps = 0
    while value > until:
        value, steps = value / 2, steps + 1
    return steps


def double_every(start, period, total):
    for minute in range(1, int(total) + 1):
        start *= 2 if minute % period == 0 else 1
    return start


def molar_mass(text):
    weight = {atom: int(w) for atom, w in re.findall(r'([HCO])=(\d+)', text)}
    formula, count = re.search(r'\((\w+)\) (\d+)몰', text).groups()
    return sum(weight[atom] * int(n or 1) for atom, n in re.findall(r'([HCO])(\d*)', formula)) * int(count)


def product_moles(text):
    species = {'수소': 'H2', '산소': 'O2', '물': 'H2O', '암모니아': 'NH3'}
    ratio = {name: int(c or 1) for c, name in re.findall(r'(\d*)([A-Z][A-Z0-9]*)', text.split(' 반응')[0])}
    given, amount = re.search(r'에서 (\S+) (\d+)몰이', text).groups()
    asked = re.search(r'(산소|물|암모니아)[은는] 몇 몰', text)[1]
    return F(int(amount) * ratio[species[asked]], ratio[species[given]])


def changed(p, q):
    now = (1 + p / 100) * (1 - q / 100)
    return f'{abs(1 - now) * 100}% {"줄었어요" if now < 1 else "늘었어요"}'


def variance(values):
    mean = sum(values) / len(values)
    return sum((v - mean) ** 2 for v in values) / len(values)


RESEARCH = {
    'r_e_mean': lambda n, t: sum(n) / len(n),
    'r_e_range': lambda n, t: max(n) - min(n),
    'r_e_length': lambda n, t: n[0] * 1000 + n[1],
    'r_e_mass': lambda n, t: n[0] * 1000 - n[1],
    'r_e_speed': lambda n, t: n[0] / n[1],
    'r_e_density': lambda n, t: n[0] / n[1],
    'r_e_ball': lambda n, t: share('r' * int(n[0]) + 'b' * int(n[1]), lambda c: c == 'r') * 100,
    'r_e_salt': lambda n, t: n[0] / (n[0] + n[1]) * 100,
    'r_e_linear': lambda n, t: least(lambda x: n[0] * x + n[1] >= n[2]),
    'r_e_power': lambda n, t: math.prod([n[0]] * int(n[1])),
    'r_e_area': lambda n, t: n[0] * n[1],
    'r_e_angle': lambda n, t: least(lambda x: x + n[0] + n[1] >= 180),
    'r_e_ratio': lambda n, t: least(lambda x: x * n[1] >= (n[2] - x) * n[0]),
    'r_e_mode': lambda n, t: only({v for v in n if n.count(v) == max(map(n.count, n))}),
    'r_e_median': lambda n, t: sorted(n)[len(n) // 2],
    'r_e_kelvin': lambda n, t: n[0] + (-n[1] if '영하' in t else n[1]),
    'r_e_conditions': lambda n, t: len(list(itertools.product(range(int(n[0])), range(int(n[1]))))),
    'r_e_dilution': lambda n, t: n[1] / n[0],
    'r_e_hours': lambda n, t: n[0] * 60,
    'r_e_doubling': lambda n, t: double_every(n[2], 60, n[3] * 60),
    'r_n_weighted': lambda n, t: share([n[1]] * int(n[0]) + [n[3]] * int(n[2]), lambda m: m),
    'r_n_coin': lambda n, t: fraction_name(
        share(itertools.product((1, 0), repeat=int(n[0])), lambda c: sum(c) == n[1])),
    'r_n_error': lambda n, t: abs(n[1] - n[0]) / n[0] * 100,
    'r_n_mix': lambda n, t: (n[0] * n[1] / 100 + n[2] * n[3] / 100) / (n[1] + n[3]) * 100,
    'r_n_water': lambda n, t: least(lambda w: n[0] * n[1] <= n[2] * (n[1] + w)),
    'r_n_predict': lambda n, t: n[3] + sum(n[1] for _ in range(int(n[2]), int(n[4]))),
    'r_n_variance': lambda n, t: variance(n),
    'r_n_half_life': lambda n, t: n[1] / 2 ** int(n[2] / n[0]),
    'r_n_divide': lambda n, t: double_every(n[2], n[0], n[3] * 60),
    'r_n_choose': lambda n, t: len(list(itertools.combinations(range(int(n[0])), int(n[1])))),
    'r_n_arrange': lambda n, t: len(list(itertools.permutations(range(int(n[0]))))),
    'r_n_log': lambda n, t: least(lambda k: 10 ** k >= n[1]),
    'r_n_ohm': lambda n, t: n[1] / n[0],
    'r_n_parallel': lambda n, t: 1 / (1 / n[0] + 1 / n[1]),
    'r_n_work': lambda n, t: n[0] * n[1],
    'r_n_molar': lambda n, t: molar_mass(t),
    'r_n_defect': lambda n, t: n[2] * (n[1] / n[0]),
    'r_n_recapture': lambda n, t: least(lambda total: n[0] / total <= n[2] / n[1]),
    'r_n_growth': lambda n, t: (n[1] / n[0] - 1) * 100,
    'r_n_speed': lambda n, t: 2 / (1 / n[0] + 1 / n[1]),
    'r_h_add_value': lambda n, t: least(lambda x: (n[0] * n[1] + x) / (n[0] + 1) >= n[2]),
    'r_h_remove_value': lambda n, t: least(lambda x: (n[0] * n[1] - x) / (n[0] - 1) <= n[2]),
    'r_h_std': lambda n, t: math.isqrt(int(variance(n))),
    'r_h_two_red': lambda n, t: fraction_name(
        share(itertools.permutations('r' * int(n[0]) + 'b' * int(n[1]), 2), lambda c: c == ('r', 'r'))),
    'r_h_at_least': lambda n, t: fraction_name(share(itertools.product((1, 0), repeat=int(n[0])), any)),
    'r_h_positive': lambda n, t: n[2] / (n[2] + n[3]) * 100,
    'r_h_geometric': lambda n, t: sum(2 ** i for i in range(int(n[3]).bit_length())),
    'r_h_sum_diff': lambda n, t: only(a * (n[0] - a) for a in range(int(n[0])) if a - (n[0] - a) == n[1]),
    'r_h_decay': lambda n, t: n[0] * halve(n[1], n[2]),
    'r_h_series': lambda n, t: f'{int(n[0]) ** int(n[1]):,}분의 1',
    'r_h_ph': lambda n, t: F(1, 10 ** int(n[0])) / F(1, 10 ** int(n[1])),
    'r_h_stoich': lambda n, t: product_moles(t),
    'r_h_fall': lambda n, t: least(lambda s: n[0] * s * s >= n[1]),
    'r_h_kinetic': lambda n, t: n[0] * n[1] * n[2] * n[2],
    'r_h_lcm': lambda n, t: least(lambda d: d % n[0] == 0 and d % n[1] == 0),
    'r_h_mix_back': lambda n, t: least(lambda x: n[0] * x + n[1] * (n[3] - x) <= n[2] * n[3]),
    'r_h_up_down': lambda n, t: changed(n[0], n[1]),
    'r_h_std_error': lambda n, t: n[0] / math.isqrt(int(n[1])),
    'r_h_devices': lambda n, t: least(lambda m: m // n[1] + m // n[2] >= n[3]),
    'r_h_neither': lambda n, t: len(set(range(int(n[0]))) - set(range(int(n[1])))
                                    - set(range(int(n[1] - n[3]), int(n[1] - n[3] + n[2])))),
}


# ---- 공무원 시험: 국어·헌법·행정은 계산할 수 없어 사람이 읽어 확인하는 틀이에요 ----

HAND_CHECKED = {f'c_{level}_{name}' for level, names in (
    ('e', 'spell_word spell_adverb spell_noun spacing synonym antonym meaning days date_word proverb idiom '
          'honorific sentence reading const_basic powers rights duty admin_word logic'),
    ('n', 'spell spell2 confuse_answer confuse_context confuse_grammar idiom proverb loanword loanword_goods vocab '
          'sentence reading lawmaking court election local budget principle ethics counter'),
    ('h', 'spell spell2 confuse law_word idiom_person idiom_old vocab_native vocab_sino loanword sentence reading '
          'order logic admin_act remedy theory public_good limit review analogy'),
) for name in names.split()}


# ---- 면접: 계산할 수 있는 문항만 문항 번호로 적어요 ----

def preorder(values):
    if not values:
        return []
    root = values[0]
    return [root] + preorder([v for v in values if v < root]) + preorder([v for v in values if v > root])


def book_owner():
    found = []
    for owner in '갑을병정':
        eul = owner == '정'
        if [owner == '을', eul, owner != '병', not eul].count(True) == 1:
            found.append(owner)
    return only(found)


def talk_order():
    return only('-'.join(p) for p in itertools.permutations('갑을병정')
                if p[0] == '병' and p.index('갑') == p.index('을') + 1 and p[3] != '정')


def average_wait(jobs):
    jobs = sorted(jobs)
    return F(sum(sum(jobs[:i]) for i in range(len(jobs))), len(jobs))


def bubble_once(a):
    for i in range(len(a) - 1):
        a[i:i + 2] = sorted(a[i:i + 2])
    return str(a)


JOIN = 'SELECT COUNT(*) FROM users LEFT JOIN orders ON users.id = orders.user_id'
INTERVIEW = {
    'JI-DEV-N-05': lambda: query({'score': (['point'], [[p] for p in (95, 80, 72, 64, 88)])},
                                 'SELECT COUNT(*) FROM score WHERE point >= 80')[0][0],
    'JI-DEV-H-04': lambda: query({'users': (['id'], [[1], [2], [3]]), 'orders': (['user_id'], [[1], [1], [3]])},
                                 JOIN)[0][0],
    'JI-DEV-H-05': lambda: ' '.join(map(str, preorder([5, 3, 8, 1, 4]))),
    'JI-OFF-E-04': lambda: F(3000, 12000) * 100,
    'JI-OFF-E-05': lambda: max(40, 55, 35) - min(40, 55, 35),
    'JI-OFF-E-07': lambda: walk_days('화', 10, WEEK),
    'JI-OFF-N-01': lambda: F(500 * 3, 3 + 2),
    'JI-OFF-N-02': lambda: f'{25 - 20}%p 올랐고, 비율로는 {F(25 - 20, 20) * 100}% 증가',
    'JI-OFF-N-03': lambda: max((F(30, 200), '가'), (F(20, 100), '나'), (F(40, 400), '다'), (F(36, 300), '라'))[1],
    'JI-OFF-N-04': lambda: max(3 + 2, 4) + 1,
    'JI-OFF-N-05': lambda: f'{max(10, 11, 13)}~{min(14, 15, 16)}시',
    'JI-OFF-N-06': lambda: '다음 주 ' + walk_days('월', 5, WEEK[:5]),
    'JI-OFF-N-09': lambda: 500 - 300 - 120,
    'JI-OFF-H-01': lambda: least(lambda k: 200000 + 500 * k == 80000 + 900 * k),
    'JI-OFF-H-02': lambda: (1 - 2 * (F(1, 6) + F(1, 12))) / F(1, 12),
    'JI-OFF-H-03': lambda: (F(140, 100) * F(80, 100) - 1) * 100,
    'JI-OFF-H-04': lambda: mix([F(60), 40, 10, 10]),
    'JI-OFF-H-05': lambda: f'{F(1200, 4) - F(1500, 6)}만 원 줄었어요',
    'JI-OFF-H-06': lambda: (F(100, 80) - 1) * 100,
    'JI-OFF-H-07': lambda: F(800 - 400 - 200, 200) * 100,
    'JI-OFF-H-09': talk_order,
    'CI-S-02': lambda: 500 * F(90, 100) * F(80, 100),
    'CI-S-03': lambda: 1 / (F(1, 2) * F(1, 2)),
    'CI-A-01': lambda: F(5, 20) * 100,
    'CI-A-02': lambda: 3000 * 10 - 12000,
    'CI-B-02': lambda: math.ceil(60 / 4) * 12,
    'CI-C-02': lambda: F(24, 800) * 100,
    'CI-E-01': lambda: 50 + 30 - 45,
    'CI-E-02': lambda: 1000 - 700,
    'IU-ENG-E-05': lambda: 5 * 2,
    'IU-ENG-E-06': lambda: int('101', 2),
    'IU-ENG-N-01': lambda: len(list(itertools.product('01', repeat=8))),
    'IU-ENG-N-02': lambda: F(12, 4),
    'IU-ENG-N-04': lambda: bubble_once([5, 1, 4, 2]),
    'IU-ENG-N-05': lambda: F(1100, 220),
    'IU-ENG-N-06': lambda: math.isqrt(2 * 10 * 20),
    'IU-ENG-N-07': lambda: int('2F', 16),
    'IU-ENG-N-10': lambda: 500 / F(1, 100) / 1000,
    'IU-ENG-H-01': lambda: int('11111010', 2) - 256,
    'IU-ENG-H-02': lambda: 2 * 4,
    'IU-ENG-H-04': lambda: 12 / (2 + 1 / (F(1, 6) + F(1, 3))) * F(3, 6 + 3),
    'IU-ENG-H-05': lambda: F(1, 2) * F(100, 10 ** 6) * 10 ** 2 * 1000,
    'IU-ENG-H-06': lambda: F(400 * (4 - 1), 4),
    'IU-ENG-H-07': lambda: (1 - F(300, 600)) * 100,
    'IU-ENG-H-10': lambda: average_wait([6, 3, 9]),
    'IU-HUM-H-05': book_owner,
    'IU-HUM-H-06': lambda: 23 - 18,
    'IU-ART-N-05': lambda: 3 * 2,
    'IU-ART-H-04': lambda: (190 - 70) * F(60, 100) + 70,
    'IU-ART-H-09': lambda: f'{1200 // 300}×{900 // 300}인치',
    'IU-SCI-E-02': lambda: only(n for n in (29, 21, 27, 33, 39) if all(n % d for d in range(2, n))),
    'IU-SCI-N-01': lambda: int(math.log2(8) + math.log2(4)),
    'IU-SCI-N-02': lambda: str(F(sum('앞' in p for p in itertools.product('앞뒤', repeat=2)), 4)),
    'IU-SCI-N-03': lambda: F(98, 10) * 2,
    'IU-SCI-N-04': lambda: 1 / (F(1, 6) + F(1, 3)),
    'IU-SCI-N-06': lambda: 10 ** (5 - 3),
    'IU-SCI-H-02': lambda: '과 '.join(str(x) for x in range(-9, 10) if (2 - x) ** 2 - 1 == 0),
    'IU-SCI-H-03': lambda: 2 ** 2,
    'IU-SCI-H-05': lambda: 4 + 32,
    'IU-SCI-H-08': lambda: 2 * F(3, 10) * F(7, 10) * 100,
    'IU-SCI-H-09': lambda: math.isqrt(4 ** 3),
    'IU-SCI-H-10': lambda: 10 ** (1 + 5 // 5),
    'JI-RES-H-03': lambda: F(10, 10 + 40) * 100,
    'JI-RES-H-05': lambda: len(list(itertools.product(range(3), range(4), range(2)))),
}


def solve(q, bank):
    formula = OFFICE.get(q['template']) or RESEARCH.get(q['template'])
    if formula:
        return formula(numbers(q['text']), q['text'])
    if q['id'] in INTERVIEW:
        return INTERVIEW[q['id']]()
    return solve_python(q) if bank['field'] == 'developer' else None


def lead(option):
    found = re.match(r'-?\d{1,3}(?:,\d{3})+(?!\d)|-?\d+(?:\.\d+)?', option)
    return F(found[0].replace(',', '')) if found else None


def same(expected, option):
    return option == expected if isinstance(expected, str) else lead(option) == expected


# ---- 해설 ----

def calculate(text):
    tree = ast.parse(text.replace('×', '*').replace('÷', '/').strip(), mode='eval').body

    def walk(node):
        if isinstance(node, ast.Constant):
            return F(str(node.value))
        if isinstance(node, ast.UnaryOp):
            return -walk(node.operand)
        a, b = walk(node.left), walk(node.right)
        kinds = {ast.Add: a + b, ast.Sub: a - b, ast.Mult: a * b}
        return kinds[type(node.op)] if type(node.op) in kinds else a / b
    return walk(tree)


def equation_errors(why):
    # 해설에 적은 "a + b = c"가 정말 맞는지 계산해요
    errors, text = [], re.sub(r'(?<=\d),(?=\d{3})', '', why)
    for at in (m.start() for m in re.finditer(r'(?<![=<>!])=(?!=)', text)):
        left = re.search(r'[\d.×÷+\-() ]*$', text[:at])[0]
        right = re.match(r'[\d.×÷+\-() ]*', text[at + 1:])[0].rstrip(' (+-×÷')
        if not re.search(r'\d', left) or not re.search(r'\d', right):
            errors.append(f'해설의 식을 읽지 못함: {why}')
        elif calculate(left) != calculate(right):
            errors.append(f'해설의 식이 틀림: {left.strip()} = {right.strip()}')
    return errors


def mentions(why, option):
    # 13 안의 3처럼 다른 수나 낱말의 일부인 것은 빼요
    plain, target = why.replace(',', ''), option.replace(',', '')
    return re.search(rf'(?<![\d.\w]){re.escape(target)}(?![\d]|\.\d)', plain) is not None


def explanation_errors(q, expected):
    why, right = q['explanation'], q['options'][q['answer_index']]
    wrong = [o for i, o in enumerate(q['options']) if i != q['answer_index'] and mentions(why, o)]
    errors = equation_errors(why)
    if wrong and not mentions(why, right) and not re.fullmatch(r'-?\d+', wrong[0]):
        errors.append(f'해설에 오답 "{wrong[0]}"만 나옴')
    known = expected is not None and not isinstance(expected, str)
    if known and expected not in map(lead, re.findall(r'-?[\d.,]*\d', why)):
        errors.append(f'해설에 정답 {right}이 없음')
    return errors


# ---- 묶음 ----

def code_width(line):
    return sum(2 if unicodedata.east_asian_width(c) in 'WF' else 1 for c in line)


def fit_errors(q):
    options = q.get('options') or [a['text'] for a in q['answers']]
    errors = [f'보기가 {len(o)}자 (최대 {MAX_OPTION}자): {o}' for o in options if len(o) > MAX_OPTION]
    if len(q['text']) > MAX_TEXT or q['text'].count('\n') >= MAX_LINES:
        errors.append('문제가 지금 화면에 맞는 길이를 넘음')
    if any(code_width(line) > MAX_CODE_WIDTH for line in split_code(q['text'])[1].splitlines()):
        errors.append(f'코드 줄이 {MAX_CODE_WIDTH}칸을 넘음')
    if any(re.search(r'<[^>\n]*>', t) for t in [*options, q['explanation']]):
        errors.append('화면 글자 꾸밈 태그로 읽힐 수 있는 <…>가 있음')
    return errors


def question_errors(q, bank, solved):
    errors = [f'{name}이 없음' for name in ('explanation', 'template') if not q.get(name)]
    if errors:
        return errors
    errors = fit_errors(q)
    if 'answers' in q:
        return errors + (['중복 보기'] if len({a['text'] for a in q['answers']}) != 5 else [])
    if len(q['options']) != 5 or len(set(q['options'])) != 5:
        return errors + ['보기가 5개가 아니거나 같은 보기가 있음']
    if not 0 <= q['answer_index'] < 5:
        return errors + ['정답 번호가 보기 밖']
    expected = solve(q, bank)
    if expected is not None:
        solved.append(q['id'])
        right = [o for o in q['options'] if same(expected, o)]
        if right != [q['options'][q['answer_index']]]:
            errors.append(f'계산한 정답 {expected}, 맞는 보기 {right}, 적힌 정답 {q["options"][q["answer_index"]]}')
    return errors + explanation_errors(q, expected)


def share_errors(name, questions):
    # 정답이 늘 가장 길거나, 수의 크기 순서에서 늘 같은 자리면 문제를 안 읽고도 맞힐 수 있어요
    longest, ranks = 0, Counter()
    for q in questions:
        right, sizes = q['options'][q['answer_index']], [len(o) for o in q['options']]
        longest += len(right) == max(sizes) and sizes.count(max(sizes)) == 1
        values = [lead(o) for o in q['options']]
        if None not in values and len(set(values)) == 5:
            ranks[sorted(values).index(lead(right)) + 1] += 1
    limit = MAX_SHARE * len(questions)
    errors = [f'{name}: 정답이 가장 긴 보기인 문항이 {longest}개'] if longest > limit else []
    if sum(ranks.values()) >= MIN_RANKED and max(ranks.values()) > MAX_SHARE * sum(ranks.values()):
        errors.append(f'{name}: 정답이 작은 쪽에서 같은 순서에 몰림 {dict(ranks)}')
    return errors, longest


def amount(option):
    # 보기의 크기예요. 시각과 시간은 분으로 바꾸고, 수가 하나가 아니면 None
    clock = re.fullmatch(r'(\d+)시(?:간)?(?: (\d+)분)?', option)
    if clock:
        return F(int(clock[1]) * 60 + int(clock[2] or 0))
    return lead(option) if re.fullmatch(r'-?[\d,.]+\D*', option) else None


def even_run(values):
    # 간격이 같은 수가 가장 길게 이어진 묶음이에요 (길이가 같으면 간격이 좁은 쪽). 셋이 안 되면 전부
    runs = []
    for a, b in itertools.combinations(sorted(values), 2):
        run = [a]
        while run[-1] + b - a in values:
            run.append(run[-1] + b - a)
        runs.append((-len(run), b - a, run))
    longest = min(runs)
    return longest[2] if longest[0] <= -3 else values


def roundness(value):
    digits = str(abs(int(value)))
    return len(digits) - len(digits.rstrip('0')) if value == int(value) and value else -1


def blind_picks(values, options):
    # 보기만 보고 고르는 방법마다, 고를 만한 보기의 자리(0부터)를 돌려줘요
    order, run = sorted(values), even_run(values)
    gap = min(b - a for a, b in zip(order, order[1:]))
    centers = [sum(2 * v - w in values for w in values if w != v) for v in values]
    sizes, tens = [len(o) for o in options], [roundness(v) for v in values]
    wanted = {
        '같은 간격 묶음': run,
        '같은 간격 묶음의 가운데': [run[len(run) // 2]] if len(run) == 3 else run[1:-1] if run != values else run,
        '가장 가까운 두 수': [v for v in values if v - gap in values or v + gap in values],
        '양쪽 간격이 같은 수': [v for v, c in zip(values, centers) if c == max(centers)],
        '0으로 끝나는 수': [v for v, t in zip(values, tens) if t == max(tens)],
        '가장 긴 보기': [v for v, s in zip(values, sizes) if s == max(sizes)],
        '가장 짧은 보기': [v for v, s in zip(values, sizes) if s == min(sizes)],
        **{f'{i}번째로 작은 수': [v] for i, v in enumerate(order, 1)},
    }
    return {name: [values.index(v) for v in picked] for name, picked in wanted.items()}


def blind_errors(name, questions):
    # 방법마다, 다섯 보기를 가려낼 수 있는 문항만 세요. 고를 보기가 여럿이면 그 가운데 하나를 찍는다고 봐요
    hits, used = Counter(), Counter()
    for q in questions:
        values = [amount(o) for o in q['options']]
        if None in values or len(set(values)) != 5:
            continue
        for way, picked in blind_picks(values, q['options']).items():
            if len(picked) < 5:
                used[way] += 1
                hits[way] += 1 / len(picked) if q['answer_index'] in picked else 0
    shares = {way: hits[way] / used[way] for way in used if used[way] >= MIN_RANKED}
    print(f'{name}: 안 읽고 고르기 (찍으면 20%) ' + ', '.join(f'{w} {s:.0%}({used[w]})' for w, s in shares.items()))
    return [f'{name}: "{w}"만 고르면 {s:.0%}를 맞힘' for w, s in shares.items() if abs(s - 0.2) > MAX_BLIND]


def template_errors(name, questions):
    # 최근 두 시험의 문제를 빼도, 틀이 겹치지 않게 10문항을 뽑을 수 있어야 해요
    counts = Counter(q['template'] for q in questions)
    steady = sum(c > RECENT_EXAMS for c in counts.values())
    if len(counts) < EXAM_QUESTIONS * 2 or steady < EXAM_QUESTIONS:
        return [f'{name}: 틀 {len(counts)}개, 3문항 이상인 틀 {steady}개로 모자람']
    return []


def old_errors(banks, old_dir):
    # v1 문항은 번호가 그대로 있어야 하고, 시험은 문제와 정답도 그대로여야 해요
    errors = []
    for name, bank in banks.items():
        if not os.path.exists(os.path.join(old_dir, name)):  # v2에서 새로 생긴 직업 파일
            continue
        now = {q['id']: q for q in bank['questions']}
        for q in load(old_dir, name)['questions']:
            new = now.get(q['id'])
            if not new:
                errors.append(f'{q["id"]}: v1에 있던 문항이 없음')
            elif bank['bank'] == 'exam' and (new['text'], new['options'][new['answer_index']]) != (
                    q['text'], q['options'][q['answer_index']]):
                errors.append(f'{q["id"]}: v1과 문제나 정답이 다름')
    return errors


def load(folder, name):
    with open(os.path.join(folder, name), encoding='utf-8') as f:
        return json.load(f)


def main():
    folder, old_dir = sys.argv[1:3]
    banks = {n: load(folder, n) for n in sorted(os.listdir(folder)) if n.endswith('.json')}
    ids = Counter(q['id'] for b in banks.values() for q in b['questions'])
    errors = [f'{i}: ID 중복' for i, c in ids.items() if c > 1] + old_errors(banks, old_dir)
    for name, bank in banks.items():
        solved, longest = [], 0
        for q in bank['questions']:
            errors += [f'{q["id"]}: {e}' for e in question_errors(q, bank, solved)]
        if bank['bank'] != 'style_interview':
            found, longest = share_errors(name, bank['questions'])
            errors += found
        if bank['bank'] == 'exam':
            errors += blind_errors(name, bank['questions'])
            levels = defaultdict(list)
            for q in bank['questions']:
                levels[q['difficulty']].append(q)
            for level, questions in levels.items():
                errors += template_errors(f'{name} {level}', questions)
                print(f'{name} {level}: {len(questions)}문항, 틀 {len({q["template"] for q in questions})}개')
            hand = {q['id'] for q in bank['questions'] if q['template'] in HAND_CHECKED}
            errors += [f'{q["id"]}: 정답을 계산하지 못함'
                       for q in bank['questions'] if q['id'] not in solved and q['id'] not in hand]
            if hand:
                print(f'{name}: 사람이 읽어 확인하는 시험 문항 {len(hand)}개')
            errors += [f'{q["id"]}: 개발자 시험인데 코드 블록이 없음 (PresenterJobTests)' for q in bank['questions']
                       if bank['field'] == 'developer' and not split_code(q['text'])[1]]
        print(f'{name}: {len(bank["questions"])}문항, 정답 계산 {len(solved)}개, 정답이 가장 긴 문항 {longest}개')
    print(*errors, sep='\n', end='\n' if errors else '')
    print(f'문항 {sum(ids.values())}개, 오류 {len(errors)}개')
    sys.exit(1 if errors else 0)


if __name__ == '__main__':
    main()
