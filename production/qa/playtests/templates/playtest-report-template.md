# 플레이테스트 보고서 템플릿

> 사용법: 아래 `---` 사이의 틀을 `reports/individual/playtest-YYYY-MM-DD-tester-NNN.md`로 복사해 쓴다. `/playtest-report analyze`의 결과를 이 틀에 맞춘다 (README 4장).
> **스킬 호환:** Part A의 `Session Info`~`Top 3 Priorities` 제목은 `playtest-report` 스킬 템플릿과 같다. 제목을 바꾸지 않는다. 그 아래 A-1~A-6과 Part B는 이 시스템의 추가 항목이다.
> **두 단계를 합치지 않는다.** Part A는 raw만 근거로 쓰고, 고정한 뒤에 Part B를 쓴다 ([`PLAYTEST_RULES.md`](../PLAYTEST_RULES.md) 8장).
> 통합 보고서는 이 파일 맨 아래 부록을 쓴다.

---

# Playtest Report

## 0. 문서 상태

| 항목 | 내용 |
|---|---|
| 참가자 | tester-NNN |
| 입력 raw 파일 | `raw/tester-NNN.md` |
| 1단계(Part A) 상태 | DRAFT / **FROZEN YYYY-MM-DD** (오너 확인) |
| 2단계(Part B) 상태 | 미착수 / 작성 중 / 완료 |
| 리뷰 모드 | solo |

### 1단계 독립성 선언

| 항목 | 내용 |
|---|---|
| 1단계에서 읽은 파일 | (파일 경로를 모두 적는다. raw, 증거 파일, 규칙, 템플릿만 허용) |
| 1단계에서 읽지 않은 파일 | GDD·기획서·결정 기록·이전 보고서 (읽었다면 `읽음`으로 바꾸고 이유를 적는다) |
| 자동으로 로드된 지식 | 프로젝트 `CLAUDE.md`·메모리가 세션에 자동으로 들어왔는가: 예 / 아니오 / 확인 못 함. **예이면** 이 보고서의 모든 문장에 raw 근거를 붙였는지 확인한다 (규칙 4-3) |
| raw에 없는 내용을 쓰지 않았다 | 확인함 / 확인 못 함 |

---

# Part A — 사용자 경험 독립 평가 (1단계)

> 근거는 raw 기록뿐이다. 제작 의도를 추정하지 않는다. 모든 문장 끝에 근거 위치를 `(raw 03:12)`처럼 붙인다. 발언은 원문 그대로 `"…"`로 인용한다.

## Session Info
- **Date**: YYYY-MM-DD
- **Build**: [버전/커밋]
- **Duration**: [분]
- **Tester**: tester-NNN
- **Platform**: [Android/iOS/기타]
- **Input Method**: [Touch / KB+M / Gamepad]
- **Session Type**: [First time / Returning / Targeted test]

## Test Focus
[이번 세션이 보려던 것. 사용자가 처음 겪는 경험 전체가 기본이다. 특정 기능이 있었다면 raw 헤더에 적힌 대로만 쓴다]

## First Impressions (First 5 minutes)
- **Understood the goal?** [Yes/No/Partially] — 근거: (raw …)
- **Understood the controls?** [Yes/No/Partially] — 근거: (raw …)
- **Emotional response**: [Engaged/Confused/Bored/Frustrated/Excited] — 참가자가 말하거나 관찰된 신호만. 근거: (raw …)
- **Notes**: [첫 행동, 처음 5분의 흐름]

## Gameplay Flow
### What worked well
- [관찰·발언 + 근거]

### Pain points
- [문제 — Severity: High/Medium/Low (Part A의 P등급은 A-1에 있음)] (raw …)

### Confusion points
- [어디서, 무엇을 하다가, 어떻게 멈췄는지. 이유 추측은 쓰지 않는다] (raw …)

### Moments of delight
- [관찰된 긍정 신호와 발언] (raw …)

## Bugs Encountered
확인된 것만 적는다. 참가자의 추측만 있으면 `미확인`으로 표시하고 다른 분류에 둔다.

| # | Description | Severity | Reproducible | 확인 상태 | 근거(raw·증거) |
|---|-------------|----------|-------------|---------|---------|
| | | | | 확인(영상·관찰) / 미확인(발언만) | |

## Feature-Specific Feedback
### [참가자가 실제로 언급하거나 사용한 요소]
- **Understood purpose?** [Yes/No] — (raw …)
- **Found engaging?** [Yes/No] — (raw …)
- **Suggestions**: [참가자 제안 원문]

