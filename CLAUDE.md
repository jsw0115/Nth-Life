# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Claude Code 작업 규칙

> 이 저장소에는 이번 작업 전까지 `CLAUDE.md`가 없었다. 아래 규칙은 문서 체계 템플릿의 규칙에, 기존 문서에서 쓰던 작성 방식을 더해 만들었다 (2026-11-28 작성, 2026-11-29 Approved, 결정 104). 프로젝트 오너가 고치면 그 내용을 따른다.

## 1. 프로젝트 한눈에

- 방치형 인생 시뮬레이션 "N회차 인생" (저장소 이름 Nth-Life). Android·iOS, Unity 6 계획, 1인 개발.
- **Unity 프로젝트는 저장소 루트에 있다** (`Assets/`, `Packages/`, `ProjectSettings/`, 결정 211). 저장소 폴더를 Unity Hub에서 바로 연다. Unity 6000.6.11f1(6.7 LTS가 나오면 옮김, 결정 212), Built-in 렌더러 2D 템플릿(처음 올린 URP 2D 프로젝트를 2026-11-30에 다시 만듦, 결정 213, 218, 219), 세로 고정, uGUI로 정했다 (결정 70, 73, 74). 그 밖에 기획·설계 문서, Python 수치 시뮬레이터, 데이터 변환 도구, 프로토타입 게임 데이터(`data/prototype/`)가 있다. 자세한 현황은 [`PROJECT_PROFILE.md`](PROJECT_PROFILE.md).
- 프로토타입을 코드로 옮길 때는 [`docs/기술설계_로드맵1단계.md`](docs/기술설계_로드맵1단계.md)(구조·작업 순서), [`docs/게임_흐름.md`](docs/게임_흐름.md) 4장(처리 순서), [`docs/화면_명세.md`](docs/화면_명세.md)를 본다. 로드맵 2단계는 [`docs/기술설계_로드맵2단계.md`](docs/기술설계_로드맵2단계.md)를 본다. 단계별 기술 설계 문서 이름은 `기술설계_로드맵N단계.md`다 (결정 204).
- 문서는 모두 한국어다.

## 2. 작업을 시작할 때

1. 현재 브랜치와 `git status`를 확인하고, 커밋하지 않은 사용자 변경을 덮어쓰지 않는다.
2. 이 파일과 [`README.md`](README.md), [`PROJECT_PROFILE.md`](PROJECT_PROFILE.md)를 읽는다.
3. [`docs/INDEX.md`](docs/INDEX.md)에서 작업과 관련된 문서를 찾아 **필요한 장만** 읽는다. 기획서(약 900줄)를 매번 전부 읽지 않는다.
4. 문서끼리 다르면 [`DESIGN.md`](DESIGN.md) 2장의 우선순위로 판단한다.

## 3. 지켜야 할 것

- 기존 문서(`docs/` 아래 7개, [`docs/INDEX.md`](docs/INDEX.md) 2장)의 이름·위치를 바꾸거나 지우지 않는다. 내용 수정은 요청받은 범위만 한다.
- 기존 문서를 통째로 다시 쓰지 않는다. 바꿀 부분만 고친다.
- 근거 없이 Unity 버전, 패키지, 게임 규칙, 수치, 일정, 비용을 만들어 내지 않는다. 모르면 `확인 필요`로 적는다.
- 문서끼리, 또는 문서와 구현이 다르면 한쪽을 정답으로 정하지 말고 [`PROJECT_PROFILE.md`](PROJECT_PROFILE.md) 7-2에 기록한다.
- Unity 코드·씬·Prefab·에셋·패키지·설정이 생긴 뒤에도, 문서 작업 중에는 건드리지 않는다. 코드 변경이 필요해 보이면 제안으로 남긴다.
- 실행하지 않은 테스트·빌드를 성공했다고 보고하지 않는다.
- 비밀키, 토큰, 키스토어 비밀번호 같은 값은 문서에 옮기지 않는다.

## 4. 문서를 쓰는 방식 (기존 문서 방식)

