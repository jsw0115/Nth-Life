# 승진 시험·코딩 테스트 문제 은행 v2의 markdown을 만들어요 (고객 게시판 9·51, 결정 581). 모두 제안이에요.
# 사용법: cd tools/content_gen && python3 -I make_exam_v2.py ../../docs/quiz_bank/v1 ../../docs/quiz_bank/v2
#         --check: 쓰지 않고, 저장된 markdown이 이 스크립트의 결과와 같은지 확인해요.
# 1~30번은 v1의 id·문제·정답을 그대로 두고 오답만 다시 골라요. v1은 개발자 90문항의 정답이 모두
# "보기에서 두 번째로 작은 수"라서 문제를 안 읽고도 맞힐 수 있었어요. 31~60번은 새 틀 10개 × 3문항이에요.
# 정답이 맞는지는 verify_quiz_bank.py가 문제 글만 보고 따로 계산해요.
import argparse
import io
import itertools
import os
import random
import re
import sys
from collections import Counter
from contextlib import redirect_stdout

HERE = os.path.dirname(os.path.abspath(__file__))
OPTIONS = 5
SLIP_COST = 2  # 채운 오답 하나의 벌점. 크면 틀에 적은 오답을 더 쓰고, 작으면 찍기에 더 가깝게 맞춰요
LEVELS = ('easy', 'normal', 'hard')
JOSA = {'이에요/예요', '이/가', '을/를', '은/는', '으로/로', '이라/라', '과/와'}
DIGIT_FINAL = {'0': 21, '1': 8, '3': 16, '6': 1, '7': 8, '8': 8}  # 영·일·삼·육·칠·팔의 받침 번호 (8 = ㄹ)
RESULT = '다음 파이썬 코드를 실행한 뒤 `{}`의 값은?'


# ---- 글자 도구 ----

def num(v):
    return f'{int(v):,}' if v == int(v) else f'{v:,.4f}'.rstrip('0')


def plain(v):
    return str(v)


def final(text):
    # 마지막 글자의 받침 번호예요. 받침이 없으면 0
    last = re.sub(r'["\')\]]+$', '', text)[-1]
    if '가' <= last <= '힣':
        return (ord(last) - ord('가')) % 28
    return DIGIT_FINAL.get(last, 0)


def j(text, pair):
    # 받침에 맞는 조사를 붙여요. 1시간·3개처럼 단위가 있으면 단위의 받침을 봐요
    assert pair in JOSA, pair
    text, (closed, opened) = str(text), pair.split('/')
    has = final(text) not in ((0, 8) if pair == '으로/로' else (0,))
    return text + (closed if has else opened)


def yo(text):
    return j(text, '이에요/예요') + '.'


def nums(text):
    return [int(n.replace(',', '')) for n in re.findall(r'\d[\d,]*', re.sub(r',(?!\d{3})', ' ', text))]


def fence(question, code):
    return f'{question}\n```\n{code}\n```'


def run(code, var):
    env = {}
    exec(code, env)  # 이 파일과 v1 문제 은행에 적힌 코드만 실행해요
    return env[var]


def printed(code):
    out = io.StringIO()
    with redirect_stdout(out):
        exec(code, {})
    return out.getvalue().split('\n')[:-1]


# ---- 문항 ----

def number(text, value, unit, wrong, why, low=1, show=num):
    # 수를 고르는 문항이에요. wrong은 그럴듯한 오답(앞이 먼저), low는 보기로 낼 수 있는 가장 작은 수
    return dict(text=text, value=value, fmt=lambda v: show(v) + unit, wrong=wrong, why=why, low=low)


def code_number(code, var, wrong, why, low=0):
    return number(fence(RESULT.format(var), code), run(code, var), '', wrong, why, low, plain)


def choice(text, answer, wrong, why):
    return dict(text=text, answer=answer, others=wrong, why=why)


def slips(w, value):
    # 오답 w에서 0이 아닌 끝자리를 하나 틀린 수예요. 정답 둘레가 아니라 오답 둘레를 채워요
    digits = str(int(abs(w)))
    step = 10 ** (len(digits) - len(digits.rstrip('0'))) if w == int(w) and w else 1
    return [v for v in (w + step, w - step) if v != value]


def candidates(q):
    # 그럴듯한 오답 4개짜리 묶음들이에요. slips는 모자란 만큼, 많아야 하나 더 써요
    shown = {q['fmt'](q['value'])}

    def usable(values):
        out = []
        for v in values:
            if v >= q['low'] and q['fmt'](v) not in shown:
                shown.add(q['fmt'](v))
                out.append(v)
        return out
    wrong = usable(q['wrong'])
    fill = usable([v for w in wrong for v in slips(w, q['value'])])
    need = max(0, OPTIONS - 1 - len(wrong))
    return [[*a, *b] for k in (need, need + 1) for a in itertools.combinations(wrong, OPTIONS - 1 - k)
            for b in itertools.combinations(fill, k)]


def balance(items, rng):
    # 문제를 안 읽고 고르는 방법(blind_picks)이 찍기와 비슷하게만 맞히도록 오답 묶음을 골라요
    # 고를 묶음이 적은 문항부터 정해야 나머지로 맞출 수 있어요
    ahead = Counter()
    for q in sorted(items, key=lambda q: len(candidates(q))):
        sets = [(wrong, blind_gains(q, wrong)) for wrong in rng.sample(candidates(q), len(candidates(q)))]
        wrong, gains = min(sets, key=lambda s: sum((ahead[k] + g) ** 2 for k, g in s[1].items())
                           + SLIP_COST * len(set(s[0]) - set(q['wrong'])))
        q['answer'], q['others'] = q['fmt'](q['value']), [q['fmt'](v) for v in wrong]
        ahead.update(gains)


def blind_gains(q, wrong):
    from verify_quiz_bank import blind_picks
    values = [q['value'], *wrong]
    return {name: (1 / len(picked) if 0 in picked else 0) - 1 / OPTIONS
            for name, picked in blind_picks(values, [q['fmt'](v) for v in values]).items()}


def finish(q, rng):
    options = [q['answer'], *q['others']]
    assert len(set(options)) == OPTIONS, (q['text'], options)
    rng.shuffle(options)
    return dict(q, options=options)


# ---- v1 틀 (개발자) ----
# 틀 이름, v1 문제를 알아보는 정규식, (수 목록, 정답) → 그럴듯한 오답, 해설. 수 목록은 문제에 나온 순서예요.

def comp(n, v):
    ok = n[0] > n[1]
    return f'{j(f"{n[0]} > {n[1]}", "은/는")} {"참" if ok else "거짓"}이라 {"if" if ok else "else"} 쪽의 {j(v, "이/가")} 들어가요.'


def evens(n, v):
    picked = [x for x in n[1:6] if x % 2 == 0]
    if len(picked) == 1:
        return f'짝수는 {picked[0]}뿐이라 합은 {yo(v)}'
    return f'짝수만 더해서 {" + ".join(map(str, picked))} = {yo(v)}'


def uniq(n, v):
    return f'중복을 빼면 {", ".join(map(str, sorted(set(n))))}만 남아서 {v}개예요.'


def product(k, v):
    return f'{k}부터 1까지 모두 곱해서 {" × ".join(str(i) for i in range(k, 0, -1))} = {yo(v)}'


