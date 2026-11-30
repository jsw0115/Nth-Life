# 승진 시험·코딩 테스트 문제 은행과 면접 질문 초안을 만들어요 (결정 162, 171). 모두 제안이에요.
# 사용법: cd tools/content_gen && python3 -I make_question_bank.py ../../data/mvp_draft
# 개발자 문제는 코드를 실제로 실행해 정답을 구하고, 회사원 문제는 식으로 계산해요.
# 같은 시드를 써서 결과가 매번 같아요. 칸 이름은 docs/콘텐츠_목록.md 6장을 따라요.
# v2(결정 194): 진로·난이도마다 문항 틀을 5개에서 10개로 늘렸어요. 같은 틀은 30문항 가운데 3번 안팎(1~6번) 나와요.
import json
import os
import random
import sys

RNG = random.Random('문제 은행 v2')
PER_LEVEL = 30


def run(code, var):
    env = {}
    exec(code, env)  # 이 스크립트 안에서 만든 코드만 실행해요 (함수가 자기 자신을 부를 수 있게 한 dict를 씀)
    return env[var]


def dev_easy(i):
    a, b, c = RNG.randint(2, 9), RNG.randint(2, 9), RNG.randint(1, 5)
    kinds = [
        (f'x = {a}\nx = x + {b}', 'x'),
        (f'a = [{a}, {b}, {c}, {a + b}]\nv = a[{i % 4}]', 'v'),
        (f's = 0\nfor i in range({a}):\n    s = s + i', 's'),
        (f'x = {a} * {b} - {c}', 'x'),
        (f'x = {a}\nif x > {b}:\n    y = {c}\nelse:\n    y = {c + 10}', 'y'),
        (f'x = {a}\ny = {a + c}\nx, y = y, x\nv = x - y', 'v'),
        (f'a = [{a}, {b}, {c}]\nv = len(a) + a[0]', 'v'),
        (f'x = {a}\nx = x * 2\nx = x - {c}', 'x'),
        (f'v = ({a} + {b}) * {c}', 'v'),
        (f's = "ab" * {c}\nv = len(s)', 'v'),
    ]
    return kinds[i % len(kinds)]


def dev_normal(i):
    a, b = RNG.randint(10, 40), RNG.randint(3, 9)
    nums = RNG.sample(range(1, 30), 5)
    kinds = [
        (f'v = {a} % {b}', 'v'),
        (f'c = 0\nfor i in range({a}):\n    if i % {b} == 0:\n        c = c + 1', 'c'),
        (f'x = 1\nwhile x < {a}:\n    x = x * 2', 'x'),
        (f's = "{"가나다라마바사아자차"[:b]}"\nv = len(s) * {b}', 'v'),
        (f'a = list(range({b}))\nv = a[-1] + a[0]', 'v'),
        (f'a = {nums}\nv = max(a) - min(a)', 'v'),
        (f'v = {a} // {b}', 'v'),
        (f's = 0\nfor x in {nums}:\n    if x % 2 == 0:\n        s = s + x', 's'),
        (f'd = {{"a": {a}, "b": {b}}}\nv = d["a"] + d["b"]', 'v'),
        (f'a = [i * {b} for i in range(4)]\nv = a[2]', 'v'),
    ]
    return kinds[i % len(kinds)]


def dev_hard(i):
    a, b, k = RNG.randint(3, 7), RNG.randint(2, 6), RNG.randint(4, 6)
    nums = RNG.sample(range(1, 50), 5)
    dup = [RNG.randint(1, 5) for _ in range(7)]
    kinds = [
        (f'c = 0\nfor i in range({a}):\n    for j in range({b}):\n        c = c + 1', 'c'),
        (f'n = {2 ** (k + 4)}\nc = 0\nwhile n > 1:\n    n = n // 2\n    c = c + 1', 'c'),
        (f'def f(n):\n    if n <= 1:\n        return 1\n    return n * f(n - 1)\nv = f({k})', 'v'),
        (f'v = sum([i * i for i in range({a})])', 'v'),
        (f'a, b = 0, 1\nfor i in range({a + b}):\n    a, b = b, a + b\nv = a', 'v'),
        (f'def g(n):\n    if n == 0:\n        return 0\n    return n + g(n - 1)\nv = g({k + 3})', 'v'),
        (f'a = {nums}\na.sort()\nv = a[1]', 'v'),
        (f'v = 0\nfor i in range(1, {a + 6}):\n    if i % 2 == 1:\n        v = v + i', 'v'),
        (f'a = {dup}\nv = len(set(a))', 'v'),
        (f'x = {a}\nfor i in range({b}):\n    x = x * 2 - 1', 'x'),
    ]
    return kinds[i % len(kinds)]


