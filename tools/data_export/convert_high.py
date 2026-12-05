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

HIGH_AGES = (17, 19)  # 고1~고3 (스토리보드 SB-02)
BONUS = 20  # 학교별 시작 보너스 초안 (결정 314, 스토리보드 TBD-006)
START_BONUS = {
    'school_science_high': {'math_science': BONUS},
    'school_foreign_language_high': {'language': BONUS},
    'school_arts_high': {'art': BONUS},
    'school_vocational_high': {'technical': BONUS},
}
# convert_prototype.SLUGS에 없는 고교 선택지 이름 3개
EXTRA_SLUGS = {'여름방학 학원 특강': 'summer_academy_special', '대회 출전': 'contest', '알바': 'part_time'}


def slug(name):
    found = {**base.SLUGS, **EXTRA_SLUGS}
    if name not in found:
        sys.exit(f'id를 정할 수 없는 선택지예요: {name} (EXTRA_SLUGS에 추가하세요)')
    return found[name]


def choice_row(choice):
    row = {
        'id': f"choice_high_{slug(choice['name'])}",
        'category': choice['cat'],
        'stage': 'high',
        'slot': 'any',
        'title': choice['name'],
        'cost': {'money': choice['cost'] * base.MAN_WON},
        'effects': base.convert_effects(choice['eff']),
        'tendency': base.TENDENCY[choice['cat']],
        'weight': choice.get('weight', 1),
        'conditions': {'min_age': HIGH_AGES[0], 'max_age': HIGH_AGES[1]},
    }
    if 'earn' in choice:
        row['earn_money'] = round(choice['earn'] * base.MAN_WON)
    return row


def build_schools():
    # 입학 조건은 없어요 (C안). 회사 우대 조건은 졸업 판정용으로 그대로 둠 (결정 59·90)
    keys = ('id', 'name', 'requires', 'preferred_requires', 'start_bonus', 'bonus_text')
    rows = []
    for sid, name, _requires, preferred, text in base.SCHOOLS:
        rows.append(dict(zip(keys, (sid, name, {}, preferred, START_BONUS.get(sid, {}), text))))
    return {'schools': rows}


def build_rules(params):
    rules = base.build_rules(params)
    rules.update({'years': 3, 'elementary_years': 0, 'tendency_stage': 'high'})
    return rules


def main():
    if len(sys.argv) != 4:
        sys.exit('사용법: python3 -I convert_high.py <고교 params> <기본 params> <출력 폴더>')
    with open(sys.argv[1], encoding='utf-8') as f:
        high = json.load(f)
    with open(sys.argv[2], encoding='utf-8') as f:
        common = json.load(f)
    os.makedirs(sys.argv[3], exist_ok=True)
    base.write_json(sys.argv[3], 'choices.json', {'choices': [choice_row(c) for c in high['choices']]})
    base.write_json(sys.argv[3], 'schools.json', build_schools())
    base.write_json(sys.argv[3], 'prototype_rules.json', build_rules(common))


if __name__ == '__main__':
    main()