- 문서 머리에 작성 기준일과 기준 문서를 적는다.
- 표에 근거 칸을 두고 기획서 장·절 번호, `결정 N`, `명세서 N`을 적는다.
- 기준 문서에 없는 내용은 `제안`으로 표시한다.
- 수치는 초안으로 표시한다. 기획서의 "예시" 수치를 확정값처럼 쓰지 않는다.
- 실제 제도 수치에는 기준일과 출처를 붙인다.
- 같은 내용을 여러 문서에 복사하지 않는다. 원본 문서의 장·절을 참조한다 ([`DESIGN.md`](DESIGN.md) 3장).

## 5. 결정과 반영

- 결정은 [`docs/결정사항.md`](docs/결정사항.md)에 차수별 표로 추가한다 (번호, 항목, 결정, 근거). 번호는 이어서 붙인다.
- 결정을 명세서·프로토타입 문서에 반영하고, 반영한 문서의 머리말(작성 기준일, 반영한 결정)도 확인한다.
- 기획서 v3는 2026-11-29에 결정 1~180 가운데 기획서와 관계있는 결정을 반영했다 (결정 72, 10·11차 결정은 오너가 "결정을 반영한 뒤 PR"을 골라 반영, 13~15차 결정은 결정 154, 16차 결정은 결정 168, 17·18차 결정 171·177~180은 결정 184로 반영). 그 뒤 새 결정과 기획서가 다르면 결정사항.md가 앞선다. 프로젝트 오너가 요청하지 않으면 기획서를 고치지 않는다.
- 절차는 [`docs/WORKFLOW.md`](docs/WORKFLOW.md)를 따른다.

## 6. 새 문서를 만들 때

- 먼저 [`docs/INDEX.md`](docs/INDEX.md) 4장에서 같은 역할의 기존 문서가 있는지 본다. 있으면 새로 만들지 않는다.
- 새 문서는 `docs/` 바로 아래에 한글 파일 이름으로 만들고 ([`docs/INDEX.md`](docs/INDEX.md) 6장), [`docs/templates/DOCUMENT_TEMPLATE.md`](docs/templates/DOCUMENT_TEMPLATE.md)를 쓴다.
- 만든 뒤 `docs/INDEX.md`와 `README.md` 문서 표에 등록한다.

## 7. 수치 시뮬레이터

- C# 코드 작성 규칙과 Git 규칙은 [`docs/개발_가이드.md`](docs/개발_가이드.md)를 따른다 (Draft. 미정 항목은 9차 결정 75~86으로 정함). Unity는 C# 9.0이라 C# 10 이상 기능을 쓰지 않는다 (개발 가이드 4-4). 한 줄 120자, 메서드 20줄 안 (결정 80, 81).

- 이 저장소에는 빌드 시스템과 린터가 없다. 실행할 수 있는 코드는 아래 Python 스크립트 12개(모두 Python 3 표준 라이브러리만 씀)다.

```bash
cd tools/prototype_sim && python3 sim.py params_draft_v2.json
```

```bash
cd tools/prototype_sim && python3 -I sim_high.py params_high_draft_v4.json
```

```bash
cd tools/prototype_sim && python3 -I life_calc.py params_life_draft_v6.json
```

```bash
cd tools/prototype_sim && python3 -I living_loan_calc.py params_life_draft_v7.json
```

```bash
cd tools/prototype_sim && python3 -I career_calc.py params_life_draft_v9.json
```

```bash
cd tools/prototype_sim && python3 -I campus_calc.py params_campus_draft_v1.json
```

```bash
cd tools/content_gen && python3 -I make_question_bank.py ../../data/mvp_draft
```

```bash
cd tools/content_gen && python3 -I build_quiz_bank.py ../../docs/quiz_bank/v1 ../../data/quiz_bank/v1 --check
```

```bash
cd tools/content_gen && python3 -I build_quiz_bank.py ../../docs/quiz_bank/v2 ../../data/quiz_bank/v2 --check
```

