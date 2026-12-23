# markdown 문제 은행(docs/quiz_bank/vN)을 검사해 게임용 JSON(data/quiz_bank/vN)을 만들어요 (결정 259, 261).
# 사용법: cd tools/content_gen && python3 -I build_quiz_bank.py ../../docs/quiz_bank/v1 ../../data/quiz_bank/v1
#         --check: 쓰지 않고, 저장된 JSON이 markdown과 같은지 확인해요.
# v2부터는 문항마다 해설(explanation)과 틀(template)이 있어야 해요 (고객 게시판 9·51).
# 오류가 하나라도 있으면 아무것도 쓰지 않고 종료 코드 1을 돌려줘요. JSON은 손으로 고치지 않아요.
import argparse
import json
import os
import re
import sys
from collections import Counter

HEADER = re.compile(r'<!-- bank: (\S+) \| field: (\S+) \| version: (\d+) -->')
OPTION = re.compile(r'^- \[(x| |challenge|cooperation|stability|none)\] (.*)$')
FIELD = re.compile(r'^- (난이도|진로|회사|문제|짝|대상|방해|틀|해설):\s?(.*)$')
KEYS = {'난이도': 'difficulty', '진로': 'career', '회사': 'company', '문제': 'text',
        '짝': 'pair', '대상': 'target', '방해': 'others', '틀': 'template', '해설': 'explanation'}
LEVELS = {'E': 'easy', 'N': 'normal', 'H': 'hard'}
STYLES = Counter(challenge=1, cooperation=1, stability=1, none=2)
GRADE_LEVEL = {'S': 'hard', 'A': 'hard', 'B': 'normal', 'C': 'normal', 'D': 'easy', 'E': 'easy'}
CAREERS = Counter(any=11, developer=10, office=9)
# 묶음마다 쓸 수 있는 칸. 여기에 없는 묶음은 난이도와 문제만 써요
FIELDS = {'style_interview': {'career', 'text'}, 'company_interview': {'company', 'difficulty', 'text'},
          'suneung_english': {'difficulty', 'pair'}, 'suneung_inquiry': {'target', 'others'}}
NO_OPTIONS = ('suneung_english', 'suneung_inquiry')
# v2에서 더한 칸. 수능과 고교 입시는 v1 그대로 쓰므로 v2 폴더에 없어요
V2_FIELDS = {'template', 'explanation'}
V2_BANKS = ('exam', 'major_interview', 'job_interview', 'company_interview', 'style_interview')
V2_EXAM_PER_LEVEL = 60
EXPLANATION_MAX = 60


def leveled(prefix):
    return rf'{prefix}-(?P<level>[ENH])-\d\d'


def spec(bank, field, ids, count, options=0, per_level=0):
    return dict(bank=bank, field=field, ids=ids, count=count, options=options, per_level=per_level)


# 파일 이름(확장자 없이) → 그 파일에 있어야 하는 것
SPECS = {
    **{f'major_{f}': spec('major_interview', f, leveled(f'IU-{p}'), 30, 5, 10)
       for f, p in (('engineering', 'ENG'), ('humanities', 'HUM'), ('arts', 'ART'), ('science', 'SCI'))},
    **{f'job_{f}': spec('job_interview', f, leveled(f'JI-{p}'), 30, 5, 10)
       for f, p in (('developer', 'DEV'), ('office', 'OFF'))},
    **{f'exam_{f}': spec('exam', f, rf'eq_{p}_(?P<level>[enh])\d\d', 90, 5, 30)
       for f, p in (('developer', 'd'), ('office', 'o'))},
    **{f'suneung_{f}': spec(f'suneung_{f}', f, leveled(f'SN-{p}'), 30, 4, 10)
       for f, p in (('korean', 'KOR'), ('math', 'MAT'))},
    'suneung_english': spec('suneung_english', 'english', leveled('SN-ENG'), 30, 0, 10),
    'suneung_inquiry': spec('suneung_inquiry', 'inquiry', r'SN-INQ-\d\d', 10),
    'company_interview': spec('company_interview', 'company', r'CI-(?P<grade>[SABCDE])-\d\d', 18, 5),
    'style_interview': spec('style_interview', 'style', r'iq_\d\d', 30, 5),
    'high_admission': spec('high_admission', 'none', r'(?!)', 0),
}

