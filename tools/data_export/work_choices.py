# 직장 고정 보기 5개와 취미 3개 (직장 뼈대 설계 3-2, 결정 334·338). 모든 값은 제안값이에요(직장_뼈대_설계 3-2).
# jobprep_choices.py와 같은 모양: cost·earn은 만 원 단위, eff는 능력치 변화 (convert_high가 원 단위로 바꿈).
# 실적(+5, -5)은 데이터에 적지 않아요. WorkSession이 끝난 칸의 장소를 보고 더해요 (설계 3-2).
# [여행]은 Outings 코드가 맡고, 개발자·회사원 차이(공부 종류, 부업)는 WorkSession이 필터로 걸러요.
# 공부 보기는 직업(개발자·회사원)과 학력(CareerAbility: 고졸은 기술 공부)을 함께 보고 하나만 남겨요 (결정 356·364).
# id 뒷부분은 Places.Of가 장소를 정하는 규칙(rest_at_home, overtime, study, side_job)을 따르니 바꾸지 않아요.
# 나이 19~60: 60은 정년 (결정 147). 제안값(직장_뼈대_설계 3-2).
WORK_AGES = (19, 60)

WORK_CHOICES = [
    # 제안값(직장_뼈대_설계 3-2): 집 쉬기는 체력 +15, 건강 +3 (학창 시절 쉬기에는 건강이 없어요)
    {'slug': 'rest_at_home', 'name': '집에서 쉬기', 'cat': 'play', 'cost': 0,
     'eff': {'stamina': 15, 'health': 3}},
    # 제안값(직장_뼈대_설계 3-2): 회사(더 일하기)는 멘탈 -5, 돈은 안 들어요. 실적 +5는 코드가 더해요
    {'slug': 'overtime', 'name': '회사에서 더 일하기', 'cat': 'play', 'cost': 0, 'eff': {'mental': -5}},
    # 제안값(직장_뼈대_설계 3-2): 개발자 공부는 코딩 +2
    {'slug': 'study_coding', 'name': '코딩 공부', 'cat': 'study', 'cost': 0, 'eff': {'coding': 2}},
    # 제안값(직장_뼈대_설계 3-2): 회사원 공부는 언어 +2
    {'slug': 'study_language', 'name': '언어 공부', 'cat': 'study', 'cost': 0, 'eff': {'language': 2}},
    # 제안값(직장_뼈대_설계 3-2): 개발자 부업(외주)은 50만 원을 벌고 코딩 +1, 체력 -5
    {'slug': 'side_job', 'name': '외주 부업', 'cat': 'play', 'cost': 0, 'earn': 50,
     'eff': {'coding': 1, 'stamina': -5}},
    # 취미 3종: 직장 말풍선의 [놀기]에서 무작위로 하나가 나와요. 멘탈 +8은 결정 342,
    # 곁들이는 능력치 +1과 무작위 고르기는 제안값 (구현계획_직장말풍선 E11). 장소는 Places가 운동장으로 정해요.
    {'slug': 'hobby_exercise', 'name': '운동하기', 'cat': 'play', 'cost': 0, 'eff': {'mental': 8, 'health': 1}},
    {'slug': 'hobby_instrument', 'name': '악기 연주하기', 'cat': 'play', 'cost': 0, 'eff': {'mental': 8, 'art': 1}},
    {'slug': 'hobby_reading', 'name': '책 읽기', 'cat': 'play', 'cost': 0, 'eff': {'mental': 8, 'language': 1}},
    # 제안값, 결정 356, 구현계획_직장후속 F6: 고졸 직원의 공부는 기술 +2 (코딩·언어 공부와 같은 값).
    # 기존 보기의 첫 뽑기가 바뀌지 않게 끝에 더해요 (F7).
    {'slug': 'study_technical', 'name': '기술 공부', 'cat': 'study', 'cost': 0, 'eff': {'technical': 2}},
    # 제안값, 인생 초안 3-6·3-7, 구현계획_개발자특화 D1: 개발자만 나오는 보기 3개 (회사원은 WorkSession이 걸러요).
    # 효과(부채 줄이기, 평판, 앱 점수)는 코드가 더해서 능력치 효과는 비어 있어요. 블로그만 10만 원을 벌어요.
    # 기존 보기의 첫 뽑기가 바뀌지 않게 끝에 더해요.
    {'slug': 'study_refactor', 'name': '리팩토링', 'cat': 'study', 'cost': 0, 'eff': {}},
    {'slug': 'side_job_blog', 'name': '기술 블로그', 'cat': 'play', 'cost': 0, 'earn': 10, 'eff': {}},
    {'slug': 'side_job_app', 'name': '앱 만들기', 'cat': 'play', 'cost': 0, 'eff': {}},
    # 게시판 13, 결정 653: 연구원의 공부는 수리·과학 +2 (코딩·언어 공부와 같은 값). 기존 첫 뽑기가 바뀌지 않게 끝에 더해요.
    {'slug': 'study_math', 'name': '수리·과학 공부', 'cat': 'study', 'cost': 0, 'eff': {'math_science': 2}},
    # 게시판 13, 결정 655: 공방 주인의 공부는 미술 +2 (다른 공부와 같은 값). 기존 첫 뽑기가 바뀌지 않게 끝에 더해요.
    {'slug': 'study_art', 'name': '미술 공부', 'cat': 'study', 'cost': 0, 'eff': {'art': 2}},
]