```bash
cd tools/content_gen && python3 -I make_exam_v2.py ../../docs/quiz_bank/v1 ../../docs/quiz_bank/v2 --check
```

```bash
cd tools/content_gen && python3 -I verify_quiz_bank.py ../../data/quiz_bank/v2 ../../data/quiz_bank/v1
```

```bash
cd tools/data_export && python3 -I convert_prototype.py ../prototype_sim/params_draft_v2.json ../../data/prototype
```

```bash
cd tools/data_export && python3 -I verify_prototype.py ../../data/prototype ../prototype_sim/sim.py ../prototype_sim/params_draft_v2.json
```

- `verify_prototype.py`는 게임 형식 데이터로 `sim.py`와 같은 결과가 나오는지 확인한다 (1분쯤 걸림). 수치를 바꾸면 변환 → 확인 순서로 돌린다.
- `sim_high.py`는 `verify_prototype.py`의 규칙과 `data/prototype/`를 가져다 쓴다. 결과는 [`docs/MVP_수치초안_고교_취업.md`](docs/MVP_수치초안_고교_취업.md) 8장 표와 같아야 한다 (v4는 28차 결정 반영, v1~v3 파일로 돌리면 그 버전 결과가 나온다). v5는 4칸 달력(8-0), v6은 학교 카드 뽑기 비교(8-2), v7은 91차 결정 665·667을 넣은 값(8-5)이다. `--game`은 지금의 `data/prototype_high/`를 읽어서 v7 결과가 8-5와 같아야 한다 (8-2는 결정 667 전 데이터의 값).
- 프로토타입 로직과 Edit Mode 테스트는 `Assets/_Project/Scripts/`, `Assets/_Project/Tests/EditMode/`에 있다. Unity 프로젝트를 만들기 전에 써 둔 `prototype_code/` 복사본은 결정 524로 지웠다 (git 이력에는 남는다). C# 9.0, 한 줄 120자, 메서드 20줄 규칙을 지킨다.
- `build_quiz_bank.py`는 `docs/quiz_bank/v1/`의 markdown 문제 은행을 검사하고 `data/quiz_bank/v1/` JSON으로 바꾼다 (결정 259~261). `--check`는 쓰지 않고 JSON이 markdown과 같은지만 확인한다. 현재 v1은 508문항, 게임이 쓰는 v2는 1008문항이다 (결정 617, 2026-12-24에 연구원·공무원 420문항을 더함). `make_exam_v2.py`는 v2의 승진 시험 markdown을 만들고, `verify_quiz_bank.py`는 v2의 정답과 해설을 검사한다.
- `make_question_bank.py`는 승진 시험·코딩 테스트 문제 180개와 면접 질문 30개 초안을 만든다 (결정 171). v2는 진로·난이도마다 문항 틀을 10개로 늘렸다 (결정 194). 시드가 고정이라 결과가 매번 같고, `data/mvp_draft/`의 파일과 같아야 한다.
- `life_calc.py`는 무작위 없이 대표 경로만 계산한다 (결정 120). v4는 v3에 대표가 60세 뒤에도 일하는 계산 예를 더한 것이다 (결정 195). v4의 대표 출력은 같은 문서 8장 "대표가 60세 뒤에도 일할 때" 표와 같아야 한다. v5는 v4에 대학 등급별 월급 가산을 더한 것이고(결정 255), 결과는 같은 문서 2-4·8장 표와 같아야 한다. v1~v4 파일로 돌리면 그 버전 결과(v3·v4는 결정 148의 대졸 +10% 기준)가 그대로 나와야 한다. v6은 v5에 D-20 유산 단계 비교를 더한 것이고(결정 493·512), 결과는 같은 문서 8장 "D-20 유산 단계 비교" 표와 같아야 한다.
- `living_loan_calc.py`는 `life_calc.py`의 식을 가져다 써서 노후 생활비 대출이 바닥나는 경계를 달 단위로 계산한다 (결정 552, `life_calc.py`·수치 파일은 바꾸지 않음). 무작위가 없어 결과가 매번 같고, 결과는 [`docs/MVP_수치초안_인생전체.md`](docs/MVP_수치초안_인생전체.md) 8장 "노후 생활비 대출 경계" 표와 같아야 한다. v7로 돌리면 그 뒤에 생활비 단계 계산이 더 나오고, 같은 장 "노후 생활비 단계와 자녀 도움" 표와 같아야 한다.
- `career_calc.py`는 새 직업 셋(연구원·공무원·자영업)의 수치를 회사원·개발자와 비교한다 (결정 585). `life_calc.py`·`living_loan_calc.py`의 식을 가져다 쓰고 바꾸지 않는다. 자영업만 시드를 고정한 무작위라 결과가 매번 같다. v7까지의 수치 파일에는 `careers`가 없어 v8 이후 파일로 돌린다. v9는 v8에 가게 자리 셋(`careers.shop.spots`, 결정 701)을 더한 파일이라 앞부분 출력은 v8과 같고 뒤에 자리 비교가 붙는다. 결과는 [`docs/MVP_수치초안_인생전체.md`](docs/MVP_수치초안_인생전체.md) 8-1장 표와 같아야 한다.
- `campus_calc.py`는 대학 휴학 균형과 학점을 계산한다 (게시판 22·23, 결정 668). 무작위가 없고, 결과는 [`docs/MVP_수치초안_고교_취업.md`](docs/MVP_수치초안_고교_취업.md) 8-3·8-4 표와 같아야 한다.