# v2에서 새로 생긴 직업의 파일이에요 (게시판 13). v1에는 없어요
V2_NEW_SPECS = {
    'exam_researcher': spec('exam', 'researcher', r'eq_r_(?P<level>[enh])\d\d', 180, 5, 60),
    'job_researcher': spec('job_interview', 'researcher', leveled('JI-RES'), 30, 5, 10),
    'exam_civil': spec('exam', 'civil', r'eq_c_(?P<level>[enh])\d\d', 180, 5, 60),
    'job_civil': spec('job_interview', 'civil', leveled('JI-CIV'), 30, 5, 10),
}


def specs_for(version):
    if version < 2:
        return SPECS
    specs = {name: dict(want) for name, want in SPECS.items() if want['bank'] in V2_BANKS}
    for want in specs.values():
        if want['bank'] == 'exam':
            want.update(per_level=V2_EXAM_PER_LEVEL, count=V2_EXAM_PER_LEVEL * len(LEVELS))
    return {**specs, **V2_NEW_SPECS}


def parse_bank(text):
    lines = text.splitlines()
    head = HEADER.match(lines[0]) if lines else None
    if not head:
        raise ValueError('첫 줄에 <!-- bank: … | field: … | version: N --> 머리가 없음')
    return dict(bank=head[1], field=head[2], version=int(head[3]), questions=parse_questions(lines[1:]))


def parse_questions(lines):
    # 코드 블록(```) 안의 줄은 모두 문제 본문이에요. '## 변경 이력'부터는 읽지 않아요
    questions, fenced, in_text = [], False, False
    for line in lines:
        if not fenced and line.strip() == '## 변경 이력':
            break
        if not fenced and line.startswith('### '):
            questions.append({'id': line[4:].strip(), 'options': []})
            in_text = False
        elif questions:
            in_text = read_line(questions[-1], line, fenced, in_text)
        fenced ^= line.lstrip().startswith('```')
    for q in questions:
        if 'text' in q:
            q['text'] = q['text'].strip()
    return questions


def read_line(q, line, fenced, in_text):
    # 한 줄을 읽고, 다음 줄도 문제 본문인지 돌려줘요
    option, field = OPTION.match(line), FIELD.match(line)
    if not fenced and option:
        q['options'].append((option[1], option[2].strip()))
        return False
    if not fenced and field:
        if KEYS[field[1]] in q:
            q.setdefault('repeated', []).append(field[1])
        q[KEYS[field[1]]] = field[2].strip()
        return field[1] == '문제'
    if in_text:
        q['text'] += '\n' + line
    elif line.strip():
        q.setdefault('stray', []).append(line.strip())
    return in_text


def load(md_dir):
    banks = []
    for name in sorted(os.listdir(md_dir)):
        if name.endswith('.md'):
            with open(os.path.join(md_dir, name), encoding='utf-8') as f:
                banks.append(dict(parse_bank(f.read()), file=name[:-3], folder=os.path.basename(md_dir)))
    return banks


def validate(banks):
    specs = specs_for(max((k['version'] for k in banks), default=1))
    found = {k['file'] for k in banks}
    errors = [f'{n}.md: 파일이 없음' for n in specs if n not in found]
    errors += [f'{n}.md: 정해지지 않은 파일' for n in sorted(found - set(specs))]
    ids = Counter(q['id'] for k in banks for q in k['questions'])
    errors += [f'{i}: ID 중복' for i, c in ids.items() if c > 1]
    for bank in banks:
        if bank['file'] in specs:
            errors += validate_bank(bank, specs[bank['file']])
    return errors


def validate_bank(bank, want):
    name, errors = bank['file'], []
    if (bank['bank'], bank['field']) != (want['bank'], want['field']):
        errors.append(f'{name}.md: 머리의 bank·field가 파일 이름과 다름')
    folder = re.fullmatch(r'v(\d+)', bank.get('folder', ''))
    if folder and int(folder[1]) != bank['version']:
        errors.append(f'{name}.md: 머리의 version이 폴더와 다름')
    if len(bank['questions']) != want['count']:
        errors.append(f'{name}.md: 문항 {len(bank["questions"])}개 (필요 {want["count"]}개)')
    for q in bank['questions']:
        found = shape_errors(q, want['bank'], bank['version']) + question_errors(q, want)
        errors += [f'{q["id"]}: {m}' for m in found + (v2_errors(q) if bank['version'] >= 2 else [])]
    return errors + [f'{name}.md: {m}' for m in count_errors(bank, want)]


