# 문제 은행

> - 작성 기준일: 2026-12-24 (v2)
> - 기준 문서: [`../면접_시험_등급_설계.md`](../면접_시험_등급_설계.md) 7장, [`../결정사항.md`](../결정사항.md) 28차 (결정 246~269), 결정 581·654, [`../구현설계_고객게시판.md`](../구현설계_고객게시판.md) 15장 (게시판 9·10·51)·18장 (게시판 13)
> - 문제와 보기는 모두 **제안**이에요. 출시 전에 사람이 읽어야 해요.

## 1. 구조

| 위치 | 내용 |
|---|---|
| `v1/*.md`, `v2/*.md` (이 폴더 아래) | **원본.** 사람이 읽고 고치는 파일. v2의 시험 두 파일만 `make_exam_v2.py`가 만들어요 |
| [`../../data/quiz_bank/v1/`](../../data/quiz_bank/v1/), [`v2/`](../../data/quiz_bank/v2/) | 게임용 JSON. 스크립트가 만들고 손으로 고치지 않아요 |
| [`../../tools/content_gen/build_quiz_bank.py`](../../tools/content_gen/build_quiz_bank.py) | 검사·변환 스크립트 |
| [`../../tools/content_gen/make_exam_v2.py`](../../tools/content_gen/make_exam_v2.py) | v2 시험 markdown을 만드는 스크립트 |
| [`../../tools/content_gen/verify_quiz_bank.py`](../../tools/content_gen/verify_quiz_bank.py) | v2 정답을 다시 계산하고 해설·보기를 검사하는 스크립트 |

```bash
cd tools/content_gen && python3 -I build_quiz_bank.py ../../docs/quiz_bank/v1 ../../data/quiz_bank/v1
```

```bash
cd tools/content_gen && python3 -I build_quiz_bank.py ../../docs/quiz_bank/v1 ../../data/quiz_bank/v1 --check
```

v2는 시험 만들기 → 변환 → 검사 차례로 돌려요. 앞의 두 명령에 `--check`를 붙이면 쓰지 않고 비교만 해요.

```bash
cd tools/content_gen && python3 -I make_exam_v2.py ../../docs/quiz_bank/v1 ../../docs/quiz_bank/v2
```

```bash
cd tools/content_gen && python3 -I build_quiz_bank.py ../../docs/quiz_bank/v2 ../../data/quiz_bank/v2
```

```bash
cd tools/content_gen && python3 -I verify_quiz_bank.py ../../data/quiz_bank/v2 ../../data/quiz_bank/v1
```

- 오류가 있으면 아무것도 쓰지 않아요. `--check`는 쓰지 않고 JSON이 markdown과 같은지 확인해요.

## 2. v1 파일

| 파일 | 묶음 | 문항 | 보기 | 근거 |
|---|---|---|---|---|
| [`major_engineering`](./v1/major_engineering.md), [`major_humanities`](./v1/major_humanities.md), [`major_arts`](./v1/major_arts.md), [`major_science`](./v1/major_science.md) | 학과 면접 | 각 30 | 5 | 결정 247, 252, 262 |
| [`job_developer`](./v1/job_developer.md), [`job_office`](./v1/job_office.md) | 직무 면접 | 각 30 | 5 | 결정 249, 252, 262 |
| [`company_interview`](./v1/company_interview.md) | 회사 특화 면접 (회사마다 3) | 18 | 5 | 결정 252 |
| [`style_interview`](./v1/style_interview.md) | 성향 면접 | 30 | 5 | 결정 264 |
| [`exam_developer`](./v1/exam_developer.md), [`exam_office`](./v1/exam_office.md) | 승진 시험·코딩 테스트 | 각 90 | 5 | 결정 263 |
| [`suneung_korean`](./v1/suneung_korean.md), [`suneung_math`](./v1/suneung_math.md) | 수능 국어(낱말), 수학(계산) | 각 30 | 4 | 결정 241, 265 |
| [`suneung_english`](./v1/suneung_english.md) | 수능 영어 (그림-낱말 짝) | 30 | - | 결정 241 |
| [`suneung_inquiry`](./v1/suneung_inquiry.md) | 수능 탐구 (아이콘 묶음) | 10 | - | 결정 241 |
| [`high_admission`](./v1/high_admission.md) | 고교 입시 (시험 없음 안내) | 0 | - | 결정 265 |

