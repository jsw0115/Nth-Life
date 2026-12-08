# 고교 3년 게임 데이터 만들기 (결정 314: 초·중 없이 고1부터 시작)
# 사용법: python3 -I convert_high.py <고교 params> <기본 params(v2)> <출력 폴더>
# 예: python3 -I convert_high.py ../prototype_sim/params_high_draft_v4.json \
#       ../prototype_sim/params_draft_v2.json ../../data/prototype_high
# convert_prototype.py의 규칙(효과 변환, 성향, 능력치 순서)을 가져다 써요. 입력 파일은 바꾸지 않아요.
import json
import os
import sys

# -I로 돌려도 같은 폴더의 convert_prototype을 읽도록 경로를 직접 더함
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import convert_prototype as base  # noqa: E402
import university_choices as univ_choices  # noqa: E402
import jobprep_choices  # noqa: E402
import work_choices  # noqa: E402

HIGH_AGES = (17, 19)  # 고1~고3 (스토리보드 SB-02)
# 학교 6종 (결정 316). 입학금은 원, 시작 돈에서 한 번 내요. 상승률은 한 해마다 rate씩 쌓여요 (고1 rate, 고2 2×rate, 고3 3×rate).
# 대학 합격률 가산(college_bonus)은 대학 시스템이 없어서 글자로만 보여요 (확인 필요). 모든 수치는 초안이에요.
LEARN = ['language', 'math_science', 'coding', 'technical']
SCHOOLS = [
    # id, 이름, 입학금(원), 상승률, 상승 능력치, 대학 가산(계열, %), 회사 우대, 안내 글자
    ('school_general_high', '일반고', 0, 0.01, base.ABILITIES, ('', 0), {}, '모든 능력치 +1%/년'),
    ('school_science_high', '과학고', 1500000, 0.02, ['math_science'], ('science', 3), {},
     '수리·과학 +2%/년 · 이과 대입 +3%'),
    ('school_gifted_high', '영재고', 3000000, 0.02, LEARN, ('science', 5), {},
     '학습 능력치 +2%/년 · 이과 대입 +5%'),
    ('school_foreign_language_high', '외고', 1500000, 0.02, ['language'], ('humanities', 3), {},
     '언어 +2%/년 · 문과 대입 +3%'),
    ('school_arts_high', '예체능고', 2000000, 0.01, ['art', 'sports'], ('arts', 3), {},
     '미술·운동 +1%/년 · 예체능 대입 +3%'),
    ('school_vocational_high', '취업학교', 0, 0.02, ['technical'], ('', 0), {'technical': 70},
     '기술 +2%/년 · 고졸 취업 루트'),
]
# 시작 돈: 집안 형편 1~5단계 (원). 입학금을 못 내는 학교는 못 골라요 (결정 316)
START_MONEY = [1000000, 1500000, 2000000, 3000000, 4000000]
# convert_prototype.SLUGS에 없는 고교 선택지 이름 3개
EXTRA_SLUGS = {'여름방학 학원 특강': 'summer_academy_special', '대회 출전': 'contest', '알바': 'part_time'}
# 대학에서만 나오는 선택지. 입력 params에는 남아 있지만 고교 데이터로는 내보내지 않아요 (결정 320)
COLLEGE_ONLY = ('알바',)


def slug(name):
    found = {**base.SLUGS, **EXTRA_SLUGS}
    if name not in found:
        sys.exit(f'id를 정할 수 없는 선택지예요: {name} (EXTRA_SLUGS에 추가하세요)')
    return found[name]


def choice_id(choice, stage):
    if stage == 'work':
        return f"choice_work_{choice['slug']}"
    if stage == 'jobprep':
        return f"choice_job_{choice['slug']}"
    if stage == 'university':
        return f"choice_univ_{choice['slug']}"
    return f"choice_high_{slug(choice['name'])}"


def choice_row(choice, stage='high'):
    univ = stage == 'university'
    ages = {'work': work_choices.WORK_AGES, 'jobprep': jobprep_choices.JOBPREP_AGES}.get(
        stage, univ_choices.UNIV_AGES if univ else HIGH_AGES)
    row = {
        'id': choice_id(choice, stage),
        'category': choice['cat'],
        'stage': stage,
        'slot': 'any',
        'title': choice['name'],
        'cost': {'money': choice['cost'] * base.MAN_WON},
        'effects': base.convert_effects(choice['eff']),
        'tendency': base.TENDENCY[choice['cat']],
        'weight': choice.get('weight', 1),
        'conditions': {'min_age': ages[0], 'max_age': ages[1]},
    }
    if 'earn' in choice:
        row['earn_money'] = round(choice['earn'] * base.MAN_WON)
    return row


def build_schools():
    # 입학 조건(requires)은 없어요 (C안). 회사 우대 조건은 졸업 판정용으로 그대로 둠 (결정 59·90)
    rows = []
    for sid, name, tuition, rate, abilities, college, preferred, text in SCHOOLS:
        rows.append({
            'id': sid, 'name': name, 'requires': {}, 'preferred_requires': preferred,
            'tuition': tuition,
            'growth': {'rate': rate, 'abilities': list(abilities)},
            'college_bonus': {'track': college[0], 'percent': college[1]},
            'bonus_text': text,
        })
    return {'schools': rows}


def build_rules(params):
    rules = base.build_rules(params)
    rules.update({'years': 3, 'elementary_years': 0, 'tendency_stage': 'high', 'start_money_by_tier': START_MONEY,
                  'slots_per_year': 4})  # 한 해 4칸 (결정 385)
    return rules


def main():
    if len(sys.argv) != 4:
        sys.exit('사용법: python3 -I convert_high.py <고교 params> <기본 params> <출력 폴더>')
    with open(sys.argv[1], encoding='utf-8') as f:
        high = json.load(f)
    with open(sys.argv[2], encoding='utf-8') as f:
        common = json.load(f)
    os.makedirs(sys.argv[3], exist_ok=True)
    rows = [choice_row(c) for c in high['choices'] if c['name'] not in COLLEGE_ONLY]
    rows += [choice_row(c, 'university') for c in univ_choices.UNIVERSITY_CHOICES]
    rows += [choice_row(c, 'jobprep') for c in jobprep_choices.JOBPREP_CHOICES]
    rows += [choice_row(c, 'work') for c in work_choices.WORK_CHOICES]
    base.write_json(sys.argv[3], 'choices.json', {'choices': rows})
    base.write_json(sys.argv[3], 'schools.json', build_schools())
    base.write_json(sys.argv[3], 'prototype_rules.json', build_rules(common))


if __name__ == '__main__':
    main()