def shape_errors(q, bank, version):
    # 변환하면 조용히 사라질 내용을 오류로 알려요
    errors = [f'읽지 못한 줄: {line[:30]}' for line in q.get('stray', [])]
    errors += [f'"{name}" 칸이 두 번 나옴' for name in q.get('repeated', [])]
    allowed = FIELDS.get(bank, {'difficulty', 'text'}) | {'id', 'options', 'stray', 'repeated'}
    allowed |= V2_FIELDS if version >= 2 else set()
    names = {key: name for name, key in KEYS.items()}
    errors += [f'이 묶음에서 쓸 수 없는 칸: {names[key]}' for key in sorted(set(q) - allowed)]
    if bank in NO_OPTIONS and q['options']:
        errors.append('보기를 쓰지 않는 묶음')
    return errors


def v2_errors(q):
    errors, why = [], q.get('explanation', '')
    if not re.fullmatch(r'[a-z0-9_]+', q.get('template', '')):
        errors.append('틀이 없거나 소문자·숫자·밑줄이 아님')
    if not why.endswith('요.') or '요. ' in why:
        errors.append('해설은 해요체 한 문장')
    if len(why) > EXPLANATION_MAX:
        errors.append(f'해설 {len(why)}자 (최대 {EXPLANATION_MAX}자)')
    return errors


def question_errors(q, want):
    match = re.fullmatch(want['ids'], q['id'])
    if not match:
        return ['ID 형식이 다름']
    if want['bank'] == 'suneung_inquiry':
        return inquiry_errors(q)
    if want['bank'] == 'style_interview':
        return style_errors(q)
    errors = level_errors(q, match.groupdict())
    if want['bank'] == 'suneung_english':
        pair = [p.strip() for p in q.get('pair', '').split('=')]
        return errors + ([] if len(pair) == 2 and all(pair) else ['짝 형식은 "낱말 = 뜻"'])
    return errors + choice_errors(q, want['options'])


def level_errors(q, groups):
    level = q.get('difficulty')
    if level not in LEVELS.values():
        return ['난이도는 easy·normal·hard']
    if 'level' in groups and LEVELS[groups['level'].upper()] != level:
        return ['ID의 난이도 글자와 난이도가 다름']
    if 'grade' in groups:
        if q.get('company') != groups['grade']:
            return ['회사 등급이 ID와 다름']
        if GRADE_LEVEL[groups['grade']] != level:
            return [f'{groups["grade"]}급 회사 문제의 난이도는 {GRADE_LEVEL[groups["grade"]]}']
    return []


def option_errors(q, count):
    texts = [t for _, t in q['options']]
    errors = [] if q.get('text') else ['문제 본문이 없음']
    if len(texts) != count:
        errors.append(f'보기 수 {len(texts)}개 (필요 {count}개)')
    if len(set(texts)) != len(texts) or '' in texts:
        errors.append('중복 보기 또는 빈 보기')
    return errors


def choice_errors(q, count):
    marks = [m for m, _ in q['options']]
    errors = option_errors(q, count)
    if marks.count('x') != 1 or any(m not in ('x', ' ') for m in marks):
        errors.append('정답 [x]는 정확히 1개, 나머지는 [ ]')
    return errors


def style_errors(q):
    errors = option_errors(q, 5)
    if Counter(m for m, _ in q['options']) != STYLES:
        errors.append('성향은 challenge·cooperation·stability 1개씩, none 2개')
    return errors if q.get('career') in CAREERS else errors + ['진로는 any·developer·office']


def inquiry_errors(q):
    others = split_others(q)
    if not q.get('target') or len(set(others)) != len(others) or len(others) < 2:
        return ['대상 1개와 서로 다른 방해 2개 이상이 필요']
    return ['방해에 대상이 들어 있음'] if q['target'] in others else []


