# 게임 개발 문서 역할과 책임

> 아래 직군은 일반적인 역할 구분이다. 회사 규모·장르·프로젝트에 따라 한 사람이 여러 역할을 겸할 수 있으며, 실제 조직의 직책과 동일하다고 가정하지 않는다.

| 역할 | 주요 책임 | 대표 문서 |
|---|---|---|
| Game Director | 게임의 비전·핵심 경험·최종 디자인 방향 | GAME_CONCEPT, GDD, GAME_PITCH, WORLD_LORE |
| Game Designer | 플레이 규칙·경험·진행 구조 | GDD, GAME_FLOW, SYSTEM_DESIGN |
| System Designer | 전투·성장·인벤토리·스킬 등 시스템 규칙 | SYSTEM_DESIGN, GAME_BALANCE, DATA_DESIGN |
| Content Designer | 몬스터·아이템·퀘스트·콘텐츠 구성 | CONTENT_DESIGN |
| Level Designer | 맵·스테이지·동선·난이도 배치 | LEVEL_DESIGN |
| Narrative Designer / Scenario Writer | 세계관·캐릭터·스토리 | WORLD_LORE |
| UI/UX Designer | 사용자 흐름·정보 구조·상호작용 | UI_UX_DESIGN, SCREEN_SPECIFICATION |
| Art Director / Artist | 시각 스타일·캐릭터·배경·에셋 | ART_GUIDE, ASSET_LIST |
| Animator | 애니메이션 상태·동작·이벤트 | ANIMATION_GUIDE |
| Sound Designer | BGM·효과음·오디오 규칙 | SOUND_DESIGN |
| Technical Director / Technical Lead | 기술 방향·구현 구조·기술 위험 | TECHNICAL_DESIGN, ARCHITECTURE, DEVELOPMENT_GUIDE |
| Game Programmer | 기능 구현·데이터·디버깅 | ARCHITECTURE, DATA_DESIGN, DEVELOPMENT_GUIDE |
| Build Engineer / DevOps | 빌드·자동화·배포 환경 | BUILD_DEPLOYMENT, OPERATIONS_GUIDE |
| Producer / Project Manager | 범위·일정·인력·리스크·의사결정 조율 | PROJECT_CHARTER, PROJECT_SCHEDULE, WBS, RISK_MANAGEMENT |
| QA Lead / QA Engineer | 테스트 전략·결함 관리·품질 평가 | TEST_PLAN, TEST_CASES, BUG_REPORT, QA_REPORT |
| Balance Designer | 난이도·성장·경제 수치 검증 | GAME_BALANCE, BALANCE_TEST |
| Release Manager | 출시 준비·버전·배포 공지 | RELEASE_PLAN, PATCH_NOTES |
| Operations / Support | 서비스 운영·장애 대응·사용자 지원 | OPERATIONS_GUIDE, USER_GUIDE |

## 1인 개발 시 권장 역할 겸임

| 실제 담당자 | 겸임 가능한 역할 | 주의점 |
|---|---|---|
| 1인 개발자 | Project Owner, Game Director, Designer, Programmer, QA | 작성과 검토를 혼자 하더라도 승인 전 체크리스트로 자기 검토를 수행한다. |
| Claude Code | 조사 보조, 초안 작성, 코드·문서 탐색, 테스트 케이스 제안 | 최종 승인자나 실제 플레이 테스트를 수행한 사람처럼 표현하지 않는다. |
| 외부 테스터 | QA / UX 피드백 제공 | 관찰 사실과 개인 의견을 구분해 기록한다. |

## 책임 원칙

- 작성자는 내용을 구체화하고 근거를 표시한다.
- 검토자는 다른 관점에서 누락·충돌·실현 가능성을 확인한다.
- 승인자는 범위와 위험을 이해하고 기준으로 사용할지 결정한다.
- 한 사람이 여러 역할을 맡더라도 문서에는 역할을 명시한다.