합계 508문항(수능 100 포함).

## 2-1. v2 파일 (2026-12-23, 게시판 9·10·51)

- 면접과 시험 10개 파일, 588문항이에요. 수능 네 파일과 고교 입시는 바뀐 것이 없어서 v1을 그대로 써요.
- 문항마다 해설과 틀이 있어요. v1의 문항 번호는 모두 그대로예요.

| 파일 | v1에서 바뀐 것 |
|---|---|
| [`exam_developer`](./v2/exam_developer.md), [`exam_office`](./v2/exam_office.md) | 각 180문항. 난이도마다 60문항, 틀 20개. 1~30번은 문제와 정답이 v1과 같고 오답만 다시 골랐어요. 31~60번은 새 틀 10개 × 3문항이에요 |
| `job_*`, `company_interview`, `major_*` | 너무 뻔하던 오답을 다시 썼어요. 바꾼 문항은 각 파일의 변경 이력에 있어요 |
| [`style_interview`](./v2/style_interview.md) | 정답이 없어서 해설에 "무엇을 보는 질문인지"를 적었어요. 보기는 그대로예요 |

- 게임이 읽는 열네 파일(`exam_*`, `job_*`, `major_*`, `company_interview`, `style_interview`, 2-2의 새 직업 넷 포함. `major_*` 넷은 2026-12-27에 더함, 결정 730)은 `Assets/_Project/Data/QuizBank/v1/`에 있어요. 폴더 이름은 v1이지만 내용은 `data/quiz_bank/v2/`와 같아요 (씬 연결과 C# 경로를 지키려고 자리만 그대로 둠).
- 시험의 오답을 다시 고른 까닭: v1 개발자 90문항은 정답이 모두 "보기에서 두 번째로 작은 수"였어요.
- 3문항 이상인 틀이 난이도마다 10개 넘게 있어요. 지난 두 해의 20문항을 빼도 틀이 안 겹치게 10문항을 뽑을 수 있어요.
- 시험의 수 문항은 문제를 안 읽고 고르는 방법(같은 간격으로 모인 수, 가장 둥근 수, 몇 번째로 작은 수, 가장 긴 보기 등)이 찍기(20%)와 10%p 넘게 벌어지면 `verify_quiz_bank.py`가 실패해요.
- `verify_quiz_bank.py`는 개발자·회사원 시험 360문항의 정답을 모두, 면접은 계산할 수 있는 문항만 다시 구해요. 나머지 면접 문항은 사람이 읽어야 해요.

## 2-2. 새 직업 파일 (2026-12-24, 게시판 13)

v1에 없는 직업이라 v2에 바로 썼어요. markdown을 손으로 고치는 원본이에요 (`make_exam_v2.py`와 상관없어요). 게임에 연결했어요 (2026-12-24).

| 파일 | 문항 | 정답 확인 |
|---|---|---|
| [`exam_researcher`](./v2/exam_researcher.md) (수학·과학) | 180 (난이도마다 60, 틀 20개) | 모두 `verify_quiz_bank.py`가 계산 |
| [`job_researcher`](./v2/job_researcher.md) (연구 방법) | 30 (난이도마다 10) | 2문항만 계산, 나머지는 사람이 읽음 |
| [`exam_civil`](./v2/exam_civil.md) (국어·헌법 구조·행정 기초) | 180 (난이도마다 60, 틀 20개) | 사람이 읽음 (`HAND_CHECKED` 틀) |
| [`job_civil`](./v2/job_civil.md) (공직 태도·행정 기초) | 30 (난이도마다 10) | 사람이 읽음 |

- 공무원 문항에는 임기·정원·나이·처리 기한처럼 해마다 바뀔 수 있는 숫자를 넣지 않아요. 헌법 조문을 든 문항은 출시 전에 현행 조문과 대조해요.

## 2-3. 출시 전에 사실을 확인할 문항 (2026-12-24)

문항을 만든 쪽이 법령·표기·제도를 원문과 대조하지 못한 번호예요. 출시 전에 현행 조문, 외래어 표기법, 특허법과 맞춰 봐요.

| 묶음 | 번호 | 확인할 것 |
|---|---|---|
| 헌법·국가 기관 | `eq_c_e43`~`e54`, `n37`~`n48`, `h52`~`h57` ([`exam_civil`](./v2/exam_civil.md)), `JI-CIV-E-01`·`E-08`·`H-07` ([`job_civil`](./v2/job_civil.md)) | 현행 헌법 조문 |
| 행정법 | `eq_c_n52`~`n54`, `h10`~`h12`, `h40`~`h45` | 용어와 원칙의 뜻 |
| 외래어 표기 | `eq_c_n22`~`n27`, `h25`~`h27` | 외래어 표기법·표준국어대사전 |
| 특허 | `JI-RES-H-06` ([`job_researcher`](./v2/job_researcher.md)) | 특허 요건 이름 |

## 3. 형식

- 첫 줄: `<!-- bank: <묶음> | field: <분야> | version: 1 -->`
- 문항: `### <ID>` 다음에 `- 난이도: easy|normal|hard`, (회사 특화) `- 회사: S`, (성향) `- 진로: any|developer|office`, `- 문제: …`, 보기.
- 문제 본문은 첫 보기 줄 전까지예요. 코드 블록(```` ``` ````) 안의 줄은 모두 본문이에요.
- 보기: `- [x] 정답`, `- [ ] 오답`. 성향 면접은 `- [challenge]`, `- [cooperation]`, `- [stability]`, `- [none]`(2개).
- v2의 모든 문항: `- 틀: d_e_add`, `- 해설: …요.`(한 문장, 60자까지). JSON 칸은 `template`, `explanation`이에요. 숫자만 다른 문제는 틀이 같아요.
- 수능 영어: `- 짝: apple = 사과`. 수능 탐구: `- 대상: 별`, `- 방해: 원, 네모, 세모`.
- 파일 끝의 `## 변경 이력` 아래는 변환하지 않아요.

## 4. 낼 때의 규칙 (게임, 로드맵 3단계)

- 선택지 수 n은 등급에 따라 S 5, A 4, B 4, C 3, D 3, E 2예요 (결정 248). **정답 1 + 오답 (n − 1)** 을 무작위로 뽑아 섞어요.
- 성향 면접은 회사 성향 답 1개를 반드시 넣고 나머지 (n − 1)개를 뽑아요 (결정 264).
- 수능 국어·수학은 보기 4개를 섞어요.
- 난이도·문항 수는 설계 문서 2장·4장 표를 따라요.

## 5. 버전 규칙 (결정 261)

| 바뀌는 것 | 방법 |
|---|---|
| 문항 추가·교체, 정답 변경, 형식 변경 | `v2/` 폴더를 새로 만들고 `v1/`은 그대로 둬요. JSON도 `data/quiz_bank/v2/` |
| 오타, 띄어쓰기 | 같은 폴더에서 고치고 그 파일의 변경 이력에 적어요 (제안) |

- 머리의 `version` 값은 폴더 번호와 같아야 해요.
- `data/mvp_draft/`(결정 171의 초안)는 그대로 둬요. v1의 시험 180문항과 성향 30문항은 그 파일에서 옮겨 보기를 더한 것이에요.
