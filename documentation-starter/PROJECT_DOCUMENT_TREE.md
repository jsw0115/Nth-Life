# 권장 문서 구조

아래 구조는 신규 폴더를 강제하는 명령이 아니다. Claude Code가 기존 저장소의 문서 규칙을 조사하고, 이미 존재하는 구조에 맞춰 매핑하기 위한 목표 구조 예시다.

```text
<existing-game-project>/
├── README.md                         # 기존 README 유지·보완
├── CLAUDE.md                         # Claude Code 핵심 지침
├── AGENTS.md                         # 공통 에이전트 규칙(필요 시)
├── PLAN.md                           # 문서화 도입 및 프로젝트 실행 계획
├── DESIGN.md                         # 디자인 문서 상위 기준
├── PROJECT_PROFILE.md                # 실제 프로젝트 조사 결과
├── CLAUDE_SETUP_PROMPT.md             # 상세 실행 프롬프트
├── CLAUDE_QUICK_PROMPT.md              # 빠른 실행 프롬프트
├── docs/
│   ├── README.md
│   ├── INDEX.md
│   ├── WORKFLOW.md
│   ├── ROLES_AND_RESPONSIBILITIES.md
│   ├── 01_planning/
│   │   ├── GAME_CONCEPT.md
│   │   ├── GAME_PITCH.md
│   │   ├── MARKET_RESEARCH.md
│   │   └── PROJECT_CHARTER.md
│   ├── 02_game_design/
│   │   ├── GDD.md
│   │   ├── SYSTEM_DESIGN.md
│   │   ├── GAME_FLOW.md
│   │   ├── CONTENT_DESIGN.md
│   │   ├── LEVEL_DESIGN.md
│   │   ├── GAME_BALANCE.md
│   │   └── WORLD_LORE.md
│   ├── 03_ui_ux_art/
│   │   ├── UI_UX_DESIGN.md
│   │   ├── SCREEN_SPECIFICATION.md
│   │   ├── ART_GUIDE.md
│   │   ├── ANIMATION_GUIDE.md
│   │   └── SOUND_DESIGN.md
│   ├── 04_technical/
│   │   ├── TECHNICAL_DESIGN.md
│   │   ├── ARCHITECTURE.md
│   │   ├── DATA_DESIGN.md
│   │   ├── DEVELOPMENT_GUIDE.md
│   │   └── BUILD_DEPLOYMENT.md
│   ├── 05_project_management/
│   │   ├── PROJECT_SCHEDULE.md
│   │   ├── WBS.md
│   │   ├── RISK_MANAGEMENT.md
│   │   ├── DECISION_LOG.md
│   │   └── CHANGELOG.md
│   ├── 06_production/
│   │   ├── PROTOTYPE_PLAN.md
│   │   ├── PROTOTYPE_RESULT.md
│   │   ├── VERTICAL_SLICE.md
│   │   ├── ASSET_LIST.md
│   │   └── DEVELOPMENT_REPORT.md
│   ├── 07_qa/
│   │   ├── TEST_PLAN.md
│   │   ├── TEST_CASES.md
│   │   ├── BUG_REPORT.md
│   │   ├── PERFORMANCE_REPORT.md
│   │   ├── BALANCE_TEST.md
│   │   └── QA_REPORT.md
│   ├── 08_release/
│   │   ├── RELEASE_PLAN.md
│   │   ├── PATCH_NOTES.md
│   │   ├── USER_GUIDE.md
│   │   ├── OPERATIONS_GUIDE.md
│   │   ├── ROADMAP.md
│   │   └── POSTMORTEM.md
│   └── templates/
│       ├── DOCUMENT_TEMPLATE.md
│       ├── DECISION_RECORD_TEMPLATE.md
│       ├── TEST_CASE_TEMPLATE.md
│       └── MEETING_NOTES_TEMPLATE.md
└── Assets/                            # 기존 Unity Assets: 변경 금지
```