## Quantitative Data (if available)
- **Deaths**: [해당 시 횟수와 위치]
- **Time per area**: [raw에 적힌 시간만]
- **Items used**: [해당 시]
- **Features discovered vs missed**: [발견한 시각이 적힌 것 / 세션 중 기록이 없는 것. "놓쳤다"고 단정하지 않는다]

## Overall Assessment
- **Would play again?** [Yes/No/Maybe] — 참가자 원문: "…"
- **Difficulty**: [Too Easy / Just Right / Too Hard] — 참가자 원문: "…"
- **Pacing**: [Too Slow / Good / Too Fast] — 참가자 원문: "…"
- **Session length preference**: [Shorter / Good / Longer] — 참가자 원문: "…"
- 만족도(1~5): [값] / 추천 의향(0~10): [값]

## Top 3 Priorities from this session
`심각도 → 참가자 수 → 빈도` 순으로 고른다 (규칙 7장). P0·P1이 있으면 그것이 먼저다.
1. [ID] [한 줄]
2. [ID] [한 줄]
3. [ID] [한 줄]

---

## A-1. 문제 목록 (Issue Register)

문제마다 아래 표를 하나씩 쓴다. ID 형식은 `T001-UX-01`(참가자-분류-번호). 심각도 순으로 정렬한다.

| 필드 | 내용 |
|---|---|
| 문제 ID | T001-UX-01 |
| 분류 | BUG / UX / UI / GAME DESIGN / BALANCE / AUDIO/VISUAL / POLISH / POSITIVE (주 분류 1개, 보조 분류 선택) |
| 문제 설명 | 사실만. 무엇을, 어디서, 어떻게 (raw …) |
| 실제 사용자 발언 | "원문" (raw 시각). 없으면 `없음` |
| 관찰된 행동 | `[F]` 시각, 횟수, 이후 결과 |
| 참가자 수 | n/N (예: 1/1) |
| 발생 빈도 | 1회성 / 반복(2~3회) / 지속(4회 이상) + 실제 횟수 |
| 심각도 | P0 / P1 / P2 / P3 + 그렇게 판단한 근거 (사용자 영향과 raw 위치) |
| 사용자 영향 | 진행 불가 / 포기 / 시간 낭비 / 불쾌 / 영향 적음 — 근거와 함께 |
| 개선 제안 | **분석자 제안 `[I]`**. 제작 의도를 근거로 쓰지 않는다 |
| 수정 후 검증 방법 | 어떤 행동을 몇 명에게 다시 보여 무엇을 관찰하면 해결된 것으로 볼지 |
| 확인 상태 (BUG만) | 확인(영상·관찰) / 미확인(발언만) / 재현 방법 |

POSITIVE 항목도 같은 표를 쓴다. 심각도 칸은 `해당 없음`, 개선 제안 칸은 `유지할 점`으로 쓴다.

## A-2. 분류별 요약

| 분류 | 문제 수 | P0 | P1 | P2 | P3 | 대표 ID |
|---|---|---|---|---|---|---|
| BUG | | | | | | |
| UX | | | | | | |
| UI | | | | | | |
| GAME DESIGN | | | | | | |
| BALANCE | | | | | | |
| AUDIO/VISUAL | | | | | | |
| POLISH | | | | | | |
| POSITIVE | | | | | | |

## A-3. 사용자 발언 원문 모음

분석에 쓰지 않았더라도 의견 전체를 남긴다. 줄이지 않는다.

| 시각 | 발언 (원문) | 관련 문제 ID |
|---|---|---|
| | | |

## A-4. 분석자 추론 `[I]` (분리 보관)

| 추론 | 근거 (raw 위치) | 확신도 (낮음/중간/높음) |
|---|---|---|
| | | |

## A-5. 이 기록으로 알 수 없는 것

- 확인하지 못한 것, raw에 없는 것, 한 명의 관찰이라 일반화할 수 없는 것을 적는다.

## A-6. Action Routing (Part A 기준, 제안만)

자동 수정은 하지 않는다 (규칙 2장 9번). 담당 스킬이 설치돼 있지 않으면 `확인 필요`로 둔다.

| 분류 | 항목 ID | 제안 |
|---|---|---|
| Design changes | | `/propagate-design-change` 사용 검토 |
| Balance adjustments | | `/balance-check` 사용 검토 |
| Bug reports | | `/bug-report` 사용 검토 |
| Polish items | | 폴리시 백로그에 추가 |

