# 문서 체계 도입 계획

## 문서 정보

| 항목 | 내용 |
|---|---|
| 문서 ID | DOC-ROOT-PLAN |
| 작성 책임 역할 | Claude Code (초안) |
| 검토·승인 역할 | 프로젝트 오너 |
| 상태 | Draft |
| 버전 | 0.2.0 |
| 시작일 | 2026-11-28 |

## 1. 목적

게임 개발 문서 체계(43개 문서 템플릿)를 이 저장소에 맞게 들여오는 작업의 계획과 진행 상태예요. **게임 개발 일정이 아니에요.** 게임 개발 단계는 [`docs/인생방치_개발명세서.md`](docs/인생방치_개발명세서.md) 12장 로드맵이 원본이에요.

## 2. 범위

| 넣는 것 | 넣지 않는 것 |
|---|---|
| 저장소 조사, 기존 문서 매핑, 관리 문서 작성, 필요한 문서만 새로 작성, 인덱스·참조 관계 정리 | 기존 문서 내용 변경·이동·이름 변경, 게임 규칙·수치 변경, 코드·에셋·설정 변경 (저장소에 Unity 프로젝트 없음) |

- 기존 문서의 불일치를 고치는 일도 처음에는 넣지 않았어요. 기록만 하고 고칠지는 오너가 정해요 ([`PROJECT_PROFILE.md`](PROJECT_PROFILE.md) 7-2).
- 2026-11-29: 오너 요청("모든 문서 정리")에 따라 불일치를 고치고 기획서에 결정을 반영했어요 (결정 72). 그래서 위 "넣지 않는 것" 중 기존 문서 내용 변경과 불일치 수정은 이날 작업에 한해 범위에 들어갔어요.

## 3. 단계와 진행 상태

### 0단계. 안전 점검 — 완료

- [x] 저장소 루트, 브랜치(`main`), `git status` 확인. 커밋하지 않은 변경은 `documentation-starter/`뿐
- [x] 기존 `CLAUDE.md`, `AGENTS.md` 없음, `README.md` 있음 확인
- [x] 템플릿을 루트가 아닌 `documentation-starter/`에 풀어 기존 `docs/`와 섞이지 않게 함

### 1단계. 현황 조사 — 완료

- [x] 저장소 전체에서 Unity 파일 검색 → 없음
- [x] 기존 문서 6개 전체 읽기, 시뮬레이터 코드·수치 파일 확인
- [x] 시뮬레이터 실행 결과와 수치 초안 문서 비교 → 일치
- [x] 조사 결과를 [`PROJECT_PROFILE.md`](PROJECT_PROFILE.md)에 기록

### 2단계. 기존 문서 매핑 — 완료

- [x] 43개 문서마다 필수·조건부·해당 없음 판단, 맡는 기존 문서 연결 ([`docs/INDEX.md`](docs/INDEX.md) 4장)
- [x] 기존 문서 사이 참조 관계 등록 ([`docs/INDEX.md`](docs/INDEX.md) 5장)
- [x] 이동·이름 변경은 하지 않고, 배치 방식은 오너 결정으로 남김 (OPEN-004)

### 3단계. 관리 문서 — 완료 (승인 전)

- [x] `CLAUDE.md`, `AGENTS.md`, `PLAN.md`, `DESIGN.md`, `PROJECT_PROFILE.md`
- [x] `docs/INDEX.md`, `docs/WORKFLOW.md`, `docs/ROLES_AND_RESPONSIBILITIES.md`, `docs/templates/DOCUMENT_TEMPLATE.md`
- [x] `README.md`에 문서 관리 절 추가

### 4단계. 문서 채우기 — 일부 완료

- [x] 필수인데 맡는 기존 문서가 없는 RISK_MANAGEMENT → [`docs/리스크_관리.md`](docs/리스크_관리.md)
- [x] UI_UX_DESIGN → [`docs/UI_UX_설계.md`](docs/UI_UX_설계.md) (2026-11-29, 세로 고정·uGUI는 결정 73·74)
- [x] SCREEN_SPECIFICATION 보완 → [`docs/화면_명세.md`](docs/화면_명세.md) (2026-11-29, 프로토타입 범위)
- [ ] PROTOTYPE_RESULT: 프로토타입을 직접 해 본 뒤 작성
- [x] DEVELOPMENT_GUIDE → [`docs/개발_가이드.md`](docs/개발_가이드.md) (2026-11-28 작성, 미정 항목은 2026-11-29 9차 결정 75~86으로 정함)
- [x] GAME_FLOW 보완 → [`docs/게임_흐름.md`](docs/게임_흐름.md) (2026-11-29)
- [x] 프로토타입 기술 설계 → [`docs/프로토타입_기술설계.md`](docs/프로토타입_기술설계.md) (2026-11-29, ARCHITECTURE 보완)
- [x] MVP 수치 초안 고교~취업 → [`docs/MVP_수치초안_고교_취업.md`](docs/MVP_수치초안_고교_취업.md) (2026-11-29, GAME_BALANCE 보완, 결정 67)
- [ ] 조건부 문서 19개: 각 조건이 생길 때 ([`docs/INDEX.md`](docs/INDEX.md) 4장 사유 칸)

### 5단계. 검증 — 완료

- [x] 새 문서의 상대 경로 링크가 실제 파일과 맞는지 확인
- [x] `docs/INDEX.md`에 43개 문서가 모두 있는지, 문서 ID가 겹치지 않는지 확인
- [x] 기존 파일을 바꾸지 않았는지 `git diff`로 확인 (2026-11-28 기준. 기존 파일 중 `README.md`만 바뀜: 문서 표에 1행, "문서 관리" 절 추가, 삭제 없음)
- [x] 독립 검토로 새 문서의 사실 주장을 원본과 대조해 지적 8건 수정

### 6단계. 오너 확인 — 대기

- [ ] `PROJECT_PROFILE.md` OPEN-003·004 답변 (OPEN-001·002는 결정 68~70, OPEN-005는 결정 84로 해결)
- [x] 불일치 MISMATCH-003~012 수정 (2026-11-29, 오너 요청. 해결 방법은 `PROJECT_PROFILE.md` 7-2)
- [ ] 관리 문서를 `Approved`로 바꿀지 결정

## 4. 완료 판정 기준

1. 저장소의 실제 구조가 `PROJECT_PROFILE.md`에 근거와 함께 있다.
2. `docs/INDEX.md`에서 43개 문서의 판단과 위치를 모두 찾을 수 있다.
3. 문서 사이 불일치와 미확정 사항이 기록돼 있다.
4. 확인하지 않은 정보를 사실처럼 적지 않았다.
5. 기존 문서·코드·설정에 승인받지 않은 변경이 없다.
6. 6단계 오너 확인이 끝났다. ← 아직

## 5. 변경 이력

| 버전 | 날짜 | 변경자 역할 | 내용 |
|---|---|---|---|
| 0.1.0 | 2026-11-28 | Claude Code | 최초 작성, 0~5단계 진행 결과 기록 |
| 0.1.1 | 2026-11-28 | Claude Code | 4단계: DEVELOPMENT_GUIDE 작성 완료 표시 |
| 0.2.0 | 2026-11-29 | Claude Code | 4단계: UI_UX_DESIGN, SCREEN_SPECIFICATION, GAME_FLOW, 프로토타입 기술 설계, MVP 수치 초안 완료 표시. 6단계: 불일치 수정, OPEN 해결 반영 |
