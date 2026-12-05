# 대학 선택지 13개 (대학 4년 설계 4-2, 구현 계획 Task 2). 모든 값은 초안이에요.
# 시뮬레이터 params와 같은 모양: cost·earn은 만 원 단위, eff는 능력치 변화 (convert_high가 원 단위로 바꿈).
# 전공 공부(choice_univ_major_reading)는 입학한 대학·전공에 맞춰 코드에서 만들어서 여기에 없어요 (구현 계획 R8).
# id 뒷부분은 Places.Of가 장소를 정하는 규칙(rest_at_home, workbook, exercise 등)을 따르니 바꾸지 않아요.
UNIV_AGES = (19, 22)

UNIVERSITY_CHOICES = [
    {'slug': 'study_room', 'name': '스터디룸 공부', 'cat': 'study', 'cost': 5,
     'eff': {'language': 5, 'math_science': 5, 'mental': -8}},
    {'slug': 'workbook', 'name': '문제집 풀기', 'cat': 'study', 'cost': 2, 'eff': {'math_science': 6}},
    {'slug': 'coding_class', 'name': '코딩 수업', 'cat': 'study', 'cost': 15, 'eff': {'coding': 10}},
    {'slug': 'coding_club', 'name': '코딩 동아리', 'cat': 'play', 'cost': 0, 'eff': {'coding': 3, 'mental': 3}},
    {'slug': 'art_club', 'name': '미술 동아리', 'cat': 'play', 'cost': 0, 'eff': {'art': 3, 'mental': 3}},
    {'slug': 'sports_club', 'name': '운동 동아리', 'cat': 'play', 'cost': 0, 'eff': {'sports': 3, 'mental': 3}},
    {'slug': 'play_with_friends', 'name': '친구와 놀기', 'cat': 'play', 'cost': 0, 'eff': {'mental': 12}},
    {'slug': 'rest_at_home', 'name': '집에서 쉬기', 'cat': 'play', 'cost': 0, 'eff': {'stamina': 15}},
    {'slug': 'part_time', 'name': '알바', 'cat': 'play', 'cost': 0, 'earn': 100, 'eff': {'stamina': -5}},
    {'slug': 'campus_job', 'name': '교내 근로장학', 'cat': 'play', 'cost': 0, 'earn': 100, 'eff': {'stamina': -5}},
    {'slug': 'exercise', 'name': '운동하기', 'cat': 'arts', 'cost': 0,
     'eff': {'sports': 8, 'health': 6, 'stamina': -4}},
    {'slug': 'gym', 'name': '헬스장', 'cat': 'arts', 'cost': 5, 'eff': {'sports': 10, 'health': 4, 'stamina': -6}},
    {'slug': 'art_lesson', 'name': '미술 수업', 'cat': 'arts', 'cost': 10, 'eff': {'art': 5}},
]