---

# Part B — 제작 의도 비교 (2단계)

> **Part A가 `FROZEN`이어야 쓸 수 있다.** Part A의 내용은 고치지 않는다. 여기서 처음으로 GDD·기획 문서를 읽는다.

## B-0. 참조한 문서

| 문서 | 읽은 장·절 | 기준일/버전 |
|---|---|---|
| | | |

## B-1. 비교표

Part A의 각 문제와 긍정 항목을 한 줄씩 비교한다.

| Part A ID | 사용자 경험 (한 줄, Part A 그대로) | 제작 의도 (문서 근거) | 판정 |
|---|---|---|---|
| | | | 일치 / 불일치 / 의도 문서 없음 / 판단 보류 |

## B-2. 불일치 항목 (별도 기록)

| Part A ID | 의도 | 실제 사용자 경험 | 불일치 유형 | 오너가 정할 것 |
|---|---|---|---|---|
| | | | 의도가 전달되지 않음 / 의도와 다르게 해석됨 / 의도하지 않은 경험 / 의도 자체의 문제 | 설계를 바꾼다 / 전달 방법을 바꾼다 / 그대로 둔다 |

- "사용자가 잘못 이해했다"로 결론 내지 않는다. 어느 쪽을 바꿀지는 오너가 정한다.
- 의도 문서에 없는 경험은 `의도 문서 없음`으로 두고 의도를 추정해서 채우지 않는다.

## B-3. Part A에서 문제가 아니었는데 의도와 다른 점

- 사용자는 불편해하지 않았지만 문서의 의도와 다르게 동작한 것을 적는다. 없으면 `없음`.

## B-4. Creative Director Assessment

- 리뷰 모드가 `solo`이므로 CD-PLAYTEST는 건너뜀. (`full`로 실행했다면 판정과 의견을 여기에 적는다)

## B-5. Action Routing (Part B 기준, 제안만)

| 항목 | 제안 |
|---|---|
| | |

---

# 부록 — 통합 보고서 틀

> `reports/consolidated/consolidated-YYYY-MM-DD.md`에 쓴다. **Part A끼리, Part B끼리** 모은다. 둘을 합쳐 하나의 점수나 평가로 만들지 않는다.

## C-0. 대상

| 항목 | 내용 |
|---|---|
| 포함한 보고서 | `reports/individual/…` (참가자 N명) |
| 모든 Part A가 FROZEN인가 | 예 / 아니오 (아니오이면 Part B 통합을 하지 않는다) |
| 빌드 | 참가자별 빌드가 같은가. 다르면 표로 적는다 |
| 표본의 한계 | N명. 퍼센트를 쓰지 않는다 (규칙 7장) |

## C-1. 사용자 경험 통합 (Part A만)

문제를 같은 문제끼리 묶고 **심각도 → 참가자 수 → 빈도** 순으로 정렬한다.

| 통합 ID | 원본 ID | 분류 | 문제 | 참가자 수 | 빈도 | 심각도 | 대표 발언 (원문, 참가자 ID) | 사용자 영향 | 개선 제안 | 수정 후 검증 |
|---|---|---|---|---|---|---|---|---|---|---|
| UX-01 | T001-UX-01, T003-UX-02 | UX | | 2/3 | | P1 | | | | |

- 1명에게만 나온 P0·P1도 반드시 넣는다.
- 참가자 의견이 서로 엇갈리면 둘 다 적는다. 다수결로 하나를 지우지 않는다.
- POSITIVE도 같은 표에 넣는다.

## C-2. 분류별 요약

(A-2 표를 합산한다)

## C-3. 참가자별 만족도·재플레이·추천 (원값)

| 참가자 | 만족도(1~5) | 재플레이 | 추천(0~10) | 대표 발언 |
|---|---|---|---|---|
| | | | | |

평균을 쓰지 않는다. 값을 그대로 나열한다.

## C-4. 제작 의도 비교 통합 (Part B만)

Part B의 불일치 항목을 모은다. 사용자 경험 통합(C-1)과 **섞지 않는다.**

| 통합 ID | Part A ID | 의도 | 불일치 유형 | 오너가 정할 것 |
|---|---|---|---|---|
| | | | | |

## C-5. 우선순위 제안 (제안만)

| 순위 | 통합 ID | 이유 (심각도·인원·영향) |
|---|---|---|
| 1 | | |

## C-6. 한계

- 이 통합으로 알 수 없는 것을 적는다.
