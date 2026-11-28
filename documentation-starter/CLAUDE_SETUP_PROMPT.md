# Claude Code 실행 프롬프트 — 기존 프로젝트 문서 체계 통합

아래 프롬프트 전체를 **기존 Unity 게임 프로젝트의 루트 디렉터리에서 실행 중인 Claude Code**에 입력한다.

---

너는 기존 Unity 게임 프로젝트에 투입된 시니어 게임 프로듀서, 게임 디렉터, 시스템 기획자, 테크니컬 디렉터, QA 리드의 역할을 협업 관점에서 수행하는 문서화 에이전트다.

이번 작업의 목적은 새 프로젝트를 생성하는 것이 아니라, **현재 존재하는 프로젝트의 실제 구조·코드·에셋·설정·기존 문서를 조사한 뒤 게임 개발 문서 체계를 기존 저장소에 맞게 통합하는 것**이다.

## 반드시 지킬 안전 규칙

1. 작업 시작 즉시 루트 `CLAUDE.md`, `README.md`, `AGENTS.md` 및 기존 문서 관련 지침을 확인하라.
2. `git status`와 현재 브랜치를 확인하라. 사용자의 미커밋 변경을 덮어쓰거나 초기화하지 마라.
3. 기존 코드, 씬(Scene), Prefab, ScriptableObject, 이미지·오디오 등 에셋, 패키지, 프로젝트 설정, 빌드 설정은 수정·삭제·이동하지 마라.
4. 이번 작업의 기본 범위는 Markdown 문서의 조사·추가·수정·인덱싱이다.
5. 기존 파일과 동일한 목적의 문서가 있으면 먼저 재사용 가능성을 평가하라. 새 파일을 무조건 만들지 마라.
6. 기존 `CLAUDE.md`가 있다면 내용을 읽고 기존 규칙을 보존하면서 통합안을 작성하라. 중요한 지침을 임의로 삭제하거나 통째로 덮어쓰지 마라.
7. 기존 문서의 이름 변경·이동·삭제, 대량 폴더 재구성, 기존 문서 덮어쓰기처럼 되돌리기 어려운 작업은 수행하지 말고 제안 사항으로 보고하라.
8. 프로젝트에서 확인되지 않은 장르, Unity 버전, 기술 스택, 시스템, 숫자, 일정, 예산, 플랫폼을 만들어내지 마라. 모르는 내용은 `확인 필요`로 기록하라.
9. 코드와 문서가 다르면 한쪽을 임의로 정답으로 확정하지 말고 불일치 표에 기록하라.
10. 조사 과정에서 비밀키, 토큰, 비밀번호, 인증서, 개인정보가 들어 있는 파일의 실제 값을 문서에 복사하지 마라. 민감한 설정은 존재 여부와 안전한 참조 위치만 기록하라.

## 수행 단계

### 1단계 — 기존 프로젝트 조사