- **결과가 매번 같다.** 학교·형편 조합마다 같은 시드(`random.Random(t+str(tier))`)를 쓴다. 그래서 `params_draft_v2.json`으로 돌린 결과는 [`docs/프로토타입_수치초안.md`](docs/프로토타입_수치초안.md) 8장 표와 정확히 같아야 하고, 코드나 수치를 바꾼 뒤 확인하는 기준으로 쓴다.
- **입학 조건은 JSON이 아니라 `sim.py`의 `SCHOOL` 상수에 있다** (과학고, 외고·국제고, 예술고, 취업학교 4곳. 일반고는 계산하지 않음). 입학 조건을 바꾸면 `SCHOOL`, `tools/data_export/convert_prototype.py`의 `SCHOOLS`, [`docs/프로토타입_명세.md`](docs/프로토타입_명세.md) 8장을 함께 고친다.
- **수치 파일 형식은 게임 데이터 형식(프로토타입 명세 10장)과 다르다.** 수치 파일을 게임 데이터로 그대로 옮겨 쓰지 않고 `convert_prototype.py`로 바꾼다 (`PROJECT_PROFILE.md` MISMATCH-009, 변환 규칙은 프로토타입 명세 10-3).

| 항목 | 시뮬레이터 JSON (`choices`) | 프로토타입 명세 10-1 |
|---|---|---|
| 계열 | `cat` | `category` |
| 단계 | `stage`: `elem` / `mid` / `both` | `stage`: `elementary` / `middle` |
| 이름 | `name` | `id`, `title` |
| 비용 | `cost` (만원 단위) | `cost.money` |
| 효과 | `eff` (`top` = 지금 가장 높은 능력치) | `effects.*` |
| 그 밖 | `weight` (보기로 나올 가중치) | `slot`, `tendency`, `conditions.min_age`·`max_age` |

- 수치 초안을 바꾸면 시뮬레이터로 다시 돌려 보고, 결과를 [`docs/프로토타입_수치초안.md`](docs/프로토타입_수치초안.md)에 반영한다.
- 기존 수치 파일을 덮어쓰지 말고 새 버전 파일(`params_draft_v3.json` 등)을 만든다. v1 → v2를 이렇게 관리해 왔다.

## 8. 작업을 마칠 때

- 바꾼 파일, 확인한 사실, 확인하지 못한 것, 하지 않은 작업을 요약한다.
- 문서 링크가 실제 파일과 맞는지 확인한다.
