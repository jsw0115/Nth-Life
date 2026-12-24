# 취준 고정 보기 5개 (취업 설계 4-2, 취업 구현 계획 Task 1). 모든 값은 제안값이에요(설계 4-2, TBD-005).
# 시뮬레이터 params와 같은 모양: cost는 만 원 단위, eff는 능력치 변화 (convert_high가 원 단위로 바꿈).
# 진로·학력에 따라 바뀌는 보기(능력치 공부, 진로별 연습)는 코드가 만들어서 여기에 없어요 (구현 계획 R6).
# id 뒷부분은 Places.Of가 장소를 정하는 규칙(certificate, rest_at_home, suit, intern 등)을 따르니 바꾸지 않아요.
# 나이 19~60: 60은 정년 (결정 147). 제안값(설계 4-2, TBD-005).
JOBPREP_AGES = (19, 60)

JOBPREP_CHOICES = [
    # 제안값(설계 4-2, TBD-005): 자격증 공부 3만 원
    {'slug': 'certificate', 'name': '자격증 공부', 'cat': 'study', 'cost': 3,
     'eff': {'technical': 15, 'mental': -6}},
    # 제안값(설계 4-2, TBD-005): 쉬기는 돈이 안 들어요
    {'slug': 'rest_at_home', 'name': '집에서 쉬기', 'cat': 'play', 'cost': 0, 'eff': {'stamina': 15}},
    # 제안값(설계 4-2, TBD-005): 면접 스터디 30만 원, 효과는 면접 합격률 보정이라 능력치 변화 없음
    {'slug': 'interview_study', 'name': '면접 스터디', 'cat': 'study', 'cost': 30, 'eff': {}},
    # 제안값(설계 4-2, TBD-005): 정장 20만 원, 효과는 면접 합격률 보정이라 능력치 변화 없음
    {'slug': 'suit', 'name': '정장 사기', 'cat': 'play', 'cost': 20, 'eff': {}},
    # 제안값(설계 4-2, TBD-005): 인턴은 돈이 안 들고 체력을 써요
    # 인턴 월급은 최저임금 월 환산 223.63만 원이에요 (결정 658, 게시판 8). 한 칸 값은 4달치라 4를 곱해요:
    # 게임이 칸의 날수에 비례해 나눠서 4달 칸은 4달치, 2달 칸은 2달치를 받아요.
    {'slug': 'intern', 'name': '인턴', 'cat': 'play', 'cost': 0, 'eff': {'stamina': -10}, 'earn': 894.52},
]