def distractors(ans):
    pool = [ans + 1, ans - 1, ans + 2, ans * 2, ans - 2, ans + 10, ans // 2 if ans > 3 else ans + 3]
    out = []
    for p in pool:
        if p != ans and p not in out:
            out.append(p)
    return out[:3]


def dev_question(level, i, maker):
    code, var = maker(i)
    ans = run(code, var)
    text = f'다음 파이썬 코드를 실행한 뒤 `{var}`의 값은?\n```\n{code}\n```'
    return text, str(ans), [str(d) for d in distractors(ans)]


def ex(a, b):
    # 나눗셈 답이 정수로 딱 떨어질 때만 써요. 아니면 그 문항은 건너뛰어요
    if a % b:
        raise ValueError('나누어떨어지지 않음')
    return a // b


def half_up(x):
    # 소수 둘째 자리에서 반올림(0.05는 올림)해 첫째 자리까지 남겨요
    from decimal import Decimal, ROUND_HALF_UP
    return float(Decimal(str(x)).quantize(Decimal('0.1'), rounding=ROUND_HALF_UP))


def won(v):
    return f'{v:,}만 원'


def office_easy(i):
    a, b = RNG.randint(5, 20) * 10, RNG.randint(1, 4) * 10
    h, m = RNG.randint(9, 16), RNG.choice([30, 45, 60, 90, 120])
    p = RNG.choice([10, 20, 25, 50])
    n = RNG.randint(2, 6)
    pen, hrs, stock = RNG.randint(3, 9) * 100, RNG.randint(6, 9), RNG.randint(30, 90)
    meal, fare = RNG.randint(3, 9), RNG.randint(2, 9) * 1000
    kinds = [
        (f'매출 {won(a + b)}, 비용 {won(a)}이면 이익은?', won(b), [won(a), won(a + b * 2), won(b * 2)]),
        (f'{h}시에 시작한 {m}분 회의는 몇 시에 끝나요?', t_after(h, m), [t_after(h, m + 30), t_after(h, m - 15), t_after(h + 1, m)]),
        (f'{won(a)}짜리 물건을 {p}% 할인한 가격은?', won(ex(a * (100 - p), 100)), [won(a * p // 100), won(a - p), won(a * (100 - p // 2) // 100)]),
        (f'회식비 {won(meal * n)}을 {n}명이 똑같이 나누면 한 사람당 얼마예요?', won(meal),
         [won(meal * n - meal), won(meal + n), won(meal * 2)]),
        (f'서류 {a}장을 하루 {b}장씩 처리하면 며칠이 걸려요? (남는 장이 있으면 하루 더 걸려요)', f'{-(-a // b)}일', None),
        (f'재고 {stock}개 가운데 {n * 5}개를 팔면 남는 재고는 몇 개예요?', f'{stock - n * 5}개', None),
        (f'편도 교통비가 {fare:,}원이면 왕복 교통비는?', f'{fare * 2:,}원', None),
        (f'볼펜 한 자루가 {pen:,}원이에요. {n}자루를 사면 얼마예요?', f'{pen * n:,}원', None),
        (f'직원 {a}명 가운데 {p}%가 찬성했어요. 찬성한 사람은 몇 명이에요?', f'{ex(a * p, 100)}명', None),
        (f'하루 {hrs}시간씩 {n}일 일하면 모두 몇 시간이에요?', f'{hrs * n}시간', None),
    ]
    return kinds[i % len(kinds)]


def t_after(h, m):
    total = h * 60 + m
    hour, minute = total // 60, total % 60
    return f'{hour}시' if minute == 0 else f'{hour}시 {minute}분'


def office_normal(i):
    a = RNG.randint(4, 20) * 50
    r = RNG.choice([10, 20, 25, 40, 50])
    x, y, z = RNG.randint(2, 6), RNG.randint(3, 9), RNG.randint(2, 5)
    s = [RNG.randint(60, 100) for _ in range(4)]
    used, start = RNG.randint(1, 4) * a // 5, RNG.randint(8, 10)
    room, salary = RNG.randint(5, 15), RNG.randint(25, 50) * 10
    kinds = [
        (f'작년 매출 {won(a)}, 올해 {won(ex(a * (100 + r), 100))}이면 늘어난 비율은?', f'{r}%', [f'{r + 5}%', f'{r * 2}%', f'{100 + r}%']),
        (f'팀원 {x}명이 하루 {y}건씩 {z}일 처리하면 모두 몇 건이에요?', f'{x * y * z}건', [f'{x * y + z}건', f'{x + y * z}건', f'{x * y * z + y}건']),
        (f'점수 {s[0]}, {s[1]}, {s[2]}, {s[3]}의 평균은?', f'{ex(sum(s), 4)}점', None),
        (f'세금이 10%라고 할 때, 세금 전 가격이 {won(a)}인 물건의 세금 포함 가격은?', won(ex(a * 11, 10)), [won(a + 10), won(a * 9 // 10), won(a * 12 // 10)]),
        (f'{a + 30}분은 몇 시간 몇 분이에요?', f'{(a + 30) // 60}시간 {(a + 30) % 60}분', None),
        (f'{z}박 {z + 1}일 출장을 가요. 하룻밤 숙박비가 {won(room)}이면 숙박비는 모두 얼마예요?', won(room * z),
         [won(room * (z + 1)), won(room * (z - 1)), won(room + z)]),
        (f'예산 {won(a)} 가운데 {won(used)}을 썼어요. 예산의 몇 %를 썼어요?', f'{ex(used * 100, a)}%', None),
        (f'{start}시에 출근해 {start + 9}시에 퇴근하고, 점심시간 1시간을 빼면 일한 시간은?', '8시간', ['9시간', '7시간', '10시간']),
        (f'{x}명이 {y * 2}시간 걸리는 일을 {x * 2}명이 똑같은 속도로 하면 몇 시간 걸려요?', f'{y}시간', None),
        (f'월급 {won(salary)} 가운데 {r}%를 저축하면 1년(12달) 동안 모두 얼마를 모아요?', won(ex(salary * r * 12, 100)),
         [won(ex(salary * r, 100)), won(ex(salary * r * 6, 100)), won(salary * 12)]),
    ]
    return kinds[i % len(kinds)]


def office_hard(i):
    cost, r = RNG.randint(4, 20) * 1000, RNG.choice([20, 25, 50])
    fixed, price, var = RNG.randint(2, 9) * 1000, RNG.randint(5, 9), RNG.randint(1, 4)
    p, q = RNG.choice([10, 20]), RNG.choice([10, 20, 50])
    a, b = 2 + i % 4, 4 + i % 4
    sa, sb = RNG.randint(60, 80), RNG.randint(70, 95)
    avg = half_up((a * sa + b * sb) / (a + b))
    need = -(-fixed // (price - var))
    base = cost // 10
    sell, cnt, w1 = cost + RNG.randint(1, 5) * 500, RNG.randint(3, 9) * 10, RNG.choice([60, 70, 80])
    s1, s2, g = RNG.randint(60, 95), RNG.randint(60, 95), RNG.choice([10, 20, 50])
    total = half_up((s1 * w1 + s2 * (100 - w1)) / 100)
    sub = RNG.randint(1, 5) * 10000
    kinds = [
        (f'원가 {cost:,}원 상품을 판매가 대비 이익률 {r}%로 팔려면 판매가는?', f'{ex(cost * 100, 100 - r):,}원', None),
        (f'고정비가 {won(fixed)}이고 1개를 팔 때마다 {won(price - var)}이 남아요. 고정비를 모두 메우려면 최소 몇 개를 팔아야 해요?',
         f'{need:,}개', None),
        (f'{won(1000)}을 해마다 {p}% 이자(복리)로 2년 두면?', won(ex(1000 * (100 + p) ** 2, 10000)),
         [won(1000 + 2 * 10 * p), won(1000 * (100 + p) // 100), won(1000 * (100 + 3 * p) // 100)]),
        (f'{won(base)}짜리를 {p}% 할인한 뒤 다시 {q}% 할인한 가격은?', won(ex(base * (100 - p) * (100 - q), 10000)),
         [won(base * (100 - p - q) // 100), won(base * (100 - p) // 100), won(base * (100 - q) // 100)]),
        (f'A팀 {a}명의 평균이 {sa}점, B팀 {b}명의 평균이 {sb}점이에요. 두 팀 전체의 평균은? (소수 둘째 자리에서 반올림해 첫째 자리까지)',
         f'{avg:g}점', [f'{half_up((sa + sb) / 2):g}점', f'{half_up(avg + 1):g}점', f'{half_up(avg - 1):g}점']),
        (f'{p}% 할인해서 {won(ex(base * (100 - p), 100))}에 샀어요. 할인 전 가격은?', won(base),
         [won(ex(base * (100 - p), 100) + p), won(ex(base * (100 + p), 100)), won(base * 2)]),
        (f'원가 {cost:,}원인 상품을 {sell:,}원에 {cnt}개 팔면 이익은 모두 얼마예요?', f'{(sell - cost) * cnt:,}원', None),
        (f'평가 점수는 실적 {w1}%, 평판 {100 - w1}%로 계산해요. 실적 {s1}점, 평판 {s2}점이면 총점은? '
         f'(소수 둘째 자리에서 반올림해 첫째 자리까지)', f'{total:g}점',
         [f'{half_up((s1 + s2) / 2):g}점', f'{half_up(total + 1):g}점', f'{half_up(total - 1):g}점']),
        (f'매출이 2년 연속 해마다 {g}%씩 늘었어요. 처음보다 모두 몇 % 늘었어요?', f'{ex((100 + g) ** 2 - 10000, 100)}%',
         [f'{g * 2}%', f'{g}%', f'{g * 3}%']),
        (f'월 {sub:,}원 구독을 1년(12달) 치 한 번에 결제하면 {r}% 할인돼요. 1년 결제 금액은?',
         f'{ex(sub * 12 * (100 - r), 100):,}원', None),
    ]
    return kinds[i % len(kinds)]


def office_question(level, i, maker):
    text, ans, wrong = maker(i)
    return text, ans, wrong if wrong is not None else numeric_wrong(ans)


def numeric_wrong(ans):
    import re
    m = re.match(r'([\d,.]+)(.*)', ans)
    num, unit = float(m.group(1).replace(',', '')), m.group(2)
    out = []
    step = max(1, 10 ** (len(str(int(num))) - 2))  # 큰 값은 자릿수에 맞춰 오답 간격을 넓혀요
    for d in (step, -step, 2 * step, 10 * step):
        v = num + d
        s = f'{int(v):,}{unit}' if v == int(v) else f'{v:g}{unit}'
        if s != ans and s not in out:
            out.append(s)
    return out[:3]


MAKERS = {('developer', 'easy'): dev_easy, ('developer', 'normal'): dev_normal, ('developer', 'hard'): dev_hard,
          ('office', 'easy'): office_easy, ('office', 'normal'): office_normal, ('office', 'hard'): office_hard}


def build_exam():
    bank, seen = [], set()
    for (career, level), maker in MAKERS.items():
        n, i = 0, 0
        while n < PER_LEVEL:
            make = dev_question if career == 'developer' else office_question
            i += 1
            try:
                text, ans, wrong = make(level, i - 1, maker)
            except ValueError:
                continue
            if text in seen or len(set(wrong + [ans])) != 4:
                continue
            seen.add(text)
            n += 1
            options = wrong + [ans]
            RNG.shuffle(options)
            bank.append({'id': f'eq_{career[0]}_{level[0]}{n:02d}', 'career': career, 'difficulty': level,
                         'text': text, 'options': options, 'answer_index': options.index(ans)})
    return bank


INTERVIEW = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'interview_questions_source.json'),
                           encoding='utf-8'))


def check(bank):
    for q in bank:
        assert len(q['options']) == 4 and len(set(q['options'])) == 4, q['id']
        assert 0 <= q['answer_index'] < 4, q['id']
    for key in MAKERS:
        assert sum(1 for q in bank if (q['career'], q['difficulty']) == key) == PER_LEVEL, key
    assert len(INTERVIEW) == 30 and all(len(q['answers']) == 3 for q in INTERVIEW)
    assert all(sorted(a['style'] for a in q['answers']) == ['challenge', 'cooperation', 'stability'] for q in INTERVIEW)


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    bank = build_exam()
    check(bank)
    for name, data in (('exam_questions.json', bank), ('interview_questions.json', INTERVIEW)):
        with open(os.path.join(out, name), 'w', encoding='utf-8') as f:
            json.dump(data, f, ensure_ascii=False, indent=1)
    print(f'승진 시험·코딩 테스트 {len(bank)}문항, 면접 질문 {len(INTERVIEW)}개를 {out}에 썼어요')


main()
