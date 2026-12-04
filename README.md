# Nth-Life
Nth Life: Idle Life Simulator

## 문서
| 문서 | 내용 |
|---|---|
| [인생방치_기획서_v3.md](docs/인생방치_기획서_v3.md) | 방치형 인생 시뮬레이션 기획서 v3 |
| [인생방치_개발명세서.md](docs/인생방치_개발명세서.md) | 개발 명세서 (Unity, Firebase, AdMob, Unity IAP) |
| [기능_정리_필수_추가개선.md](docs/기능_정리_필수_추가개선.md) | 필수 기능, MVP 범위 확인 필요 항목, 추가 개선 기능 정리 |
| [결정사항.md](docs/결정사항.md) | MVP 범위 결정 사항(1~7차), Unity 프로젝트 결정(8차), 개발 착수 준비 결정(9차), 오너 확인 결정(10·11차), 계획 문서 점검 뒤 결정(12차), 새 문서 남은 항목 결정(13차), 로또·적금·대출·주식 결정(14차), 노후·학력·장학금 결정(15차), 다음 항목 결정(16차)과 남은 결정 항목 |
| [프로토타입_명세.md](docs/프로토타입_명세.md) | 로드맵 1단계(학창 시절) 프로토타입 상세 명세 |
| [프로토타입_수치초안.md](docs/프로토타입_수치초안.md) | 프로토타입 수치 초안 v2와 시뮬레이션 결과 |
| [맥_개발환경_구성.md](docs/맥_개발환경_구성.md) | Mac 로컬 개발 환경 구성 절차 |
| [리스크_관리.md](docs/리스크_관리.md) | 기존 문서에 흩어진 리스크와 대응 정리 |
| [개발_가이드.md](docs/개발_가이드.md) | C# 코드 작성 규칙(Microsoft·Unity 공식 문서 기준), Git 규칙 |
| [Unity_화면_띄우기_가이드.md](docs/Unity_화면_띄우기_가이드.md) | Unity에서 프로토타입 화면을 띄우는 순서, 화면이 안 나올 때 점검표 (Unity 실행 확인 전 초안) |
| [게임_흐름.md](docs/게임_흐름.md) | 인생 전체 흐름, 프로토타입 상태 전이와 한 칸 처리 순서 |
| [UI_UX_설계.md](docs/UI_UX_설계.md) | 화면 공통 원칙 (세로 고정, uGUI, 안전 영역) |
| [화면_명세.md](docs/화면_명세.md) | 프로토타입 화면 6개·팝업 2개와 MVP 화면 16개·팝업 5개의 구성·수용 기준 |
| [기술설계_로드맵1단계.md](docs/기술설계_로드맵1단계.md) | 로드맵 1단계(프로토타입) 코드 구조, 데이터 읽기, 테스트, 작업 순서 |
| [기술설계_로드맵2단계.md](docs/기술설계_로드맵2단계.md) | 로드맵 2단계(서버 시간, 나이 시계, 방치 수입, 오프라인 보상, 저장) 구조, 처리 순서, 테스트, 작업 순서 |
| [MVP_수치초안_고교_취업.md](docs/MVP_수치초안_고교_취업.md) | 고등학교~취업 수치 초안 v3와 시뮬레이션 결과 |
| [MVP_수치초안_인생전체.md](docs/MVP_수치초안_인생전체.md) | 대학 이후~인생 끝 수치 초안 v1과 계산 예 (연봉, 직장, 돈·가족, 재테크, 엔딩, 환생석) |
| [콘텐츠_목록.md](docs/콘텐츠_목록.md) | 면접 질문, 승진 시험 문제, 업적 목록 초안 (제안) |
| [저장_데이터_설계.md](docs/저장_데이터_설계.md) | 세이브 구조, 저장 시점, 오프라인 보류 기록 방식 (제안) |
| [프로토타입_결과.md](docs/프로토타입_결과.md) | 프로토타입 결과 기록 양식 (결과는 직접 해 본 뒤 채움) |
| [세션_답변_정리와_할_일.md](docs/세션_답변_정리와_할_일.md) | 2026-11-28~29 작업 세션의 답변 정리와 남은 할 일 |

## 도구
| 도구 | 내용 |
|---|---|
| [tools/prototype_sim](tools/prototype_sim/) | 프로토타입 수치 시뮬레이터 (`python3 sim.py params_draft_v2.json`), 고교~취업 시뮬레이터 (`python3 -I sim_high.py params_high_draft_v3.json`), 대학 이후 계산 예 (`python3 -I life_calc.py params_life_draft_v4.json`) |
| [tools/data_export](tools/data_export/) | 수치 초안 → 게임 데이터 변환(`convert_prototype.py`), 결과 확인(`verify_prototype.py`) |
| [prototype_code](prototype_code/) | 프로토타입 C# 로직과 Edit Mode 테스트 (Built-in 2D 프로젝트를 다시 올린 뒤 `Assets/_Project/`로 옮김, 결정 213, `cd prototype_code/dotnet && dotnet test Tests/NthLife.Core.Tests.csproj`) |
| [tools/content_gen](tools/content_gen/) | 문제 은행·면접 질문 초안 생성 (`python3 -I make_question_bank.py ../../data/mvp_draft`) |
| [data/mvp_draft](data/mvp_draft/) | MVP 콘텐츠 초안 JSON (문제 은행 180문항, 면접 질문 30개, 모두 제안) |
| [data/prototype](data/prototype/) | 프로토타입 게임 데이터 JSON (Unity 프로젝트의 `Assets/_Project/Data/Prototype/`로 내보냄) |

## 문서 관리
| 문서 | 내용 |
|---|---|
| [docs/INDEX.md](docs/INDEX.md) | 문서 인덱스, 43개 문서 체계 적용 판단, 문서 참조 관계 |
| [PROJECT_PROFILE.md](PROJECT_PROFILE.md) | 저장소 조사 결과, 미확정 사항, 문서 간 불일치 |
| [DESIGN.md](DESIGN.md) | 문서 우선순위와 영역별 원본 문서 |
| [PLAN.md](PLAN.md) | 문서 체계 도입 계획과 진행 상태 |
| [docs/WORKFLOW.md](docs/WORKFLOW.md) | 결정·문서 수정 절차 |
| [docs/ROLES_AND_RESPONSIBILITIES.md](docs/ROLES_AND_RESPONSIBILITIES.md) | 역할과 책임 (1인 개발 기준) |
| [docs/templates/DOCUMENT_TEMPLATE.md](docs/templates/DOCUMENT_TEMPLATE.md) | 새 문서 틀 |
| [CLAUDE.md](CLAUDE.md), [AGENTS.md](AGENTS.md) | AI 에이전트 작업 규칙 |
