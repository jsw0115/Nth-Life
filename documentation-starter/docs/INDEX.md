# 문서 인덱스 및 기존 문서 매핑

이 인덱스는 문서 검색의 시작점이다. 문서 위치는 실제 저장소의 기존 규칙과 통합한 뒤 갱신한다.

## 상위 관리 문서

| 파일 | 목적 | 책임 역할 | 상태 |
|---|---|---|---|
| `../CLAUDE.md` | Claude Code 실행 규칙 | Project Owner / Technical Lead | Draft |
| `../PLAN.md` | 문서 체계 도입 실행 계획 | Producer / Project Owner | Draft |
| `../DESIGN.md` | 디자인 문서 기준 및 관계 | Game Director | Draft |
| `../PROJECT_PROFILE.md` | 프로젝트 실태·근거·미확정 사항 | Claude Code 보조 / Project Owner | Draft |
| `WORKFLOW.md` | 문서 작성·승인·변경 절차 | Project Manager | Draft |
| `ROLES_AND_RESPONSIBILITIES.md` | 직군별 책임 | Producer / Project Owner | Draft |

## 세부 문서 목록

| 분류 | 문서 | 작성 책임 역할 | 핵심 목적 | 상태 | 적용 여부 |
|---|---|---|---|---|---|
| 01_planning | [`GAME_CONCEPT.md`](01_planning/GAME_CONCEPT.md) | Game Designer / Game Director | 게임의 정체성, 핵심 아이디어, 플레이어에게 제공할 핵심 재미와 차별점을 정의한다. | Draft | 조사 후 결정 |
| 01_planning | [`GAME_PITCH.md`](01_planning/GAME_PITCH.md) | Game Director / Producer | 팀 내부 또는 퍼블리셔·투자자·협력자에게 게임의 가치와 방향을 짧게 전달한다. | Draft | 조사 후 결정 |
| 01_planning | [`MARKET_RESEARCH.md`](01_planning/MARKET_RESEARCH.md) | Game Designer / Business Planner / Marketing | 목표 사용자와 유사 게임을 이해하고 포지셔닝 및 차별화 가설을 세운다. | Draft | 조사 후 결정 |
| 01_planning | [`PROJECT_CHARTER.md`](01_planning/PROJECT_CHARTER.md) | Producer / Project Manager / Game Director | 프로젝트 목표, 범위, 성공 기준, 주요 제약과 의사결정 구조를 공식화한다. | Draft | 조사 후 결정 |
| 02_game_design | [`GDD.md`](02_game_design/GDD.md) | Lead Game Designer / Game Director | 게임 전체 경험과 핵심 규칙을 한 곳에서 이해할 수 있는 상위 디자인 기준을 제공한다. | Draft | 조사 후 결정 |
| 02_game_design | [`SYSTEM_DESIGN.md`](02_game_design/SYSTEM_DESIGN.md) | System Designer / Game Designer | 각 게임 시스템이 어떤 조건에서 어떻게 동작하는지 구현 가능한 규칙으로 정의한다. | Draft | 조사 후 결정 |
| 02_game_design | [`GAME_FLOW.md`](02_game_design/GAME_FLOW.md) | Game Designer / System Designer | 플레이어 여정과 게임 상태 전환을 시각화해 누락된 화면·규칙·분기를 찾는다. | Draft | 조사 후 결정 |
| 02_game_design | [`CONTENT_DESIGN.md`](02_game_design/CONTENT_DESIGN.md) | Content Designer / System Designer | 게임에 포함되는 콘텐츠 항목과 생성·해금·획득·소비 규칙을 관리한다. | Draft | 조사 후 결정 |
| 02_game_design | [`LEVEL_DESIGN.md`](02_game_design/LEVEL_DESIGN.md) | Level Designer / Game Designer | 공간 구조, 탐험 동선, 전투 배치, 난이도 곡선을 설계한다. | Draft | 조사 후 결정 |
| 02_game_design | [`GAME_BALANCE.md`](02_game_design/GAME_BALANCE.md) | Balance Designer / System Designer | 성장, 전투, 경제, 난이도의 수치와 공식 및 목표 범위를 일관되게 관리한다. | Draft | 조사 후 결정 |
| 02_game_design | [`WORLD_LORE.md`](02_game_design/WORLD_LORE.md) | Narrative Designer / Scenario Writer | 세계관·인물·사건의 일관성을 유지하고 콘텐츠 제작의 서사 기준을 제공한다. | Draft | 조사 후 결정 |
| 03_ui_ux_art | [`UI_UX_DESIGN.md`](03_ui_ux_art/UI_UX_DESIGN.md) | UI/UX Designer | 플레이어가 정보를 이해하고 게임 기능을 사용할 수 있도록 전체 경험과 화면 구조를 설계한다. | Draft | 조사 후 결정 |
| 03_ui_ux_art | [`SCREEN_SPECIFICATION.md`](03_ui_ux_art/SCREEN_SPECIFICATION.md) | UI Designer / UI Programmer / System Designer | 각 화면을 구현하고 테스트할 수 있도록 요소와 동작을 상세 정의한다. | Draft | 조사 후 결정 |
| 03_ui_ux_art | [`ART_GUIDE.md`](03_ui_ux_art/ART_GUIDE.md) | Art Director / Lead Artist | 캐릭터·배경·UI 등 시각 자산의 스타일과 제작 규격을 통일한다. | Draft | 조사 후 결정 |
| 03_ui_ux_art | [`ANIMATION_GUIDE.md`](03_ui_ux_art/ANIMATION_GUIDE.md) | Animator / Animation Lead / Game Designer | 캐릭터·오브젝트의 동작, 전환, 이벤트 시점을 일관되게 제작한다. | Draft | 조사 후 결정 |
| 03_ui_ux_art | [`SOUND_DESIGN.md`](03_ui_ux_art/SOUND_DESIGN.md) | Sound Designer / Audio Lead | 게임의 분위기와 상태 피드백을 사운드로 표현하고 오디오 동작을 정의한다. | Draft | 조사 후 결정 |
| 04_technical | [`TECHNICAL_DESIGN.md`](04_technical/TECHNICAL_DESIGN.md) | Technical Director / Technical Lead | 프로젝트에서 사용할 기술, 기술적 제약, 구현 방침과 선택 근거를 기록한다. | Draft | 조사 후 결정 |
| 04_technical | [`ARCHITECTURE.md`](04_technical/ARCHITECTURE.md) | Software Architect / Technical Lead | 게임의 모듈·컴포넌트·의존성과 데이터 흐름을 정의해 변경 영향을 관리한다. | Draft | 조사 후 결정 |
| 04_technical | [`DATA_DESIGN.md`](04_technical/DATA_DESIGN.md) | System Designer / Game Programmer | 게임 데이터의 구조·식별자·참조·직렬화·저장 규칙을 통일한다. | Draft | 조사 후 결정 |
| 04_technical | [`DEVELOPMENT_GUIDE.md`](04_technical/DEVELOPMENT_GUIDE.md) | Technical Lead / Lead Programmer | 팀과 에이전트가 동일한 환경·코드 규칙·Git 절차로 개발하게 한다. | Draft | 조사 후 결정 |
| 04_technical | [`BUILD_DEPLOYMENT.md`](04_technical/BUILD_DEPLOYMENT.md) | Build Engineer / Technical Lead | 반복 가능한 플랫폼별 빌드와 배포를 수행하고 결과를 추적한다. | Draft | 조사 후 결정 |
| 05_project_management | [`PROJECT_SCHEDULE.md`](05_project_management/PROJECT_SCHEDULE.md) | Producer / Project Manager | 단계·마일스톤·선후 관계와 목표 완료 시점을 관리한다. | Draft | 조사 후 결정 |
| 05_project_management | [`WBS.md`](05_project_management/WBS.md) | Project Manager / Discipline Leads | 프로젝트 산출물을 실행 가능한 작은 작업으로 분해하고 책임을 배정한다. | Draft | 조사 후 결정 |
| 05_project_management | [`RISK_MANAGEMENT.md`](05_project_management/RISK_MANAGEMENT.md) | Producer / Project Manager / Technical Lead | 일정·기술·품질·사업 리스크를 조기에 발견하고 대응 계획을 세운다. | Draft | 조사 후 결정 |
| 05_project_management | [`DECISION_LOG.md`](05_project_management/DECISION_LOG.md) | Decision Owner / Project Manager | 설계·기술·범위 변경이 왜 결정되었는지 추적한다. | Draft | 조사 후 결정 |
| 05_project_management | [`CHANGELOG.md`](05_project_management/CHANGELOG.md) | Developer / Release Manager / Project Manager | 버전별 기능 추가·수정·삭제와 사용자 영향 사항을 추적한다. | Draft | 조사 후 결정 |
| 06_production | [`PROTOTYPE_PLAN.md`](06_production/PROTOTYPE_PLAN.md) | Game Designer / Technical Lead | 핵심 재미나 기술적 불확실성을 빠르고 저비용으로 검증한다. | Draft | 조사 후 결정 |
| 06_production | [`PROTOTYPE_RESULT.md`](06_production/PROTOTYPE_RESULT.md) | Game Designer / Programmer / Game Director | 가설을 실제로 검증한 결과와 다음 결정의 근거를 남긴다. | Draft | 조사 후 결정 |
| 06_production | [`VERTICAL_SLICE.md`](06_production/VERTICAL_SLICE.md) | Game Director / Producer / Discipline Leads | 최종 게임에 가까운 품질의 대표 구간을 제작해 전체 제작 가능성과 품질 기준을 검증한다. | Draft | 조사 후 결정 |
| 06_production | [`ASSET_LIST.md`](06_production/ASSET_LIST.md) | Art Director / Artists / Animator / Sound Designer | 게임 리소스의 위치, 제작·검수 상태, 라이선스 및 사용처를 추적한다. | Draft | 조사 후 결정 |
| 06_production | [`DEVELOPMENT_REPORT.md`](06_production/DEVELOPMENT_REPORT.md) | Discipline Lead / Developer / Project Manager | 계획 대비 실제 진행, 장애, 다음 작업 및 의사결정 필요 사항을 공유한다. | Draft | 조사 후 결정 |
| 07_qa | [`TEST_PLAN.md`](07_qa/TEST_PLAN.md) | QA Lead / QA Engineer | 테스트 범위, 접근법, 환경, 일정, 진입·종료 기준을 정의한다. | Draft | 조사 후 결정 |
| 07_qa | [`TEST_CASES.md`](07_qa/TEST_CASES.md) | QA Engineer / System Designer | 기능·요구사항을 반복 가능하고 판정 가능한 절차로 검증한다. | Draft | 조사 후 결정 |
| 07_qa | [`BUG_REPORT.md`](07_qa/BUG_REPORT.md) | QA Engineer / Developer | 발견된 결함을 재현·우선순위화하고 수정과 재검증까지 추적한다. | Draft | 조사 후 결정 |
| 07_qa | [`PERFORMANCE_REPORT.md`](07_qa/PERFORMANCE_REPORT.md) | Performance Engineer / Client Programmer | 목표 플랫폼에서 프레임·메모리·로딩 등의 성능과 병목을 측정한다. | Draft | 조사 후 결정 |
| 07_qa | [`BALANCE_TEST.md`](07_qa/BALANCE_TEST.md) | Balance Designer / QA Engineer | 실제 플레이 결과로 난이도·성장·경제 설계의 타당성을 검증한다. | Draft | 조사 후 결정 |
| 07_qa | [`QA_REPORT.md`](07_qa/QA_REPORT.md) | QA Lead / QA Manager | 테스트 결과와 잔여 결함·위험을 종합해 품질 상태와 출시 권고를 전달한다. | Draft | 조사 후 결정 |
| 08_release | [`RELEASE_PLAN.md`](08_release/RELEASE_PLAN.md) | Producer / Release Manager / Game Director | 출시 범위와 일정, 준비 조건, 승인 및 롤백 절차를 관리한다. | Draft | 조사 후 결정 |
| 08_release | [`PATCH_NOTES.md`](08_release/PATCH_NOTES.md) | Developer / QA / Release Manager / Community | 업데이트된 내용을 사용자가 이해할 수 있도록 전달한다. | Draft | 조사 후 결정 |
| 08_release | [`USER_GUIDE.md`](08_release/USER_GUIDE.md) | Game Designer / UX Writer / Support | 플레이어가 설치·조작·기능 사용 및 문제 해결을 할 수 있도록 안내한다. | Draft | 조사 후 결정 |
| 08_release | [`OPERATIONS_GUIDE.md`](08_release/OPERATIONS_GUIDE.md) | Operations / DevOps / Server Engineer | 서비스 운영, 모니터링, 장애 대응 및 복구를 표준화한다. | Draft | 조사 후 결정 |
| 08_release | [`ROADMAP.md`](08_release/ROADMAP.md) | Game Director / Producer / Content Lead | 향후 기능·콘텐츠·개선 방향과 우선순위를 공유한다. | Draft | 조사 후 결정 |
| 08_release | [`POSTMORTEM.md`](08_release/POSTMORTEM.md) | Game Director / Producer / Entire Team | 개발·출시·운영에서 얻은 교훈을 비난 없이 정리하고 다음 프로젝트에 반영한다. | Draft | 조사 후 결정 |