OLD_DEV = [
    ('d_e_add', r'x = \d+\nx = x \+ \d+\n',
     lambda n, v: [n[0], n[1], n[0] * n[1], abs(n[0] - n[1]), n[0] * 2, n[1] * 2],
     lambda n, v: f'x에 {j(n[1], "을/를")} 더해서 {n[0]} + {n[1]} = {yo(v)}'),
    ('d_e_list_index', r'a = \[[\d, ]*\]\nv = a\[\d\]\n', lambda n, v: [*n[:4], n[4], n[4] + 1],
     lambda n, v: f'번호는 0부터 세니 {j(f"a[{n[4]}]", "은/는")} {n[4] + 1}번째 값인 {yo(v)}'),
    ('d_e_range_sum', r's = 0\nfor i in range\(\d+\):\n    s = s \+ i\n',
     lambda n, v: [v + n[1], v - n[1] + 1, n[1], n[1] - 1],
     lambda n, v: f'range({n[1]})은 0부터 {n[1] - 1}까지라서 모두 더하면 {yo(v)}'),
    ('d_e_mul_first', r'x = \d+ \* \d+ - \d+\n',
     lambda n, v: [n[0] * (n[1] - n[2]), n[0] * n[1] + n[2], n[0] * n[1], n[0] + n[1] - n[2], n[1] * n[2]],
     lambda n, v: f'곱셈을 먼저 해서 {n[0]} × {n[1]} - {n[2]} = {yo(v)}'),
    ('d_e_if_else', r'x = \d+\nif x > \d+:\n    y',
     lambda n, v: [n[2], n[3], n[0], n[1], n[2] + n[3], abs(n[2] - n[3])], comp),
    ('d_e_swap', r'x = \d+\ny = \d+\nx, y = y, x\n', lambda n, v: [n[0] - n[1], n[0] + n[1], 0, n[0], n[1]],
     lambda n, v: f'x와 y의 값을 맞바꿨으니 {n[1]} - {n[0]} = {yo(v)}'),
    ('d_e_len_plus', r'a = \[[^\]]*\]\nv = len\(a\) \+ a\[0\]\n', lambda n, v: [sum(n[:3]), n[0], 3 + n[1], 2 + n[0]],
     lambda n, v: f'a에 든 값은 3개이고 a[0]은 {j(n[0], "이라/라")} 3 + {n[0]} = {yo(v)}'),
    ('d_e_step_by_step', r'x = \d+\nx = x \* 2\nx = x - \d+\n',
     lambda n, v: [n[0] * 2, 2 * (n[0] - n[2]), n[0] - n[2], n[0] * 2 + n[2]],
     lambda n, v: f'위에서부터 차례로 계산하면 {n[0]} × 2 - {n[2]} = {yo(v)}'),
    ('d_e_paren_first', r'v = \(\d+ \+ \d+\) \* \d+\n',
     lambda n, v: [n[0] + n[1] * n[2], sum(n), n[0] * n[2] + n[1], n[0] * n[1] * n[2], n[0] + n[1]],
     lambda n, v: f'괄호를 먼저 계산해서 ({n[0]} + {n[1]}) × {n[2]} = {yo(v)}'),
    ('d_e_text_len', r's = "ab" \* \d+\nv = len', lambda n, v: [n[0], n[0] + 2, v * 2, n[0] + 1, v + 2],
     lambda n, v: f'두 글자를 {n[0]}번 이어 붙여서 2 × {n[0]} = {yo(v)}'),
    ('d_n_mod', r'v = \d+ % \d+\n', lambda n, v: [n[0] // n[1], n[1] - v, n[1], v + 1, n[0] // n[1] + 1],
     lambda n, v: f'{j(n[0], "을/를")} {j(n[1], "으로/로")} 나누면 몫은 {n[0] // n[1]}, 나머지는 {yo(v)}'),
    ('d_n_count_multiple', r'c = 0\nfor i in range\(\d+\):\n    if i %', lambda n, v: [v - 1, v + 1, n[2], n[1] - v],
     lambda n, v: f'0부터 {n[1] - 1}까지 {n[2]}의 배수는 0을 넣어 {v}개예요.'),
    ('d_n_double_until', r'x = 1\nwhile x < \d+:\n', lambda n, v: [v // 2, v * 2, n[1], n[1] + 1],
     lambda n, v: f'{n[1]}보다 작은 동안 2배씩 키우면 {v}에서 멈춰요.'),
    ('d_n_len_times', r's = "[가-힣]+"\nv = len\(s\) \* \d+\n',
     lambda n, v: [n[0] * (n[0] - 1), n[0] * (n[0] + 1), n[0] * 2, n[0]],
     lambda n, v: f'글자가 {v // n[0]}개라서 {v // n[0]} × {n[0]} = {yo(v)}'),
    ('d_n_first_last', r'a = list\(range\(\d+\)\)\n', lambda n, v: [n[0], v - 1, n[0] + 1, 0],
     lambda n, v: f'마지막 값 {j(v, "과/와")} 첫 값 0을 더해서 {v} + 0 = {yo(v)}'),
    ('d_n_max_min', r'a = \[[^\]]*\]\nv = max', lambda n, v: [max(n), min(n), max(n) + min(n), abs(n[0] - n[4])],
     lambda n, v: f'가장 큰 수에서 가장 작은 수를 빼서 {max(n)} - {min(n)} = {yo(v)}'),
    ('d_n_floor_div', r'v = \d+ // \d+\n', lambda n, v: [v + 1, n[0] % n[1], n[0] - n[1], v - 1, n[1]],
     lambda n, v: f'{j(n[0], "을/를")} {j(n[1], "으로/로")} 나눈 몫만 남겨서 {yo(v)}'),
    ('d_n_even_sum', r's = 0\nfor x in \[',
     lambda n, v: [sum(n[1:6]) - v, sum(n[1:6]), max(n[1:6]), sum(n[1:6]) - max(n[1:6]), sum(n[1:5])],
     evens),
    ('d_n_dict_add', r'd = \{"a": \d+', lambda n, v: [n[0] - n[1], n[0], n[0] * 2, n[0] * n[1]],
     lambda n, v: f'a의 값과 b의 값을 더해서 {n[0]} + {n[1]} = {yo(v)}'),
    ('d_n_comprehension', r'a = \[i \* \d+ for i', lambda n, v: [n[0], n[0] * 3, n[0] + 2, n[0] * 4],
     lambda n, v: f'a[2]는 i가 2일 때 값이라 2 × {n[0]} = {yo(v)}'),
    ('d_h_nested_loop', r'c = 0\nfor i in range\(\d+\):\n    for j',
     lambda n, v: [n[1] + n[2], (n[1] - 1) * (n[2] - 1), (n[1] + 1) * (n[2] + 1), n[1] * n[1], n[2] * n[2]],
     lambda n, v: f'안쪽 반복 {n[2]}번이 {n[1]}번 되풀이돼서 {n[1]} × {n[2]} = {yo(v)}'),
    ('d_h_halving', r'n = \d+\nc = 0\nwhile n > 1', lambda n, v: [v - 1, v + 1, n[0] // 2, v * 2],
     lambda n, v: f'{j(n[0], "은/는")} 2를 {v}번 곱한 수라서 {v}번 나누면 1이 돼요.'),
    ('d_h_factorial', r'def f\(n\):', lambda n, v: [n[3] * (n[3] + 1) // 2, v // n[3], v * (n[3] + 1), n[3] ** 2],
     lambda n, v: product(n[3], v)),
    ('d_h_square_sum', r'v = sum\(\[i \* i for', lambda n, v: [v + n[0] ** 2, v - (n[0] - 1) ** 2, n[0] ** 2, n[0] * 2],
     lambda n, v: f'제곱을 모두 더해서 {" + ".join(str(i * i) for i in range(n[0]))} = {yo(v)}'),
    ('d_h_fibonacci', r'a, b = 0, 1\nfor i in range',
     lambda n, v: [round(v * 1.618), round(v / 1.618), n[2], round(v * 2.618)],
     lambda n, v: f'앞의 두 수를 더해 가는 규칙이라 {n[2]}번 뒤 a는 {yo(v)}'),
    ('d_h_recursive_sum', r'def g\(n\):', lambda n, v: [v - n[3], v + n[3] + 1, n[3] ** 2, n[3]],
     lambda n, v: f'{n[3]}부터 1까지 모두 더하는 함수라서 {yo(v)}'),
    ('d_h_sort_pick', r'a = \[[^\]]*\]\na.sort\(\)',
     lambda n, v: [n[1], *sorted(n[:5])],
     lambda n, v: f'작은 수부터 놓으면 2번째 값이 {yo(v)}'),
    ('d_h_odd_sum', r'v = 0\nfor i in range\(1, \d+\):',
     lambda n, v: [n[2] * (n[2] - 1) // 2 - v, n[2] * (n[2] - 1) // 2, v + n[2] - 1 + n[2] % 2 * 2,
                   (n[2] // 2 - 1) ** 2, (n[2] // 2 + 1) ** 2],
     lambda n, v: f'1부터 {n[2] - 1}까지 가운데 홀수만 더해서 {yo(v)}'),
    ('d_h_unique_count', r'a = \[[^\]]*\]\nv = len\(set', lambda n, v: [7, v + 1, v - 1, 7 - v, max(n)], uniq),
    ('d_h_double_minus', r'x = \d+\nfor i in range\(\d+\):\n    x = x \* 2 - 1',
     lambda n, v: [n[0] * 2 ** n[1], v * 2 - 1, (v + 1) // 2, n[0] * 2 ** n[1] - 1],
     lambda n, v: f'2배 하고 1 빼기를 {n[1]}번 되풀이하면 {j(v, "이/가")} 돼요.'),
]


# ---- v1 틀 (회사원) ----

def docs(n, v):
    if n[0] % n[1] == 0:
        return f'{n[0]} ÷ {n[1]} = {j(v, "이라/라")}서 딱 {v}일 걸려요.'
    return f'{v - 1}일이면 {(v - 1) * n[1]}장까지라 하루를 더해 {yo(f"{v}일")}'


def hour_minute(v):
    return f'{v // 60}시' + (f' {v % 60}분' if v % 60 else '')


def breakeven(n, v):
    f, m = n[0], n[2]
    if f % m == 0:
        return f'고정비를 1개에 남는 돈으로 나눠서 {num(f)} ÷ {m} = {yo(f"{num(v)}개")}'
    return f'{num(v - 1)}개로는 {num((v - 1) * m)}만 원뿐이라 1개 더 파는 {yo(f"{num(v)}개")}'


def team_average(n, v):
    total, people = n[0] * n[1] + n[2] * n[3], n[0] + n[2]
    tail = '약 ' if total * 10 % people else ''
    return f'점수를 모두 더한 {num(total)}점을 {people}명으로 나누면 {tail}{yo(f"{num(v)}점")}'


def pct(p):
    return num(p / 100)


OLD_OFFICE = [
    ('o_e_profit', r'매출 [\d,]+만 원, 비용', lambda n, v: [n[1], n[0] + n[1], v * 2, n[0]],
     lambda n, v: f'매출에서 비용을 빼서 {n[0]} - {n[1]} = {v}만 원이에요.'),
    ('o_e_meeting_end', r'시에 시작한', lambda n, v: [v + 30, v - 30, v + 60, v - 60, v + 90, v - 90, v + 120],
     lambda n, v: f'{n[0]}시에서 {n[1] // 60}시간{" 30분" if n[1] % 60 else ""}이 지나면 {yo(hour_minute(v))}'),
    ('o_e_discount', r'짜리 물건을', lambda n, v: [n[0] * n[1] // 100, n[0] - n[1], n[0] * (100 + n[1]) // 100, n[0]],
     lambda n, v: f'{n[1]}%인 {n[0] * n[1] // 100}만 원을 빼서 {n[0]} - {n[0] * n[1] // 100} = {v}만 원이에요.'),
    ('o_e_split_bill', r'회식비',
     lambda n, v: [n[0] - n[1], v * 2, n[0] // 3, n[1], n[0] // (n[1] - 1), n[0] // (n[1] + 1)],
     lambda n, v: f'사람 수로 나눠서 {n[0]} ÷ {n[1]} = {v}만 원이에요.'),
    ('o_e_days_needed', r'서류', lambda n, v: [v + 1, v - 1, v + 2, v - 2, v * 2, n[0] // 10], docs),
    ('o_e_stock_left', r'재고 \d+개 가운데', lambda n, v: [n[1], n[0] + n[1], v + 10, v - 10],
     lambda n, v: f'판 만큼 빼서 {n[0]} - {n[1]} = {v}개예요.'),
    ('o_e_round_trip', r'편도', lambda n, v: [n[0], n[0] * 3, n[0] * 3 // 2, n[0] * 4],
     lambda n, v: f'오가는 값이라 두 번 내서 {num(n[0])} × 2 = {num(v)}원이에요.'),
    ('o_e_unit_price', r'볼펜', lambda n, v: [n[0] * (n[1] - 1), n[0] * (n[1] + 1), n[0] + n[1] * 100, v * 10, n[0] * 2],
     lambda n, v: f'한 자루 값에 개수를 곱해서 {n[0]} × {n[1]} = {num(v)}원이에요.'),
    ('o_e_percent_people', r'직원', lambda n, v: [n[0] - v, n[1], v * 2, n[0] - n[1], v // 2],
     lambda n, v: f'{n[1]}%는 {j(pct(n[1]), "이라/라")}서 {n[0]} × {pct(n[1])} = {v}명이에요.'),
    ('o_e_total_hours', r'하루 \d+시간씩', lambda n, v: [v - n[0], v + n[0], n[0] + n[1], v + n[1], v - n[1]],
     lambda n, v: f'하루 {n[0]}시간씩 {n[1]}일이라 {n[0]} × {n[1]} = {v}시간이에요.'),
    ('o_n_growth_rate', r'작년 매출', lambda n, v: [n[0] * 100 // n[1], v + 100, 100, v // 2, v + 5, 33],
     lambda n, v: f'늘어난 {num(n[1] - n[0])}만 원을 작년과 견주면 '
     f'{num(n[1] - n[0])} ÷ {num(n[0])} = {pct(v)}, {v}%예요.'),
    ('o_n_team_total', r'팀원', lambda n, v: [n[0] * n[1], n[1] * n[2], n[0] * n[1] + n[2], v + n[1], v - n[1]],
     lambda n, v: f'사람 수, 하루 건수, 날수를 곱해서 {n[0]} × {n[1]} × {n[2]} = {v}건이에요.'),
    ('o_n_average', r'^점수', lambda n, v: [(max(n) + min(n)) // 2, *sorted(n)],
     lambda n, v: f'네 점수를 더한 {j(sum(n), "을/를")} 4로 나눠서 {v}점이에요.'),
    ('o_n_tax', r'세금이', lambda n, v: [n[1] * 9 // 10, n[1] + 10, n[1] * 12 // 10, n[1], n[1] // 10],
     lambda n, v: f'10%인 {n[1] // 10}만 원을 더해서 {num(n[1])} + {n[1] // 10} = {num(v)}만 원이에요.'),
    ('o_n_hour_minute', r'분은 몇 시간 몇 분', lambda n, v: [v + 60, v - 60, v + 20, v - 10, v - 120],
     lambda n, v: f'{n[0]} = 60 × {v // 60} + {j(v % 60, "이라/라")}서 '
     f'{v // 60}시간 {v % 60}분이에요.'),
    ('o_n_hotel_nights', r'숙박비', lambda n, v: [n[1] * n[2], (n[0] - 1) * n[2], n[0] + n[2], (n[1] + 1) * n[2]],
     lambda n, v: f'묵는 밤은 {n[0]}번이라 {n[2]} × {n[0]} = {v}만 원이에요.'),
    ('o_n_budget_used', r'^예산', lambda n, v: [100 - v, v * 2, v // 2, n[0] // n[1], v * 3 // 2],
     lambda n, v: f'{num(n[1])} ÷ {num(n[0])} = {j(pct(v), "이라/라")}서 {v}%예요.'),
    ('o_n_work_hours', r'시에 출근해', lambda n, v: [9, 10, 7, 11, 6],
     lambda n, v: f'회사에 있는 9시간에서 점심 1시간을 빼서 9 - 1 = {v}시간이에요.'),
    ('o_n_double_workers', r'똑같은 속도로', lambda n, v: [n[1] * 2, n[1], n[1] - n[0], v + 1],
     lambda n, v: f'사람이 2배면 시간은 절반이라 {n[1]} ÷ 2 = {v}시간이에요.'),
    ('o_n_yearly_saving', r'월급',
     lambda n, v: [n[0] * n[1] // 100, v // 2, n[0] * 12, n[0] * 12 - v, v * 10 // 12, v * 11 // 12],
     lambda n, v: f'한 달에 {n[0] * n[1] // 100}만 원씩이라 {n[0] * n[1] // 100} × 12 = {num(v)}만 원이에요.'),
    ('o_h_margin_price', r'이익률', lambda n, v: [n[0] * (100 + n[1]) // 100, n[0] * (100 - n[1]) // 100,
                                         n[0] * n[1] // 100, n[0] + n[1] * 100, n[0] * 100 // n[1]],
     lambda n, v: f'원가가 판매가의 {100 - n[1]}%라서 {num(n[0])} ÷ {pct(100 - n[1])} = {num(v)}원이에요.'),
    ('o_h_break_even', r'고정비', lambda n, v: [v - 1, v + 1, n[0] // (n[2] + 1), n[0] // (n[2] - 1), n[0] // 10,
                                         v * 2], breakeven),
    ('o_h_compound', r'복리', lambda n, v: [1000 + 20 * n[1], 1000 + 10 * n[1], 1000 + 30 * n[1],
                                       round(1000 * (1 + n[1] / 100) ** 3), 20 * n[1]],
     lambda n, v: f'이자에도 이자가 붙어 1,000 × {pct(100 + n[1])} × {pct(100 + n[1])} = {num(v)}만 원이에요.'),
    ('o_h_double_discount', r'다시', lambda n, v: [n[0] * (100 - n[1] - n[2]) // 100, n[0] * (100 - n[1]) // 100,
                                                 n[0] * (100 - n[2]) // 100, n[0] * (n[1] + n[2]) // 100, n[0] - v],
     lambda n, v: f'차례로 깎아서 {num(n[0])} × {pct(100 - n[1])} × {pct(100 - n[2])} = {num(v)}만 원이에요.'),
    ('o_h_team_average', r'A팀', lambda n, v: [
        (n[1] + n[3]) / 2, round((n[0] * n[3] + n[2] * n[1]) / (n[0] + n[2]), 1), n[1], n[3],
        round((n[1] + v) / 2, 1), round((n[3] + v) / 2, 1)], team_average),
    ('o_h_before_discount', r'할인 전 가격',
     lambda n, v: [n[1] * (100 + n[0]) // 100, n[1] + n[0], n[1] * 100 // (100 - 2 * n[0]),
                                              n[1] * (100 - n[0]) // 100, n[1] * n[0] // 100],
     lambda n, v: f'낸 돈이 원래 값의 {100 - n[0]}%라서 {num(n[1])} ÷ {pct(100 - n[0])} = {num(v)}만 원이에요.'),
    ('o_h_total_profit', r'이익은 모두', lambda n, v: [n[1] * n[2], n[0] * n[2], v * 2, v // 2, v * 10, v // 10],
     lambda n, v: f'1개에 {num(n[1] - n[0])}원 남아서 {num(n[1] - n[0])} × {n[2]} = {num(v)}원이에요.'),
    ('o_h_weighted_score', r'평가 점수', lambda n, v: [
        (n[2] + n[3]) / 2, round(n[3] * n[0] / 100 + n[2] * n[1] / 100, 1), n[2], n[3], round((n[2] + v) / 2, 1)],
     lambda n, v: f'{n[2]} × {pct(n[0])} + {n[3]} × {pct(n[1])} = {num(v)}점이에요.'),
    ('o_h_two_year_growth', r'2년 연속', lambda n, v: [n[1] * 2, n[1], n[1] * 3, v + 100, n[1] ** 2 // 100],
     lambda n, v: f'{pct(100 + n[1])} × {pct(100 + n[1])} = {pct(100 + v)}배라서 처음보다 {v}% 늘었어요.'),
    ('o_h_yearly_plan', r'구독', lambda n, v: [n[0] * 12, n[0] * 12 * n[3] // 100, v * 10 // 12, v * 11 // 12,
                                       n[0] * 10, n[0] * 12 - n[3] * 100],
     lambda n, v: f'{num(n[0])} × 12 × {pct(100 - n[3])} = {num(v)}원이에요.'),
]

NEGATIVE_OK = ('d_e_swap', 'd_e_step_by_step')


def answer_number(text):
    # 정답 글자를 수와 "수 → 보기 글자" 함수로 바꿔요. 시각과 시간은 분으로 바꿔서 다뤄요
    clock = re.fullmatch(r'(\d+)시(?: (\d+)분)?', text)
    if clock:
        return int(clock[1]) * 60 + int(clock[2] or 0), hour_minute
    span = re.fullmatch(r'(\d+)시간 (\d+)분', text)
    if span:
        return int(span[1]) * 60 + int(span[2]), lambda v: f'{v // 60}시간 {v % 60}분'
    match = re.fullmatch(r'(-?[\d,.]+)(.*)', text)
    value = float(match[1].replace(',', ''))
    show = plain if not match[2] else num
    return (int(value) if value == int(value) else value), lambda v: show(v) + match[2]


def old_item(q, table):
    body = q['text'].split('```\n')[1] if '```' in q['text'] else q['text']
    found = [t for t in table if re.search(t[1], body)]
    assert len(found) == 1, (q['id'], [t[0] for t in found])
    name, _, wrong, why = found[0]
    value, fmt = answer_number(next(t for m, t in q['options'] if m == 'x'))
    n, low = nums(body), 0 if name.startswith('d_') else 1
    if name == 'o_e_meeting_end':
        low = n[0] * 60 + 1
    return dict(text=q['text'], template=name, value=value, fmt=fmt, why=why(n, value),
                wrong=wrong(n, value), low=-99 if name in NEGATIVE_OK else low)


# ---- 새 틀 (개발자) ----

def repeat_text(word, k, tail):
    code = f'print("{word}" * {k} + "{tail}")'
    return choice(fence('다음 파이썬 코드를 실행하면 화면에 나오는 것은?', code), printed(code)[0],
                  [word * (k - 1) + tail, word * (k + 1) + tail, (word + tail) * k, f'{word}{k}{tail}'],
                  f'곱하기는 글자를 {k}번 이어 붙이고, 더하기는 끝에 글자를 붙여요.')


def true_expr(x, good, bad, why):
    return choice(fence('다음 파이썬 코드를 실행한 뒤 참(`True`)인 식은?', f'x = {x}'), good, bad, why)


def false_expr(x, good, bad, why):
    return choice(fence('다음 파이썬 코드를 실행한 뒤 거짓(`False`)인 식은?', f'x = {x}'), good, bad, why)


def blank_operator(a, sign, b, shown, name):
    v = run(f'v = {a} {sign} {b}', 'v')
    text = fence(f'결과 `v`가 {j(v, "이/가")} 되려면 빈칸(`___`)에 들어갈 기호는?', f'v = {a} ___ {b}')
    return choice(text, sign, [s for s in ('+', '-', '*', '//', '%') if s != sign],
                  f'{a} {shown} {b} = {j(v, "이라/라")}서 {name} 기호가 들어가요.')


def grade_chain(score, grade, why):
    bounds = ((90, '수'), (80, '우'), (70, '미'), (60, '양'))
    lines = [f'score = {score}']
    for i, (limit, name) in enumerate(bounds):
        lines += [f'{"elif" if i else "if"} score >= {limit}:', f'    print("{name}")']
    text = fence('다음 파이썬 코드를 실행하면 화면에 나오는 것은?', '\n'.join(lines + ['else:', '    print("가")']))
    return choice(text, grade, [g for g in '수우미양가' if g != grade], why)


def char_at(word, i):
    code = f's = "{word}"\nv = s[{i}]'
    return choice(fence(RESULT.format('v'), code), f'"{word[i]}"', [f'"{c}"' for c in word if c != word[i]],
                  f'번호는 0부터 세니 {j(f"s[{i}]", "은/는")} {i + 1}번째 글자인 {yo(chr(34) + word[i] + chr(34))}')


def append_len(first, added):
    code = '\n'.join([f'a = {first}', *(f'a.append({x})' for x in added), 'v = len(a)'])
    v = len(first) + len(added)
    return code_number(code, 'v', [len(first), added[-1], sum(first) + sum(added), len(added), v + 1, first[0]],
                       f'{len(first)}개에 {len(added)}개를 더 넣어서 {len(first)} + {len(added)} = {v}개예요.')


def dict_price(prices, pick, k):
    inside = (',\n' + ' ' * 9).join(f'"{name}": {price}' for name, price in prices)
    table = dict(prices)
    return code_number(f'price = {{{inside}}}\nv = price["{pick}"] * {k}', 'v',
                       [p * k for name, p in prices if name != pick] + [table[pick], sum(table.values())],
                       f'{pick} 값을 찾아 {k}번 더한 셈이라 {table[pick]} × {k} = {yo(table[pick] * k)}')


def loop_add(start, k, add):
    v = start + k * add
    return code_number(f'coin = {start}\nfor i in range({k}):\n    coin = coin + {add}', 'coin',
                       [v - add, v + add, k * add, (start + add) * k, start + add],
                       f'{add}씩 {k}번 더해서 {start} + {add} × {k} = {yo(v)}')


def error_line(lines, line, why):
    return choice(fence('다음 파이썬 코드에서 처음으로 오류가 나는 줄은?', '\n'.join(lines)), f'{line}번째 줄',
                  [f'{i}번째 줄' for i in range(1, 6) if i != line], why)


def not_printed(code, answer, why):
    words = re.findall(r'print\("([^"]+)"\)', code)
    return choice(fence('다음 파이썬 코드를 실행했을 때 화면에 안 나오는 말은?', code), answer,
                  [w for w in words if w != answer] + ['빠지는 말이 없어요'], why)


def default_arg(cost, a, b, other):
    v = cost * a + other * b
    return code_number(f'def pay(n, cost={cost}):\n    return n * cost\nv = pay({a}) + pay({b}, {other})', 'v',
                       [cost * (a + b), other * (a + b), cost * a, other * a + cost * b, other * b,
                                                    (cost + other) * b],
                       f'따로 안 적으면 {cost}이라서 {cost} × {a} + {other} × {b} = {yo(v)}')


def slice_text(word, i, k):
    shifted = word[i - 1:k] if i else word[1:k]
    wrong = [word[i:k + 1], word[i + 1:k + 1], word[i:k - 1], shifted]
    return choice(fence(RESULT.format('v'), f's = "{word}"\nv = s[{i}:{k}]'), f'"{word[i:k]}"',
                  [f'"{w}"' for w in wrong], f'번호 {i}부터 {k} 바로 앞까지라 {k - i}글자를 잘라요.')


def sql_pick(table, columns, rows, where, answer, why):
    lines = [' | '.join(columns), *(' | '.join(map(str, r)) for r in rows)]
    code = '\n'.join([*lines, '', f'SELECT {columns[0]} FROM {table}', f'WHERE {where};'])
    return choice(fence(f'표 {table}에서 아래 SQL로 고르면 나오는 이름은?', code), answer,
                  [r[0] for r in rows if r[0] != answer], why)


def binary(bits):
    v = int(bits, 2)
    parts = [str(2 ** i) for i, b in enumerate(reversed(bits)) if b == '1'][::-1]
    text = fence(RESULT.format('v') + ' (`int(글자, 2)`는 이진수로 읽어요)', f'v = int("{bits}", 2)')
    return number(text, v, '', [int(bits[::-1], 2), v + 2, v - 2, v * 2 + 1, bits.count('1')],
                  f'1이 있는 자리의 값을 더해서 {" + ".join(parts)} = {yo(v)}', 0, plain)


def blank_range(n):
    total = n * (n - 1) // 2
    text = fence(f'결과 `s`가 {j(total, "이/가")} 되려면 빈칸(`___`)에 들어갈 수는?',
                 's = 0\nfor i in range(___):\n    s = s + i')
    return number(text, n, '',
                  [n - 1, n + 1, total, n + 2, total // 2, n * 2], f'0부터 {n - 1}까지 더하면 {total}이라서 {j(n, "을/를")} 넣어요.',
                  1, plain)


def split_count(text, sep, name):
    v = len(text.split(sep))
    return code_number(f's = "{text}"\nv = len(s.split("{sep}"))', 'v', [v - 1, len(text), v + 1, len(text) - v + 1, 1],
                       f'{name} {v - 1}개를 기준으로 나누면 {yo(f"{v}조각")}')


def best_updates(values):
    best = [x for i, x in enumerate(values) if x > max([0, *values[:i]])]
    code = f'best = 0\nc = 0\nfor x in {values}:\n    if x > best:\n        best = x\n        c = c + 1'
    return code_number(code, 'c', [len(values), len(best) - 1, len(best) + 1, max(values), values[-1], 0],
                       f'가장 큰 수가 {j(", ".join(map(str, best)), "으로/로")} {len(best)}번 바뀌어요.')


def loop_break(values, limit):
    stop = next(i for i, x in enumerate(values) if x > limit)
    used = values[:stop]
    code = f's = 0\nfor x in {values}:\n    if x > {limit}:\n        break\n    s = s + x'
    return code_number(code, 's', [sum(values[:stop + 1]), sum(values) - values[stop], sum(values), values[0]],
                       f'{values[stop]}에서 멈추니 그 앞까지만 더해서 {" + ".join(map(str, used))} = {yo(sum(used))}')


def queue(values, new):
    return choice(fence(RESULT.format('q'), f'q = {values}\nq.pop(0)\nq.append({new})'), str(values[1:] + [new]),
                  [str(values[:-1] + [new]), str([new] + values[1:]), str(values + [new]), str([new] + values[:-1])],
                  f'맨 앞의 {j(values[0], "을/를")} 빼고 맨 뒤에 {j(new, "을/를")} 넣어요.')


def scale(code, answer, why):
    text = '다음 파이썬 코드에서 `n`을 10에서 20으로 바꾸면 `c`는 몇 배가 돼요?'
    return choice(fence(text, code), f'{answer}배', [f'{k}배' for k in (1, 2, 4, 8, 16) if k != answer], why)


def halving_range(top):
    left = [top >> i for i in range(top.bit_length())]
    code = (f'lo, hi, c = 1, {top}, 0\nwhile lo <= hi:\n    mid = (lo + hi) // 2\n'
            '    lo = mid + 1\n    c = c + 1')
    return code_number(code, 'c', [len(left) + 1, len(left) - 1, top // 2, top],
                       f'남은 수가 {j(", ".join(map(str, left)), "으로/로")} 줄어서 {len(left)}번 되풀이해요.')


def alias_copy(values, new):
    n = len(values)
    code = f'a = {values}\nb = a\nc = a[:]\nb.append({new})\nv = len(a) + len(c)'
    return code_number(code, 'v', [2 * n, 2 * n + 2, n + 1, n, new, sum(values) + new],
                       f'b는 a와 같은 목록이고 c는 사본이라 {n + 1} + {n} = {yo(2 * n + 1)}')


def sql_group(teams):
    names = sorted(set(teams))
    big = [t for t in names if teams.count(t) >= 2]
    return number(fence(f'표 member의 팀 값은 {", ".join(teams)}예요. 아래 SQL의 결과는 몇 줄이에요?',
                        'SELECT 팀, COUNT(*) FROM member\nGROUP BY 팀\nHAVING COUNT(*) >= 2;'), len(big), '줄',
                  [len(names), len(teams), sum(teams.count(t) for t in big), 1, 2],
                  f'2명 이상인 팀은 {", ".join(big)}뿐이라 {len(big)}줄이에요.')


def bit_operator(a, sign, b, why):
    v = run(f'v = {a} {sign} {b}', 'v')
    return code_number(f'v = {a} {sign} {b}', 'v', [a & b, a | b, a ^ b, a + b, a - b],
                       f'이진수 {a:04b}, {b:04b}에서 {why} {yo(v)}')


def gcd_loop(a, b):
    v = run(f'import math\nv = math.gcd({a}, {b})', 'v')
    return code_number(f'a, b = {a}, {b}\nwhile b > 0:\n    a, b = b, a % b', 'a', [b, a - b, v // 2, v * 2, 1],
                       f'나머지로 바꿔 가면 {j(a, "과/와")} {b}의 최대공약수 {v}만 남아요.')


def grid_column(rows, col):
    picked = [r[col] for r in rows]
    code = 'grid = [' + ',\n        '.join(map(str, rows)) + f']\nv = sum([row[{col}] for row in grid])'
    return code_number(code, 'v',
                       [sum(rows[0]), sum(rows[1]), sum(rows[0]) + sum(rows[1]), *picked,
                       *(sum(r[c] for r in rows) for c in range(3) if c != col)],
                       f'각 줄의 {col + 1}번째 수만 더해서 {" + ".join(map(str, picked))} = {yo(sum(picked))}')


def exception_flow(code, wrong, why):
    return choice(fence('다음 파이썬 코드를 실행하면 화면에 나오는 순서는?', code), ' → '.join(printed(code)),
                  [' → '.join(w) for w in wrong], why)


def slice_step(word, part, wrong, why):
    code = f's = "{word}"\nv = s[{part}]'
    return choice(fence(RESULT.format('v'), code), f'"{run(code, "v")}"', [f'"{w}"' for w in wrong], why)


def digit_sum(n):
    digits = [int(d) for d in str(n)]
    code = f'n = {n}\ns = 0\nwhile n > 0:\n    s = s + n % 10\n    n = n // 10'
    return code_number(code, 's', [len(digits), sum(digits[:-1]), sum(digits[1:]), digits[-1], sum(digits) + 10],
                       f'끝자리부터 한 자리씩 떼어 더해서 {" + ".join(map(str, digits[::-1]))} = {yo(sum(digits))}')


TRY = 'try:\n    print("A")\n    x = {}\n    print("B")\nexcept {}:\n    print("C")\n'
LOOP = 'for {} in range(n):\n'

NEW_DEV = {
    'easy': [
        ('d_e_repeat_text', repeat_text, [('하', 3, '!'), ('딩동', 2, '~'), ('야', 4, '호')]),
        ('d_e_true_expr', true_expr, [
            (5, 'x + 3 == 8', ['x - 2 > 6', 'x * 2 < 10', 'x != 5', 'x >= 6'], '5 + 3 = 8이라서 양쪽이 같다는 식이 참이에요.'),
            (8, 'x * 2 > 15', ['x + 2 == 9', 'x < 8', 'x - 1 != 7', 'x + 2 >= 11'], '8 × 2 = 16이라서 15보다 크다는 식이 참이에요.'),
            (12, 'x <= 12', ['x - 3 > 9', 'x + 6 == 17', 'x * 2 != 24', 'x < 4 * 3'], '12는 "12보다 작거나 같다"에 들어가서 참이에요.'),
        ]),
        ('d_e_blank_operator', blank_operator, [(3, '*', 4, '×', '곱하기'),
                                                 (12, '-', 5, '-', '빼기'), (8, '+', 6, '+', '더하기')]),
        ('d_e_grade_chain', grade_chain, [
            (72, '미', '72는 80보다 작고 70 이상이라 세 번째 조건에 걸려요.'),
            (85, '우', '85는 90보다 작고 80 이상이라 두 번째 조건에 걸려요.'),
            (64, '양', '64는 70보다 작고 60 이상이라 네 번째 조건에 걸려요.')]),
        ('d_e_char_at', char_at, [('무지개다리', 2), ('가을하늘빛', 1), ('봄비내린날', 3)]),
        ('d_e_append_len', append_len, [([3, 7], [5]), ([2, 4, 6], [8, 1]), ([9, 5], [1, 1])]),
        ('d_e_dict_price', dict_price, [
            ((('우유', 1200), ('빵', 1800), ('과자', 1500)), '빵', 2),
            ((('연필', 500), ('공책', 2000), ('자', 800)), '자', 3),
            ((('버스', 1500), ('택시', 4800), ('기차', 9000)), '버스', 4)]),
        ('d_e_loop_add', loop_add, [(1000, 3, 500), (200, 4, 100), (50, 5, 20)]),
        ('d_e_error_line', error_line, [
            (('a = 4', 'b = "3"', 'c = a + 2', 'd = a + b', 'e = b * 2'), 4, '4번째 줄은 숫자와 글자를 더하려고 해서 멈춰요.'),
            (('a = [5, 7]', 'b = a[1]', 'c = a[2]', 'd = len(a)', 'e = b + 1'), 3, '값이 2개뿐이라 3번째 줄의 a[2]를 찾을 수 없어요.'),
            (('a = 6', 'b = a - 6', 'c = a + b', 'd = b * 2', 'e = a // b'), 5, 'b가 0이라 5번째 줄에서 0으로 나누게 돼요.')]),
        ('d_e_not_printed', not_printed, [
            ('print("출발")\nif 3 > 5:\n    print("산")\nelse:\n    print("바다")\nprint("도착")', '산',
             '3 > 5는 거짓이라 if 쪽은 건너뛰고 else 쪽으로 가요.'),
            ('coin = 700\nif coin >= 1000:\n    print("과자")\nelse:\n    print("사탕")\nprint("계산")\nprint("안녕")', '과자',
             '700은 1000보다 작아서 if 쪽은 건너뛰고 else 쪽으로 가요.'),
            ('day = "토"\nprint("기상")\nif day == "토":\n    print("늦잠")\nelse:\n    print("출근")\nprint("아침밥")', '출근',
             'day가 "토"라서 if 쪽만 실행하고 else 쪽은 건너뛰어요.')]),
    ],
    'normal': [
        ('d_n_default_arg', default_arg, [(500, 3, 2, 300), (100, 4, 3, 200), (20, 5, 2, 50)]),
        ('d_n_slice', slice_text, [('무지개떡볶이', 1, 4), ('달빛아래산책', 0, 3), ('고양이와춤을', 2, 5)]),
        ('d_n_sql_where', sql_pick, [
            ('menu', ('이름', '값', '재고'),
             (('김밥', 3000, 0), ('라면', 4000, 5), ('만두', 5000, 3), ('우동', 6000, 0), ('국수', 4500, 2)),
             '값 <= 4000 AND 재고 > 0', '라면', '값이 4000 이하이면서 재고가 있는 것은 라면뿐이에요.'),
            ('room', ('이름', '자리', '빈방'),
             (('은하', 4, 1), ('바다', 8, 0), ('하늘', 10, 1), ('숲속', 12, 0), ('노을', 6, 1)),
             '자리 >= 8 AND 빈방 = 1', '하늘', '자리가 8개 이상이면서 비어 있는 방은 하늘뿐이에요.'),
            ('stock', ('이름', '수량', '값'),
             (('볼펜', 40, 500), ('공책', 15, 2000), ('지우개', 80, 300), ('가위', 8, 3000), ('풀', 30, 1000)),
             '수량 < 20 AND 값 < 2500', '공책', '수량이 20보다 적고 값이 2500보다 싼 것은 공책뿐이에요.')]),
        ('d_n_binary', binary, [('1011',), ('1101',), ('10110',)]),
        ('d_n_blank_range', blank_range, [(5,), (7,), (4,)]),
        ('d_n_split', split_count, [('사과,배,감,귤', ',', '쉼표'), ('월-화-수-목-금', '-', '붙임표(-)'), ('봄/가을/겨울', '/', '빗금')]),
        ('d_n_false_expr', false_expr, [
            (7, 'x > 3 and x < 7', ['x > 3 or x < 2', 'x % 2 == 1', 'not x == 8', 'x >= 7 and x < 9'],
             '7은 7보다 작지 않으니 and로 묶은 식도 거짓이에요.'),
            (10, 'x % 5 == 0 and x > 10', ['x // 3 == 3', 'x % 4 == 2', 'x > 8 or x == 1', 'x >= 10 and x != 11'],
             '10은 10보다 크지 않으니 and로 묶은 식도 거짓이에요.'),
            (4, 'not x < 5', ['x * x == 16', 'x % 2 == 0 or x > 9', 'x != 5 and x > 3', 'x // 4 == 1'],
             '4는 5보다 작아서 참이고, not을 붙이면 거짓이 돼요.')]),
        ('d_n_best_updates', best_updates, [([4, 9, 2, 11, 7],), ([3, 6, 4, 8, 9],), ([6, 5, 7, 3, 1],)]),
        ('d_n_break', loop_break, [([5, 8, 12, 3], 10), ([2, 6, 4, 9, 1], 8), ([7, 1, 15, 2], 12)]),
        ('d_n_queue', queue, [([1, 2, 3], 4), ([7, 5, 9], 2), ([4, 8, 6], 1)]),
    ],
    'hard': [
        ('d_h_scale', scale, [
            ('n = 10\nc = 0\n' + LOOP.format('i') + '    ' + LOOP.format('j') + '        c = c + 1', 4,
             '두 겹 반복이라 n이 두 배면 2 × 2 = 4배로 늘어요.'),
            ('n = 10\nc = 0\n' + LOOP.format('i') + '    c = c + 1\n' + LOOP.format('j') + '    c = c + 1', 2,
             '반복이 겹치지 않고 나란히 있어서 n처럼 2배만 늘어요.'),
            ('n = 10\nc = 0\n' + LOOP.format('i') + '    ' + LOOP.format('j') + '        ' + LOOP.format('k')
             + '            c = c + 1', 8, '세 겹 반복이라 n이 두 배면 2 × 2 × 2 = 8배로 늘어요.')]),
        ('d_h_halving_range', halving_range, [(15,), (31,), (100,)]),
        ('d_h_alias_copy', alias_copy, [([1, 2], 3), ([4, 5, 6], 7), ([9], 8)]),
        ('d_h_sql_group', sql_group, [(('가', '가', '나', '나', '나', '다'),), (('가', '나', '나', '다', '다', '라', '라'),),
                                      (('가', '나', '다', '다', '다', '라'),)]),
        ('d_h_bit_operator', bit_operator, [(12, '&', 10, '둘 다 1인 자리만 남기면'), (10, '|', 6, '하나라도 1인 자리를 모으면'),
                                            (13, '^', 6, '서로 다른 자리만 남기면')]),
        ('d_h_gcd', gcd_loop, [(24, 18), (35, 14), (40, 24)]),
        ('d_h_grid_column', grid_column, [([[1, 2, 3], [4, 5, 6]], 1),
                                           ([[3, 1, 4], [1, 5, 9]], 2), ([[2, 7, 1], [8, 2, 8]], 0)]),
        ('d_h_exception_flow', exception_flow, [
            (TRY.format('int("가")', 'ValueError') + 'print("D")', ['ABCD', 'AD', 'ABD', 'CD'],
             '글자 "가"는 숫자로 못 바꾸니 B를 건너뛰고 C로 가요.'),
            (TRY.format('int("7")', 'ValueError') + 'print("D")', ['ACD', 'ABCD', 'AD', 'BD'],
             '글자 "7"은 숫자로 바뀌어서 오류용 C만 건너뛰어요.'),
            (TRY.format('5 // 0', 'ZeroDivisionError') + 'finally:\n    print("D")', ['ABCD', 'AC', 'AD', 'CD'],
             '0으로 나눠서 C로 가고, finally의 D는 언제나 실행돼요.')]),
        ('d_h_slice_step', slice_step, [
            ('가나다라마바', '::2', ['나라바', '가나다', '가라', '다라마바'], '처음부터 한 글자씩 건너뛰며 뽑아요.'),
            ('토마토주스', '::-1', ['토마토주스', '스토토', '스주토', '주토마토'], '간격이 -1이라 끝에서부터 거꾸로 읽어요.'),
            ('하늘바다산들', '1::2', ['하바산', '늘바다산들', '늘바', '늘산'], '번호 1부터 한 글자씩 건너뛰며 뽑아요.')]),
        ('d_h_digit_sum', digit_sum, [(472,), (905,), (3816,)]),
    ],
}


# ---- 새 틀 (회사원) ----

WEEK = '월화수목금토일'


def change(price, k, paid):
    v = paid - price * k
    return number(f'{num(price)}원짜리 간식 {k}개를 사고 {num(paid)}원을 냈어요. 거스름돈은?', v, '원',
                  [paid - price, price * k, paid - price * (k - 1), paid - price * (k + 1), v + 1000],
                  f'낸 돈에서 간식값을 빼서 {num(paid)} - {num(price)} × {k} = {num(v)}원이에요.')


def weekday(day, k):
    v = WEEK[(WEEK.index(day) + k) % 7]
    wrong = [WEEK[(WEEK.index(v) + d) % 7] for d in (1, -1, 2, -2)]
    return choice(f'오늘은 {day}요일이에요. {k}일 뒤는 무슨 요일이에요?', f'{v}요일', [f'{w}요일' for w in wrong],
                  f'7일 뒤가 다시 {day}요일이라 {k - 7}일을 더 세면 {v}요일이에요.')


def top_month(counts):
    listed = ', '.join(f'{i}월 {c}개' for i, c in enumerate(counts, 1))
    best = counts.index(max(counts)) + 1
    return choice(f'판매량이 {listed}예요. 가장 많이 판 달은?', f'{best}월',
                  [f'{i}월' for i in range(1, 6) if i != best], f'{max(counts)}개를 판 {best}월이 가장 많아요.')


def meeting_minutes(h1, m1, h2, m2):
    before, v = h2 * 60 - h1 * 60 - m1, h2 * 60 + m2 - h1 * 60 - m1
    return number(f'{h1}시 {m1}분에 시작해 {h2}시 {m2}분에 끝난 회의는 몇 분 걸렸어요?', v, '분',
                  [v + 40, v - 10, v + 10, v - 40, v + 60, before, abs(m2 - m1) + 60],
                  f'{h2}시까지 {before}분, 그 뒤 {m2}분이라 {before} + {m2} = {v}분이에요.')


def boxes(size, k, loose):
    v = size * k + loose
    return number(f'한 상자에 {size}개씩 {k}상자, 낱개 {loose}개가 있으면 모두 몇 개예요?', v, '개',
                  [size * k, size + k + loose, size * (k + 1) + loose, size * (k - 1) + loose],
                  f'상자에 든 것과 낱개를 더해서 {size} × {k} + {loose} = {v}개예요.')


def duplex(pages, people):
    v = pages // 2 * people
    return number(f'{pages}쪽 자료를 양면으로 인쇄해 {people}명에게 한 부씩 주려면 종이는 몇 장 필요해요?', v, '장',
                  [pages * people, pages // 2, pages + people, v + people, v - people, v * 4],
                  f'양면이면 종이가 절반이라 {pages} ÷ 2 × {people} = {v}장이에요.')


def leave_days(total, used, half):
    v = total - used - half / 2
    return number(f'연차 {total}일 가운데 휴가로 {used}일, 반차로 {half}번을 썼어요. 남은 연차는? (반차는 0.5일)', v, '일',
                  [total - used - half, total - used, v + 1, v - 1, total - half],
                  f'{total} - {used} - 0.5 × {half} = {num(v)}일이에요.')


def branch_time(gap, word, home, there, wrong):
    how = f'에 {gap}시간을 더하면' if word == '빨라요' else f'에서 {gap}시간을 빼면'
    return choice(f'지사는 본사보다 {gap}시간 {word}. 본사가 {home}면 지사는 몇 시예요?', there, wrong,
                  f'본사 시각 {home}{how} {there}예요.')


def second_deadline(days):
    names = ('보고서', '견적서', '계약서', '회의록', '기획안')
    listed = ', '.join(f'{n} {d}일' for n, d in zip(names, days))
    order = sorted(zip(days, names))
    return choice(f'이번 달 마감이 {j(listed, "이에요/예요")}. 두 번째로 마감이 빠른 문서는?', order[1][1],
                  [n for n in names if n != order[1][1]],
                  f'{order[0][0]}일 {order[0][1]} 다음으로 {order[1][0]}일 {j(order[1][1], "이/가")} 빨라요.')


def shipping(price, k):
    total, fee, limit = price * k, 3000, 50000
    v = total if total >= limit else total + fee
    why = (f'{num(price)} × {k} = {num(total)}원이라 배송비를 안 내요.' if total >= limit
           else f'{num(limit)}원이 안 돼 배송비를 더해서 {num(total)} + {num(fee)} = {num(v)}원이에요.')
    return number(f'물건값이 {num(limit)}원 이상이면 배송비 {num(fee)}원이 무료예요. {num(price)}원짜리 {k}개를 사면 모두 얼마예요?',
                  v, '원', [total + fee, total, total - fee, price + fee, price * (k - 1), price * (k + 1)], why)


def ratio_gap(total, a, b):
    one = total // (a + b)
    return number(f'예산 {num(total)}만 원을 A팀과 B팀에 {j(f"{a}:{b}", "으로/로")} 나눠요. A팀은 B팀보다 얼마를 더 받아요?', one * (a - b), '만 원',
                  [one * a, one * b, total // 2, total // a, total * (a - b) // a],
                  f'A팀 몫에서 B팀 몫을 빼면 {one * a} - {one * b} = {one * (a - b)}만 원이에요.')


def progress(total, done, daily):
    left = total * (100 - done) // 100
    return number(f'{total}쪽 가운데 {done}%를 번역했어요. 하루 {daily}쪽씩 하면 며칠 더 걸려요?', left // daily, '일',
                  [total * done // 100 // daily, total // daily, left // daily + 1, left // daily - 1, left // 10],
                  f'남은 {left}쪽을 하루치로 나눠서 {left} ÷ {daily} = {left // daily}일이에요.')


def exchange(rate, dollars):
    v = rate * dollars
    return number(f'1달러를 {num(rate)}원으로 치면, 출장비 {dollars}달러는 몇 원이에요?', v, '원',
                  [v // 10, v * 10, v + rate * 10, v - rate * 10, 1000 * dollars, rate + dollars],
                  f'{num(rate)} × {dollars} = {num(v)}원이에요.')


def median(values):
    order = sorted(values)
    return number(f'다섯 사람이 처리한 건수가 {j(", ".join(map(str, values)), "이에요/예요")}. 작은 수부터 놓으면 가운데 값은?', order[2], '건',
                  [sum(values) // 5, values[2], *order],
                  f'{", ".join(map(str, order))}의 순서라서 3번째인 {order[2]}건이에요.')


def overtime(wage, extra):
    v = wage * 8 + wage * extra * 3 // 2
    return number(f'시급은 {num(wage)}원이고 연장 근무는 1.5배예요. 8시간 일하고 {extra}시간 더 일하면 하루에 얼마를 받아요?', v, '원',
                  [wage * (8 + extra), wage * 8, wage * (8 + extra) * 3 // 2, wage * extra * 3 // 2,
                  wage * 8 + extra * 1500],
                  f'{num(wage)} × (8 + {extra} × 1.5) = {num(v)}원이에요.')


def cheaper_shop(one, bundle, k):
    a, b = one * k, bundle * (k // 10)
    side, other, gap = ('A', 'B', b - a) if a < b else ('B', 'A', a - b)
    small = abs(one * 10 - bundle)
    return choice(f'A가게는 1개에 {num(one)}원, B가게는 10개 묶음에 {num(bundle)}원이에요. {k}개를 사면 어디가 얼마나 싸요?',
                  f'{side}가 {num(gap)}원 싸요', [f'{other}가 {num(gap)}원 싸요', f'{side}가 {num(small)}원 싸요',
                                              f'{other}가 {num(small)}원 싸요', '두 곳의 값이 같아요'],
                  f'A는 {num(a)}원, B는 {num(b)}원이라 {side}가 {num(gap)}원 싸요.')


def travel_time(speed, distance, answer, wrong, why):
    return choice(f'시속 {speed}km로 쉬지 않고 {distance}km를 가면 얼마나 걸려요?', answer, wrong, why)


def good_items(rate, count):
    bad = count * rate // 100
    return number(f'불량률이 {rate}%인 제품을 {num(count)}개 만들면 정상 제품은 몇 개예요?', count - bad, '개',
                  [bad, count - rate, count - bad * 2, count - bad + rate, count - bad * 10],
                  f'불량 {bad}개를 빼서 {num(count)} - {bad} = {num(count - bad)}개예요.')


def monthly_goal(goal, done, months):
    v = (goal - done) // months
    return number(f'올해 목표 {num(goal)}건 가운데 {num(done)}건을 했어요. 남은 {months}달에 똑같이 나누면 한 달에 몇 건이에요?', v, '건',
                  [goal - done, goal // 12, goal // months, done // months, (goal - done) // (months + 1)],
                  f'남은 건수를 달로 나눠서 ({num(goal)} - {num(done)}) ÷ {months} = {v}건이에요.')


def workday(day, k):
    v = WEEK[(WEEK.index(day) + k - 1) % 5]
    return choice(f'{day}요일을 1일째로 세면 {k}일째 근무일은 무슨 요일이에요? (토요일과 일요일은 쉬어요)', f'{v}요일',
                  [f'{w}요일' for w in WEEK[:5] if w != v], f'6일째가 다시 {day}요일이니 {k}일째는 {v}요일이에요.')


def plan_diff(a, b, k):
    pa, pb = a[0] + a[1] * k, b[0] + b[1] * k
    side, other, gap = ('갑', '을', pb - pa) if pa < pb else ('을', '갑', pa - pb)
    base = abs(a[0] - b[0])
    return choice(f'갑 요금은 월 {num(a[0])}원에 건당 {a[1]}원, 을 요금은 월 {num(b[0])}원에 건당 {b[1]}원이에요. 한 달에 {k}건이면?',
                  f'{side}이 {num(gap)}원 싸요', [f'{other}이 {num(gap)}원 싸요', f'{side}이 {num(base)}원 싸요',
                                              f'{other}이 {num(base)}원 싸요', '두 요금이 같아요'],
                  f'갑은 {num(pa)}원, 을은 {num(pb)}원이라 {side}이 {num(gap)}원 싸요.')


def recover(p):
    left = 100 - p
    v = p * 100 // left
    return number(f'매출이 {p}% 줄었어요. 줄기 전으로 돌아가려면 지금보다 몇 % 늘어야 해요?', v, '%', [p, left, v + 100, p * 2, v // 2, v - p],
                  f'100이던 매출이 {j(left, "이/가")} 됐으니 100 ÷ {left} = {num(100 / left)}배, 곧 {v}% 늘어야 해요.')


def together(a, b):
    whole = next(x for x in range(max(a, b), a * b + 1) if x % a == 0 and x % b == 0)
    v = whole // (whole // a + whole // b)
    return number(f'같은 일을 A는 혼자 {a}일, B는 혼자 {b}일에 끝내요. 둘이 함께 하면 며칠 걸려요?', v, '일',
                  [(a + b) // 2, a + b, abs(a - b), min(a, b) // 2, a, b],
                  f'일을 {j(whole, "으로/로")} 보면 {whole} ÷ ({whole // a} + {whole // b}) = {v}일이에요.')


def month_interest(loan, rate):
    v = loan * rate // 1200
    return number(f'{num(loan)}만 원을 연 {rate}% 이자로 빌렸어요. 원금이 그대로면 한 달 이자는? (1년 이자를 12로 나눠요)', v, '만 원',
                  [v * 12, v * 2, rate, v * 6, loan * rate // 1000, loan // 12],
                  f'{num(loan)} × {pct(rate)} ÷ 12 = {v}만 원이에요.')


def reorder(daily, days, spare):
    v = daily * days + spare
    return number(f'하루 {daily}개씩 팔리고, 주문하면 {days}일 뒤에 와요. 여유분 {spare}개를 남기려면 재고가 몇 개일 때 주문해요?', v, '개',
                  [daily * days, daily * days - spare, daily + spare, v + daily, v - daily],
                  f'기다리는 동안 팔릴 것에 여유분을 더해 {daily} × {days} + {spare} = {v}개예요.')


def point_percent(a, b):
    p, r = b - a, (b - a) * 100 // a
    wrong = [f'{p}%p, {p}%', f'{r}%p, {p}%', f'{p}%p, {(b - a) * 100 // b}%', f'{p}%p, {b}%']
    return choice(f'점유율이 {a}%에서 {b}%로 올랐어요. 몇 %p 올랐고, 비율로는 몇 % 늘었어요?', f'{p}%p, {r}%', wrong,
                  f'{b} - {a} = {p}%p 올랐고, {p} ÷ {a} = {j(pct(r), "이라/라")}서 {r}% 늘었어요.')


def commission(limit, low, high, sales):
    v = (limit * low + (sales - limit) * high) // 100
    return number(f'매출 {num(limit)}만 원까지는 {low}%, 넘는 부분은 {high}%를 수당으로 줘요. 매출 {num(sales)}만 원의 수당은?', v, '만 원',
                  [sales * high // 100, sales * low // 100, limit * low // 100, sales * (low + high) // 100],
                  f'{num(limit)} × {pct(low)} + {num(sales - limit)} × {pct(high)} = {v}만 원이에요.')


def funnel(visit, join, pay):
    v = visit * join * pay // 10000
    return number(f'방문자 {num(visit)}명 가운데 {join}%가 가입하고, 가입자의 {pay}%가 결제해요. 결제한 사람은 몇 명이에요?', v, '명',
                  [visit * join // 100, visit * pay // 100, v * 2, v // 2],
                  f'두 비율을 차례로 곱해서 {num(visit)} × {pct(join)} × {pct(pay)} = {v}명이에요.')


def mix_growth(a, up, down, wrong):
    b, v = 100 - a, (a * up - (100 - a) * down) // 100
    end = f'{abs(v)}% {"늘어요" if v > 0 else "줄어요"}'
    return choice(f'매출의 {a}%는 A상품, {b}%는 B상품이에요. A가 {up}% 늘고 B가 {down}% 줄면 전체 매출은?', end, wrong,
                  f'{a} × {pct(up)} - {b} × {pct(down)} = {j(v, "이라/라")}서 전체는 {end}.')


def critical_path(a, b, c, d):
    long = max(a + b, c)
    return number(f'A({a}일)가 끝나야 B({b}일)를 해요. C({c}일)는 A와 함께 시작해요. B와 C가 다 끝나면 D({d}일)를 해요. 모두 최소 며칠이에요?',
                  long + d, '일', [a + b + c + d, min(a + b, c) + d, long, a + b + c, a + c + d, max(a, b, c) + d],
                  f'함께 하는 일 중 긴 쪽이 {long}일이라 {long} + {d} = {long + d}일이에요.')


NEW_OFFICE = {
    'easy': [
        ('o_e_change', change, [(4500, 3, 20000), (3200, 2, 10000), (7000, 4, 50000)]),
        ('o_e_weekday', weekday, [('화', 9), ('금', 10), ('월', 13)]),
        ('o_e_top_month', top_month, [([52, 67, 48, 61, 59],), ([71, 64, 69, 75, 73],), ([88, 79, 90, 85, 91],)]),
        ('o_e_meeting_minutes', meeting_minutes, [(10, 40, 11, 25), (13, 50, 15, 10), (9, 15, 10, 50)]),
        ('o_e_boxes', boxes, [(24, 5, 7), (12, 8, 5), (30, 6, 14)]),
        ('o_e_duplex', duplex, [(12, 8), (10, 15), (14, 6)]),
        ('o_e_leave_days', leave_days, [(15, 6, 3), (16, 5, 4), (18, 7, 5)]),
        ('o_e_branch_time', branch_time, [
            (2, '빨라요', '오후 3시', '오후 5시', ['오후 1시', '오후 4시', '오후 2시', '오전 5시']),
            (3, '느려요', '오후 1시', '오전 10시', ['오후 4시', '오전 11시', '오후 10시', '오전 9시']),
            (4, '빨라요', '오전 10시', '오후 2시', ['오전 6시', '오후 1시', '오후 4시', '오전 2시'])]),
        ('o_e_second_deadline', second_deadline, [([12, 9, 15, 10, 20],),
                                                   ([8, 21, 5, 11, 18],), ([25, 17, 22, 14, 19],)]),
        ('o_e_shipping', shipping, [(12000, 3), (18000, 3), (24000, 2)]),
    ],
    'normal': [
        ('o_n_ratio_gap', ratio_gap, [(500, 3, 2), (800, 5, 3), (900, 2, 1)]),
        ('o_n_progress', progress, [(240, 60, 12), (300, 40, 15), (180, 50, 9)]),
        ('o_n_exchange', exchange, [(1300, 250), (1400, 120), (1250, 400)]),
        ('o_n_median', median, [([12, 7, 30, 9, 17],), ([40, 22, 25, 31, 92],), ([12, 5, 19, 6, 8],)]),
        ('o_n_overtime', overtime, [(12000, 2), (14000, 1), (20000, 3)]),
        ('o_n_cheaper_shop', cheaper_shop, [(900, 8500, 20), (700, 7200, 30), (1200, 11500, 40)]),
        ('o_n_travel_time', travel_time, [
            (80, 200, '2시간 30분', ['2시간 5분', '2시간 50분', '2시간 20분', '2시간 40분'],
             '200 ÷ 80 = 2.5시간이라 2시간 30분이에요.'),
            (60, 210, '3시간 30분', ['3시간 5분', '3시간 50분', '3시간 10분', '3시간 20분'],
             '210 ÷ 60 = 3.5시간이라 3시간 30분이에요.'),
            (90, 120, '1시간 20분', ['1시간 30분', '1시간 33분', '1시간 3분', '1시간 40분'],
             '1시간에 90km를 가고 남은 30km는 20분이라 1시간 20분이에요.')]),
        ('o_n_good_items', good_items, [(3, 400), (5, 600), (2, 1500)]),
        ('o_n_monthly_goal', monthly_goal, [(1200, 750, 3), (2000, 1360, 4), (900, 690, 2)]),
        ('o_n_workday', workday, [('수', 7), ('월', 8), ('금', 7)]),
    ],
    'hard': [
        ('o_h_plan_diff', plan_diff, [((180000, 400), (60000, 700), 500), ((180000, 400), (60000, 700), 250),
                                      ((150000, 300), (50000, 700), 300)]),
        ('o_h_recover', recover, [(50,), (60,), (75,)]),
        ('o_h_together', together, [(20, 30), (10, 15), (4, 12)]),
        ('o_h_month_interest', month_interest, [(2000, 6), (3600, 5), (1200, 8)]),
        ('o_h_reorder', reorder, [(40, 5, 60), (25, 8, 50), (30, 6, 45)]),
        ('o_h_point_percent', point_percent, [(40, 50), (10, 15), (25, 30)]),
        ('o_h_commission', commission, [(1000, 3, 5, 1600), (2000, 2, 4, 3000), (1000, 4, 6, 1500)]),
        ('o_h_funnel', funnel, [(8000, 5, 20), (12000, 10, 5), (5000, 8, 25)]),
        ('o_h_mix_growth', mix_growth, [
            (70, 20, 10, ['10% 늘어요', '11% 줄어요', '14% 늘어요', '17% 늘어요']),
            (60, 10, 20, ['2% 늘어요', '10% 줄어요', '8% 줄어요', '변하지 않아요']),
            (50, 30, 10, ['20% 늘어요', '10% 줄어요', '15% 늘어요', '40% 늘어요'])]),
        ('o_h_critical_path', critical_path, [(3, 4, 5, 1), (2, 3, 7, 2), (4, 4, 5, 3)]),
    ],
}


# ---- 파일 ----

def build(career, table, new, v1_questions):
    rng = random.Random(f'문제 은행 v2 {career}')
    out = []
    for level in LEVELS:
        items = [dict(old_item(q, table), id=q['id']) for q in v1_questions if q['difficulty'] == level]
        for name, make, rows in new[level]:
            items += [dict(make(*row), template=name, id=f'eq_{career[0]}_{level[0]}{len(items) + 1 + i:02d}')
                      for i, row in enumerate(rows)]
        out += [dict(q, difficulty=level) for q in items]
    balance([q for q in out if 'value' in q], rng)
    return [finish(q, rng) for q in out]


def render(career, title, questions):
    lines = [f'<!-- bank: exam | field: {career} | version: 2 -->', f'# {title} (v2)', '',
             '> `tools/content_gen/make_exam_v2.py`가 만든 파일이에요. 고칠 때는 스크립트를 고치고 다시 만들어요.',
             '> 모두 제안이에요. 형식과 버전 규칙은 [`../README.md`](../README.md).', '']
    for q in questions:
        lines += [f'### {q["id"]}', f'- 난이도: {q["difficulty"]}', f'- 틀: {q["template"]}', f'- 문제: {q["text"]}']
        lines += [f'- [{"x" if o == q["answer"] else " "}] {o}' for o in q['options']]
        lines += [f'- 해설: {q["why"]}', '']
    lines += ['## 변경 이력', '', '| 날짜 | 내용 |', '|---|---|',
              '| 2026-12-23 | v2: 틀과 해설을 더하고, 틀 30개·90문항을 새로 쓰고, v1 문항의 오답을 다시 고름 |']
    return '\n'.join(lines) + '\n'


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('v1_dir')
    parser.add_argument('v2_dir')
    parser.add_argument('--check', action='store_true')
    args = parser.parse_args()
    sys.path.insert(0, HERE)  # -I로 실행하면 이 폴더가 빠져 있어요
    from build_quiz_bank import parse_bank, read_text
    stale = 0
    for career, title, table, new in (('developer', '개발자 승진 시험·코딩 테스트 문제', OLD_DEV, NEW_DEV),
                                      ('office', '회사원 승진 시험 문제', OLD_OFFICE, NEW_OFFICE)):
        name = f'exam_{career}.md'
        old = parse_bank(read_text(f'{args.v1_dir}/{name}'))['questions']
        text = render(career, title, build(career, table, new, old))
        if args.check:
            same = read_text(f'{args.v2_dir}/{name}') == text
            stale += not same
            print(f'{name}: {"같음" if same else "스크립트 결과와 다름"}')
            continue
        os.makedirs(args.v2_dir, exist_ok=True)
        with open(f'{args.v2_dir}/{name}', 'w', encoding='utf-8') as f:
            f.write(text)
        print(f'{name}: {text.count("### ")}문항을 썼어요')
    sys.exit(1 if stale else 0)


if __name__ == '__main__':
    main()
