# 문제 은행

> - 작성 기준일: 2026-12-01
> - 기준 문서: [`../면접_시험_등급_설계.md`](../면접_시험_등급_설계.md) 7장, [`../결정사항.md`](../결정사항.md) 28차 (결정 246~269)
> - 문제와 보기는 모두 **제안**이에요. 출시 전에 사람이 읽어야 해요.

## 1. 구조

| 위치 | 내용 |
|---|---|
| `v1/*.md` (이 폴더 아래) | **원본.** 사람이 읽고 고치는 파일 |
| [`../../data/quiz_bank/v1/`](../../data/quiz_bank/v1/) | 게임용 JSON. 스크립트가 만들고 손으로 고치지 않아요 |
| [`../../tools/content_gen/build_quiz_bank.py`](../../tools/content_gen/build_quiz_bank.py) | 검사·변환 스크립트 |

```bash
cd tools/content_gen && python3 -I build_quiz_bank.py ../../docs/quiz_bank/v1 ../../data/quiz_bank/v1
```

```bash
cd tools/content_gen && python3 -I build_quiz_bank.py ../../docs/quiz_bank/v1 ../../data/quiz_bank/v1 --check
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

## 3. 형식

- 첫 줄: `<!-- bank: <묶음> | field: <분야> | version: 1 -->`
- 문항: `### <ID>` 다음에 `- 난이도: easy|normal|hard`, (회사 특화) `- 회사: S`, (성향) `- 진로: any|developer|office`, `- 문제: …`, 보기.
- 문제 본문은 첫 보기 줄 전까지예요. 코드 블록(```` ``` ````) 안의 줄은 모두 본문이에요.
- 보기: `- [x] 정답`, `- [ ] 오답`. 성향 면접은 `- [challenge]`, `- [cooperation]`, `- [stability]`, `- [none]`(2개).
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