## 기존 프로젝트 문서 매핑

Claude Code는 아래 표를 기존 문서를 조사한 후 채운다. 기존 문서를 무조건 이동하거나 이름 변경하지 않는다.

| 기존 파일 경로 | 기존 목적 | 대응 문서 | 조치 | 근거 및 비고 |
|---|---|---|---|---|
| 조사 후 작성 | 확인 필요 | 해당 문서 링크 | 재사용 / 보완 / 참조 / 신규 제안 | 확인 필요 |

## 문서 적용 판단

- 필수: 현재 프로젝트의 핵심 범위에 직접 필요한 문서
- 조건부: 온라인 기능, 경제 시스템, 내러티브, 복잡한 레벨 등 실제 적용 시 작성
- 해당 없음: 해당 기능이 없음을 확인한 경우 사유 기록
- 미확정: 프로젝트 구조만으로 판단할 수 없어 오너 확인이 필요한 경우

## 문서 품질 기준

1. 프로젝트 사실에는 근거 경로 또는 결정 기록을 연결한다.
2. 초안·미확정 내용은 승인된 요구사항처럼 사용하지 않는다.
3. 한 가지 기준은 하나의 원본 문서에서 관리한다.
4. 중요한 요구사항은 테스트 케이스 또는 검증 방법과 연결한다.
5. 문서 변경 시 이 인덱스와 관련 링크를 갱신한다.