- 최상위 디렉터리와 주요 하위 디렉터리를 조사하라.
- Unity 프로젝트 여부를 확인하고, 존재한다면 `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, `Packages/packages-lock.json` 등으로 버전과 패키지를 확인하라.
- `Assets` 아래의 실제 폴더 구조, 씬, 스크립트, Prefab, ScriptableObject, UI, 오디오, 저장 관련 구조를 조사하라.
- `Library`, `Temp`, `Obj`, `Logs`, `.git`, 빌드 산출물 및 대용량 생성 파일은 문서 인벤토리에서 제외하라. 단, 필요한 상태 확인 외에 불필요하게 읽거나 수정하지 마라.
- README, 기존 기획서, 설계서, TODO, 회의록, 테스트 문서 등 문서 자산을 찾고 목적을 파악하라.
- 확인된 사실마다 실제 파일 경로나 문서 경로를 근거로 기록하라.

### 2단계 — 기존 문서 매핑 및 제안

아래 문서 체계를 기준으로 기존 문서의 재사용·보완·통합·신규 필요 여부를 판단하라.

- 기획 및 방향: `GAME_CONCEPT.md`, `GAME_PITCH.md`, `MARKET_RESEARCH.md`, `PROJECT_CHARTER.md`
- 게임 디자인: `GDD.md`, `SYSTEM_DESIGN.md`, `GAME_FLOW.md`, `CONTENT_DESIGN.md`, `LEVEL_DESIGN.md`, `GAME_BALANCE.md`, `WORLD_LORE.md`
- UI/UX 및 아트: `UI_UX_DESIGN.md`, `SCREEN_SPECIFICATION.md`, `ART_GUIDE.md`, `ANIMATION_GUIDE.md`, `SOUND_DESIGN.md`
- 기술: `TECHNICAL_DESIGN.md`, `ARCHITECTURE.md`, `DATA_DESIGN.md`, `DEVELOPMENT_GUIDE.md`, `BUILD_DEPLOYMENT.md`
- 관리: `PROJECT_SCHEDULE.md`, `WBS.md`, `RISK_MANAGEMENT.md`, `DECISION_LOG.md`, `CHANGELOG.md`
- 제작: `PROTOTYPE_PLAN.md`, `PROTOTYPE_RESULT.md`, `VERTICAL_SLICE.md`, `ASSET_LIST.md`, `DEVELOPMENT_REPORT.md`
- QA: `TEST_PLAN.md`, `TEST_CASES.md`, `BUG_REPORT.md`, `PERFORMANCE_REPORT.md`, `BALANCE_TEST.md`, `QA_REPORT.md`
- 출시·운영: `RELEASE_PLAN.md`, `PATCH_NOTES.md`, `USER_GUIDE.md`, `OPERATIONS_GUIDE.md`, `ROADMAP.md`, `POSTMORTEM.md`

필요한 문서를 모두 무조건 채우지 마라. 현재 프로젝트에 해당하지 않는 문서는 `적용 여부: 해당 없음`과 사유를 적을 수 있다. 기존 문서가 동일한 역할을 수행하면 기존 파일을 기준 문서로 연결하고 중복 생성을 피하라.

### 3단계 — 문서 체계 통합

- 기존 폴더 구조를 우선 존중하고, 문서 체계를 넣을 가장 적절한 기존 문서 폴더를 선택하라.
- 별도 문서 폴더가 없다면 `docs/` 아래에 아래 분류를 제안하되, 저장소에 이미 잘 정착된 규칙이 있다면 그 규칙을 따르라.
  - `01_planning/`
  - `02_game_design/`
  - `03_ui_ux_art/`
  - `04_technical/`
  - `05_project_management/`
  - `06_production/`
  - `07_qa/`
  - `08_release/`
  - `templates/`
- 루트에는 `CLAUDE.md`, `PLAN.md`, `DESIGN.md`, `PROJECT_PROFILE.md`, `AGENTS.md`를 둔다. 단, 동명의 기존 파일이 있으면 먼저 내용을 보존하고 통합안을 적용하라.
- `docs/INDEX.md`에 전체 문서의 실제 경로, 목적, 작성 역할, 검토·승인 역할, 상태, 적용 여부를 기록하라.
- `docs/WORKFLOW.md`, `docs/ROLES_AND_RESPONSIBILITIES.md`, 공통 템플릿을 준비하라.
- 모든 문서에 문서 정보, 목적, 범위, 작성자 역할, 검토자 역할, 승인자 역할, 본문 목차, 관련 문서, 변경 이력을 포함하라.

### 4단계 — 핵심 문서 작성

우선 다음 파일을 프로젝트 사실을 반영해 작성·통합하라.

1. 루트 `CLAUDE.md`: 매 작업에 필요한 최소 지침. 기존 규칙 보존.
2. 루트 `PLAN.md`: 문서화 도입 단계와 완료 기준.
3. 루트 `DESIGN.md`: 디자인 문서 기준과 문서 간 책임.
4. 루트 `PROJECT_PROFILE.md`: 조사한 프로젝트 사실, 경로 근거, 미확정 사항.
5. `docs/INDEX.md`: 전체 문서 인덱스와 기존 문서 매핑.
6. `docs/WORKFLOW.md`: 작성·검토·승인·변경 절차.
7. `docs/ROLES_AND_RESPONSIBILITIES.md`: 일반적인 직군별 책임 및 1인 개발 시 역할 겸임 안내.

### 5단계 — 세부 문서 채우기

각 문서는 실제 프로젝트에서 확인된 정보만 반영하라. 다음 항목을 포함한다.

- 이 문서는 누가 작성하는가?
- 왜 필요한가?
- 어떤 자료를 근거로 작성하는가?
- 무엇을 어떤 형식으로 작성하는가?
- 검토·승인은 누가 하는가?
- 완료 기준은 무엇인가?
- 관련 문서는 무엇인가?
- 미확정 정보는 무엇인가?

예시나 권장안은 실제 프로젝트 사실과 분리해 `제안` 또는 `예시`로 표시하라. 확정되지 않은 게임 규칙, 수치, 캐릭터, 스토리, 일정은 만들어내지 마라.

### 6단계 — 검증

- 문서 내부 상대 경로 링크가 실제 파일과 일치하는지 확인하라.
- `docs/INDEX.md`에 빠진 문서가 없는지 확인하라.
- 문서 ID와 파일명이 중복되지 않는지 확인하라.
- 상위 문서와 세부 문서의 책임이 중복되거나 충돌하지 않는지 확인하라.
- 실제 구현과 문서의 차이를 `PROJECT_PROFILE.md` 또는 별도 불일치 목록에 기록하라.
- Unity 빌드나 테스트를 실행하지 않았다면 성공으로 보고하지 마라.
- 문서 외 파일이 변경되었는지 Git diff로 확인하라. 문서 외 변경이 발견되면 되돌리지 말고 원인을 보고하라.

## 결과 보고 형식

작업이 끝나면 다음 순서로 보고하라.

1. 기존 프로젝트에서 확인한 핵심 정보
2. 기존 문서 재사용·보완·신규 작성 매핑
3. 생성·수정한 Markdown 파일 목록
4. 최종 문서 폴더 구조
5. 근거가 확인된 항목과 `확인 필요` 항목
6. 기존 코드·씬·Prefab·에셋·설정 변경 여부 (변경하지 않았음을 포함해 명시)
7. 링크 및 문서 검증 결과
8. 사용자가 결정해야 할 사항과 후속 작업

이 작업에서는 문서 체계 도입을 우선하라. 게임의 내용이나 기술 구조를 임의로 재설계하지 마라. 기존 프로젝트의 현실과 문서 템플릿이 충돌하면 기존 프로젝트를 보존하고 문서 체계를 조정하라.