def split_others(q):
    return [o.strip() for o in q.get('others', '').split(',') if o.strip()]


def count_errors(bank, want):
    qs, errors = bank['questions'], []
    if want['per_level']:
        levels = Counter(q.get('difficulty') for q in qs)
        errors += [f'{lv} {levels[lv]}개 (필요 {want["per_level"]}개)'
                   for lv in LEVELS.values() if levels[lv] != want['per_level']]
    per_company = Counter(dict.fromkeys('SABCDE', 3))
    if want['bank'] == 'company_interview' and Counter(q.get('company') for q in qs) != per_company:
        errors.append('회사마다 3문항이어야 함')
    if want['bank'] == 'style_interview' and Counter(q.get('career') for q in qs) != CAREERS:
        errors.append('진로는 any 11, developer 10, office 9')
    texts = Counter(q['text'] for q in qs if q.get('text'))
    errors += [f'같은 문제가 {c}번: {t[:30]}' for t, c in texts.items() if c > 1]
    if want['bank'] == 'suneung_english':
        parts = [p.strip() for q in qs for p in q.get('pair', '').split('=')]
        errors += ['같은 낱말이나 뜻이 두 번 나옴'] if len(set(parts)) != len(parts) else []
    return errors


def question_json(q, bank):
    extra = {'explanation': q['explanation'], 'template': q['template']} if bank['version'] >= 2 else {}
    return {**base_json(q, bank), **extra}


def base_json(q, bank):
    kind = bank['bank']
    if kind == 'suneung_inquiry':
        return {'id': q['id'], 'target': q['target'], 'others': split_others(q)}
    if kind == 'style_interview':
        answers = [{'text': t, 'style': m} for m, t in q['options']]
        return {'id': q['id'], 'career': q['career'], 'text': q['text'], 'answers': answers}
    if kind == 'suneung_english':
        word, meaning = (p.strip() for p in q['pair'].split('='))
        return {'id': q['id'], 'difficulty': q['difficulty'], 'word': word, 'meaning': meaning}
    extra = {'company': q.get('company')} if kind == 'company_interview' else {}
    if kind in ('exam', 'job_interview'):
        extra = {'career': bank['field']}
    return {'id': q['id'], **extra, 'difficulty': q['difficulty'], 'text': q['text'],
            'options': [t for _, t in q['options']], 'answer_index': [m for m, _ in q['options']].index('x')}


def to_json(bank):
    return {'bank': bank['bank'], 'field': bank['field'], 'version': bank['version'],
            'questions': [question_json(q, bank) for q in bank['questions']]}


def render(bank):
    return json.dumps(to_json(bank), ensure_ascii=False, indent=1) + '\n'


def read_text(path):
    if not os.path.exists(path):
        return None
    with open(path, encoding='utf-8') as f:
        return f.read()


def write_or_compare(banks, json_dir, check):
    outputs = {f'{k["file"]}.json': render(k) for k in banks}
    if check:
        stale = [n for n, t in outputs.items() if read_text(os.path.join(json_dir, n)) != t]
        present = os.listdir(json_dir) if os.path.isdir(json_dir) else []
        return stale + [n for n in present if n.endswith('.json') and n not in outputs]
    os.makedirs(json_dir, exist_ok=True)
    for name, text in outputs.items():
        with open(os.path.join(json_dir, name), 'w', encoding='utf-8') as f:
            f.write(text)
    return []


def build(md_dir, json_dir, check):
    banks = load(md_dir)
    errors = validate(banks)
    if not errors:
        errors = [f'{n}: markdown과 다름' for n in write_or_compare(banks, json_dir, check)]
    for error in errors:
        print(error)
    total = sum(len(k['questions']) for k in banks)
    print(f'파일 {len(banks)}개, 문항 {total}개, 오류 {len(errors)}개')
    return 1 if errors else 0


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('md_dir')
    parser.add_argument('json_dir')
    parser.add_argument('--check', action='store_true')
    args = parser.parse_args()
    sys.exit(build(os.path.normpath(args.md_dir), args.json_dir, args.check))


if __name__ == '__main__':
    main()
