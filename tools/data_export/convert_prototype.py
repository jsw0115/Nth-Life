# 프로토타입 수치 초안(시뮬레이터 형식) → 게임 데이터 형식(프로토타입 명세 10장) 변환
# 사용법: python3 -I convert_prototype.py <params 파일> <출력 폴더>
# 예: python3 -I convert_prototype.py ../prototype_sim/params_draft_v2.json ../../data/prototype
# 표준 라이브러리만 써요. 입력 파일은 바꾸지 않아요.
import json
import os
import sys

ABILITIES = ['language', 'math_science', 'coding', 'art', 'technical', 'sports']
MAN_WON = 10000  # 시뮬레이터 비용·용돈 단위(만 원) → 게임 데이터 단위(원)

# 학교 단계별 나이 (프로토타입 명세 2장: 초1~중3, 8~16세)
STAGES = {
    'elem': ('elementary', 8, 13),
    'mid': ('middle', 14, 16),
}

# 계열 → 성향 이동 방향 (결정 44, 수치 초안 7장. 예체능은 성향을 움직이지 않음, 결정 54)
TENDENCY = {'study': 'diligent', 'play': 'free', 'arts': ''}

# 화면 이름 → id 뒷부분 (id 규칙: choice_<단계>_<이름>, 프로토타입 명세 10-1 예시를 따름)
SLUGS = {
    '독서': 'reading',
    '영어 학원': 'english_academy',
    '과학 학원': 'science_academy',
    '문제집': 'workbook',
    '독서실': 'study_room',
    '코딩 교실': 'coding_class',
    '실습 체험': 'hands_on_practice',
    '자격증 공부': 'certificate_study',
    '고교 입시 준비': 'high_school_prep',
    '친구랑 놀기': 'play_with_friends',
    '집에서 쉬기': 'rest_at_home',
    '반려동물 키우기': 'raise_pet',
    '코딩 동아리': 'coding_club',
    '미술 동아리': 'art_club',
    '운동 동아리': 'sports_club',
    '운동': 'exercise',
    '미술 레슨': 'art_lesson',
    '미술 도구로 그리기': 'draw_with_art_tools',
    '헬스장': 'gym',
}

# 학교 입학 조건: tools/prototype_sim/sim.py의 SCHOOL 상수와 같은 값 (바꾸면 둘 다, 프로토타입 명세 8장도 함께 고침) (기획서 5-2 예시 수치, 결정 59)
# 일반고는 조건 없음(결정 45). 취업학교 회사 우대 기준 기술 70은 결정 12. 과학고 문구는 결정 112.
SCHOOLS = [
    ('school_general_high', '일반고', {}, {}, '가장 무난한 루트'),
    ('school_science_high', '과학고', {'math_science': 80}, {}, '공대·자연과학 보너스'),
    ('school_foreign_language_high', '외고·국제고', {'language': 80}, {}, '인문 계열, 해외 이벤트'),
    ('school_arts_high', '예술고', {'art': 80}, {}, '예체능 계열'),
    ('school_vocational_high', '취업학교', {'technical': 50}, {'technical': 70},
     '고졸 취업 루트, 대학 진학도 가능'),
]


def convert_effects(eff):
    return {('highest_ability' if k == 'top' else k): v for k, v in eff.items()}


def stage_rows(choice):
    if choice['name'] not in SLUGS:
        sys.exit(f"SLUGS에 id가 없는 선택지예요: {choice['name']} (이 파일의 SLUGS에 추가하세요)")
    stages = ['elem', 'mid'] if choice['stage'] == 'both' else [choice['stage']]
    for stage in stages:
        name, min_age, max_age = STAGES[stage]
        yield {
            'id': f"choice_{stage}_{SLUGS[choice['name']]}",
            'category': choice['cat'],
            'stage': name,
            'slot': 'any',
            'title': choice['name'],
            'cost': {'money': choice['cost'] * MAN_WON},
            'effects': convert_effects(choice['eff']),
            'tendency': TENDENCY[choice['cat']],
            'weight': choice.get('weight', 1),
            'conditions': {'min_age': min_age, 'max_age': max_age},
        }


def build_choices(params):
    rows = []
    for choice in params['choices']:
        rows.extend(stage_rows(choice))
    return {'choices': rows}


def build_schools():
    keys = ('id', 'name', 'requires', 'preferred_requires', 'bonus_text')
    return {'schools': [dict(zip(keys, row)) for row in SCHOOLS]}


def build_rules(params):
    return {
        'gauge_min': 0,
        'gauge_max': 100,
        'years': 9,
        'elementary_years': 6,
        'slots_per_year': 3,
        'start_ability': params['start_abil'],
        'start_survival': params['start_surv'],
        'start_money': 0,
        'decay_per_slot': params['decay'],
        'allowance_per_slot': [v * MAN_WON for v in params['allowance']],
        'warning_threshold': params['warn'],
        'forced_rest': params['forced_rest'],
        'hospital': params['hospital'],
        'fallback_choice': {'title': '집에서 쉬기', 'category': 'play', 'tendency': TENDENCY['play'],
                            'effects': {'stamina': params['rest']}},
        'tendency_stage': 'middle',
        'tendency_threshold': params['tend_th'],
        'diligent_abilities': ['language', 'math_science', 'coding', 'technical'],
        'diligent_ability_multiplier': params['diligent_abil'],
        'diligent_mental_loss_multiplier': params['diligent_mental_loss'],
        'free_ability_multiplier': params['free_abil'],
        'free_mental_gain_multiplier': params['free_mental_gain'],
        'talent_category': 'arts',
        'talent_threshold': params['talent_th'],
        'talent_abilities': ['art', 'sports'],
        'talent_ability_multiplier': params['talent_abil'],
        'ability_order': ABILITIES,
        'zero_limit': 2,
    }


def write_json(folder, name, data):
    path = os.path.join(folder, name)
    with open(path, 'w', encoding='utf-8') as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
        f.write('\n')
    print(f'썼어요: {path}')


def main():
    if len(sys.argv) != 3:
        sys.exit('사용법: python3 -I convert_prototype.py <params 파일> <출력 폴더>')
    with open(sys.argv[1], encoding='utf-8') as f:
        params = json.load(f)
    os.makedirs(sys.argv[2], exist_ok=True)
    write_json(sys.argv[2], 'choices.json', build_choices(params))
    write_json(sys.argv[2], 'schools.json', build_schools())
    write_json(sys.argv[2], 'prototype_rules.json', build_rules(params))


if __name__ == '__main__':
    main()
