# 문서 인덱스

## 문서 정보

| 항목 | 내용 |
|---|---|
| 문서 ID | DOC-INDEX |
| 작성 책임 역할 | Claude Code (조사 보조) |
| 검토·승인 역할 | 프로젝트 오너 |
| 상태 | Approved (결정 104) |
| 버전 | 0.3.45 |
| 작성일 | 2026-11-28 (갱신 2026-12-10) |

이 문서는 문서를 찾는 출발점이에요. 문서를 새로 만들거나 옮기면 이 인덱스도 함께 고쳐요.

- 판단 근거가 된 저장소 조사 결과: [`../PROJECT_PROFILE.md`](../PROJECT_PROFILE.md)
- 문서 사이의 기준과 우선순위: [`../DESIGN.md`](../DESIGN.md)

---

## 1. 관리 문서

| 파일 | 목적 | 작성 역할 | 검토·승인 역할 | 상태 |
|---|---|---|---|---|
| [`../CLAUDE.md`](../CLAUDE.md) | Claude Code 작업 규칙 | Claude Code | 프로젝트 오너 | Approved (결정 104) |
| [`../AGENTS.md`](../AGENTS.md) | 다른 코딩 에이전트용 공통 규칙 | Claude Code | 프로젝트 오너 | Approved (결정 104) |
| [`../PLAN.md`](../PLAN.md) | 문서 체계 도입 계획과 진행 상태 | Claude Code | 프로젝트 오너 | Approved (결정 104) |
| [`../DESIGN.md`](../DESIGN.md) | 디자인 문서의 기준, 우선순위, 영역별 원본 문서 | Claude Code | 프로젝트 오너 | Approved (결정 104) |
| [`../PROJECT_PROFILE.md`](../PROJECT_PROFILE.md) | 저장소 조사 결과, 근거, 미확정 사항, 불일치 | Claude Code | 프로젝트 오너 | Approved (결정 104) |
| [`INDEX.md`](INDEX.md) | 문서 목록, 43개 문서 적용 판단, 참조 관계 | Claude Code | 프로젝트 오너 | Approved (결정 104) |
| [`WORKFLOW.md`](WORKFLOW.md) | 문서 작성·결정·반영 절차 | Claude Code | 프로젝트 오너 | Approved (결정 104) |
| [`ROLES_AND_RESPONSIBILITIES.md`](ROLES_AND_RESPONSIBILITIES.md) | 역할과 1인 개발 겸임 방식 | Claude Code | 프로젝트 오너 | Approved (결정 104) |
| [`templates/DOCUMENT_TEMPLATE.md`](templates/DOCUMENT_TEMPLATE.md) | 새 문서를 만들 때 쓰는 틀 | Claude Code | 프로젝트 오너 | Approved (결정 104) |

## 2. 기존 문서와 도구

문서 체계를 들여오기 전부터 있던 파일이에요. 이름·위치는 바꾸지 않았어요. 내용은 2026-11-29에 9차 결정(72~86)과 불일치 정리에 따라 고친 부분이 있어요 ([`../PROJECT_PROFILE.md`](../PROJECT_PROFILE.md) 9장). 상태는 7개 모두 Approved예요 (결정 103, 각 문서 머리말). 10차 결정(87~107)에 따른 수정은 `PROJECT_PROFILE.md` 9장에 있어요.

| 파일 | 목적 | 맡는 문서 체계 역할 (4장) |
|---|---|---|
| [`인생방치_기획서_v3.md`](인생방치_기획서_v3.md) | 게임 전체 기획 | GDD, GAME_CONCEPT, SYSTEM_DESIGN, CONTENT_DESIGN, WORLD_LORE 등 |
| [`인생방치_개발명세서.md`](인생방치_개발명세서.md) | 기술·구조·데이터·서버·빌드·로드맵 | TECHNICAL_DESIGN, ARCHITECTURE, DATA_DESIGN, BUILD_DEPLOYMENT, PROJECT_SCHEDULE 등 |
| [`기능_정리_필수_추가개선.md`](기능_정리_필수_추가개선.md) | 필수 기능과 추가 개선 기능 분류 | ROADMAP (일부) |
| [`결정사항.md`](결정사항.md) | 결정 1~294과 남은 결정 항목 | DECISION_LOG |
| [`프로토타입_명세.md`](프로토타입_명세.md) | 로드맵 1단계 프로토타입 명세, 데이터 시트·파일 형식(10장) | PROTOTYPE_PLAN, DATA_DESIGN (프로토타입 범위) |
| [`프로토타입_수치초안.md`](프로토타입_수치초안.md) | 프로토타입 수치 초안 v2와 시뮬레이션 결과 | GAME_BALANCE (프로토타입 범위) |
| [`맥_개발환경_구성.md`](맥_개발환경_구성.md) | Mac 로컬 개발 환경 설치 항목과 절차, 로드맵 0단계 완료 확인 | DEVELOPMENT_GUIDE (개발 환경 부분), BUILD_DEPLOYMENT (0단계 실기기 설치 확인) |
| [`../tools/prototype_sim/`](../tools/prototype_sim/) | 수치 초안 시뮬레이터 (`sim.py`, `params_draft_v1.json`, `params_draft_v2.json`) | GAME_BALANCE 보조 도구 |

- `맥_개발환경_구성.md`는 이번 문서 체계 작업과 별도로 `claude/game-planner-app-features-84h3we` 브랜치에서 작성돼 병합 커밋 `c5abed9`로 `main`에 들어왔어요. 2026-11-29에 MISMATCH-010·011을 고치고 Smart Merge 절차(결정 83)를 더했어요.

### 2-1. 2026-11-29에 추가한 도구와 데이터

| 파일 | 목적 | 맡는 문서 체계 역할 |
|---|---|---|
| [`../tools/prototype_sim/sim_high.py`](../tools/prototype_sim/sim_high.py), [`params_high_draft_v1.json`](../tools/prototype_sim/params_high_draft_v1.json), [`params_high_draft_v2.json`](../tools/prototype_sim/params_high_draft_v2.json), [`params_high_draft_v3.json`](../tools/prototype_sim/params_high_draft_v3.json), [`params_high_draft_v4.json`](../tools/prototype_sim/params_high_draft_v4.json) | 고교~취업 수치 초안 시뮬레이터 (v4가 최신. 기존 `sim.py`는 그대로) | GAME_BALANCE 보조 도구 |
| [`../tools/prototype_sim/life_calc.py`](../tools/prototype_sim/life_calc.py), [`params_life_draft_v1.json`](../tools/prototype_sim/params_life_draft_v1.json), [`params_life_draft_v2.json`](../tools/prototype_sim/params_life_draft_v2.json), [`params_life_draft_v3.json`](../tools/prototype_sim/params_life_draft_v3.json), [`params_life_draft_v4.json`](../tools/prototype_sim/params_life_draft_v4.json), [`params_life_draft_v5.json`](../tools/prototype_sim/params_life_draft_v5.json) | 대학 이후 수치 초안의 계산 예 (v5가 최신, 대학 등급별 월급 가산) (연봉, 자산, 대출, 환생석. 무작위 없음, 결정 120) | GAME_BALANCE 보조 도구 |
| [`../tools/data_export/convert_prototype.py`](../tools/data_export/convert_prototype.py) | 수치 초안 파일 → 게임 데이터 형식 변환 | DATA_DESIGN 보조 도구 |
| [`../tools/data_export/verify_prototype.py`](../tools/data_export/verify_prototype.py) | 게임 데이터로 `sim.py`와 같은 결과가 나오는지 확인 | DATA_DESIGN 보조 도구 |
| [`../data/prototype/`](../data/prototype/) | 프로토타입 게임 데이터 초·중 27칸용 (`choices.json`, `schools.json`, `prototype_rules.json`). 시뮬레이터가 읽음. 결정 315부터 Unity 폴더와 **같지 않음** |
| [`../data/prototype_high/`](../data/prototype_high/) | 고교 3년(결정 314) 게임 데이터. `tools/data_export/convert_high.py`가 만들고 Unity의 `Assets/_Project/Data/Prototype/`로 복사함 | DATA_DESIGN |
| [`../tools/content_gen/make_question_bank.py`](../tools/content_gen/make_question_bank.py), [`interview_questions_source.json`](../tools/content_gen/interview_questions_source.json) | 문제 은행·면접 질문 초안 생성 (결정 171) | CONTENT_DESIGN 보조 도구 |
| [`../tools/content_gen/build_quiz_bank.py`](../tools/content_gen/build_quiz_bank.py) | 문제 은행 markdown 검사·JSON 변환 (결정 259~261) | CONTENT_DESIGN 보조 도구 |
| [`../data/quiz_bank/v1/`](../data/quiz_bank/v1/) | 문제 은행 게임용 JSON (스크립트 출력, 508문항) | CONTENT_DESIGN |
| [`../tools/figma_screens/`](../tools/figma_screens/) | Figma 화면 시안 로컬 플러그인 | SCREEN_SPECIFICATION 보조 도구 |
| [`../data/mvp_draft/`](../data/mvp_draft/) | MVP 콘텐츠 초안 (`exam_questions.json` 180문항, `interview_questions.json` 30개, 모두 제안) | CONTENT_DESIGN |
| [`../prototype_code/`](../prototype_code/) | 프로토타입 C# 로직(`NthLife.Core`)과 Edit Mode 테스트, .NET 확인용 프로젝트 (결정 174~176, Built-in 2D 프로젝트를 다시 올린 뒤 옮김, 결정 213) | ARCHITECTURE·TECHNICAL_DESIGN 구현 준비 |
| [`../.editorconfig`](../.editorconfig) | C# 형식·이름 규칙 (결정 82) | DEVELOPMENT_GUIDE |

## 3. 이번에 새로 만든 내용 문서

| 파일 | 맡는 문서 체계 역할 | 상태 | 만든 이유 |
|---|---|---|---|
| [`리스크_관리.md`](리스크_관리.md) | RISK_MANAGEMENT | Draft | 필수 문서인데 맡는 기존 문서가 없고, 리스크가 여러 문서에 흩어져 있어서 근거 링크와 함께 한곳에 모음 |
| [`개발_가이드.md`](개발_가이드.md) | DEVELOPMENT_GUIDE (코드 작성 규칙, Git 규칙) | Draft | 코드 작성 규칙과 Git 규칙을 맡는 문서가 없었음. Microsoft C# 공식 문서와 Unity 6000.6 매뉴얼을 직접 확인해 작성 (2026-11-28). 9차 결정 반영 (2026-11-29) |
| [`게임_흐름.md`](게임_흐름.md) | GAME_FLOW | Draft | 인생 전체 흐름을 한 장에 그린 문서가 없었음. 프로토타입 상태 전이와 한 칸 처리 순서 (2026-11-29) |
| [`생애_스토리보드.md`](생애_스토리보드.md) | GAME_FLOW 보완 (장면 단위 스토리보드) | Draft | 탄생~정산 전체를 장면 순서로 보고 방학 때 학교 가기·시간이 빠른 문제 등을 모을 문서가 없었음 (2026-12-05, 오너 요청) |
| [`생애_스토리보드_누락_점검.md`](생애_스토리보드_누락_점검.md) | 없음 (점검 기록, 생애 스토리보드 보조) | Draft | 스토리보드 0.4.0에서 나중 결정 미반영·빠진 장면·빈 규칙을 모음 (2026-12-08, 오너 요청) |
| [`구현계획_고1시작.md`](구현계획_고1시작.md) | 구현 계획 (작업 기록, 결정 314를 코드로 옮기는 순서) | Draft | 초·중 제거와 학교 직접 고르기를 코드·데이터에 반영할 작업 순서가 없었음 (2026-12-05, 오너 "코드 반영 시작") |
| [`수능_대학_입학_설계.md`](수능_대학_입학_설계.md) | 설계 (고교 졸업 뒤 수능→대학 입학, 구현 전 Draft) | Draft | 졸업 화면 뒤가 비어 있어 수능·대학 입학을 한 번에 붙일 설계가 필요했음 (2026-12-05, 오너 "수능~대학 한 번에") |
| [`대학_4년_설계.md`](대학_4년_설계.md) | 설계 (입학 뒤~졸업, 병역·휴학·유학·알바·학자금·가족 이벤트, 결정 327로 구현함) | Approved | 결정 318~322로 졸업 뒤 규칙이 정해져 대학 4년 설계가 필요 |
| [`취업_설계.md`](취업_설계.md) | 설계 (졸업 뒤 취업 준비 해·진로·지원·코딩 테스트·면접·입사·학자금 상환, 결정 328, 취준 해도 하루 흐름 결정 329, 결정 330으로 구현함 0.2.0) | Draft | 대학 4년 설계와 수능·대학 입학 설계가 취업 준비·면접·입사를 다음 설계로 미룸 |
| [`직장_뼈대_설계.md`](직장_뼈대_설계.md) | 설계 (입사 뒤 직장 마을·월급·생활비·실적·연말 결산·근속 승진·60세 정년의 뼈대, 결정 333~338, 2026-12-08 구현함) | Approved | 지금 빌드가 입사에서 끝나고, 누락 점검의 B·C 항목을 붙일 직장 바닥이 없었음 (2026-12-08, 오너 요청) |
| [`구현계획_직장뼈대.md`](구현계획_직장뼈대.md) | 구현 계획 (직장 뼈대 설계를 Task 6개로 나눔: 보기 데이터, 직장 단계, WorkRules, WorkSession, 결산 화면, 컨트롤러 연결. 2026-12-08 구현함, feature/work-skeleton) | Draft | 설계 승인 뒤 파일·시그니처·테스트를 정해 둘 필요 (2026-12-08) |
| [`구현항목_뼈대이후.md`](구현항목_뼈대이후.md) | 구현 계획 보조 (직장 뼈대 다음 작업 단위 WU-01~21과 오너가 정할 것 D-00~D-26) | Draft | 뼈대 다음 항목을 작은 단위로 나누고 정할 것을 고르기 위함 (2026-12-08, 결정 339~349) |
| [`구현계획_직장말풍선.md`](구현계획_직장말풍선.md) | 구현 계획 (WU-01 직장 말풍선·워라밸을 Task 5개로 나눔: 취미 보기, 평판·호감·워라밸, 사건 일정, 카드 화면, 컨트롤러 연결. 2026-12-08 구현함, feature/work-events) | Draft | 뼈대 다음 첫 작업 단위의 파일·시그니처·테스트를 정해 둘 필요 (2026-12-08, 결정 350~353) |
| [`구현계획_승진시험.md`](구현계획_승진시험.md) | 구현 계획 (WU-02 승진 시험·특급승진·트랙·대표. 2026-12-09 구현함, feature/promotion) | Approved | 직장 뼈대 다음 작업 단위의 파일·시그니처·테스트 (2026-12-08~09, 오너 선택 반영) |
| [`구현계획_직장후속.md`](구현계획_직장후속.md) | 구현 계획 (직장 후속: 돈 long·고졸 공부·월급 글자 위치 (결정 355·356·360). 2026-12-09 구현함, feature/work-followups) | Approved | 직장 뼈대 다음 작업 단위의 파일·시그니처·테스트 (2026-12-08~09, 오너 선택 반영) |
| [`구현계획_개발자특화.md`](구현계획_개발자특화.md) | 구현 계획 (WU-04 개발자 특화와 부업. 2026-12-09 구현함, feature/developer) | Approved | 직장 뼈대 다음 작업 단위의 파일·시그니처·테스트 (2026-12-08~09, 오너 선택 반영) |
| [`구현계획_이직휴직.md`](구현계획_이직휴직.md) | 구현 계획 (WU-03 이직·사직·휴직. 2026-12-09 구현함, feature/job-change) | Approved | 직장 뼈대 다음 작업 단위의 파일·시그니처·테스트 (2026-12-08~09, 오너 선택 반영) |
| [`구현계획_주말출근.md`](구현계획_주말출근.md) | 구현 계획 (WU-05 주말 출근·주말 수당 교환. 2026-12-10 구현함, feature/weekend-work) | Approved | 직장 뼈대 다음 작업 단위의 파일·시그니처·테스트 (2026-12-08~10, 오너 선택·결정 419~421 반영) |
| [`구현계획_돈메뉴.md`](구현계획_돈메뉴.md) | 구현 계획 (WU-06·08·09 [돈] 메뉴·예금·적금·주식·복권. 2026-12-10 구현함, feature/money-menu) | Approved | 직장 뼈대 다음 작업 단위의 파일·시그니처·테스트 (2026-12-08~10, 오너 선택·결정 370~372·422 반영) |
| [`구현계획_어른메뉴.md`](구현계획_어른메뉴.md) | 구현 계획 (WU-18 어른 마을 메뉴와 코인. 2026-12-10 구현함, feature/adult-menu) | Approved | 직장 뼈대 다음 작업 단위의 파일·시그니처·테스트 (2026-12-08~10, 오너 선택·결정 377·378 반영) |
| [`구현계획_출석업적.md`](구현계획_출석업적.md) | 구현 계획 (WU-17 출석·업적·칭호. 2026-12-10 구현함, feature/attendance) | Approved | 직장 뼈대 다음 작업 단위의 파일·시그니처·테스트 (2026-12-08~10, 오너 선택·결정 379~381·427 반영) |
| [`구현계획_저장.md`](구현계획_저장.md) | 구현 계획 (WU-20 ① 판 저장·불러오기. 2026-12-10 구현함, feature/life-save, PR #26) | Approved | 직장 뼈대 다음 작업 단위의 파일·시그니처·테스트 (2026-12-08~10, 오너 선택·결정 428~433 반영) |
| [`구현계획_오프라인.md`](구현계획_오프라인.md) | 구현 계획 (WU-20 ② 앱을 꺼 둔 동안 진행. 2026-12-11 구현함, feature/offline-run) | Approved | 직장 뼈대 다음 작업 단위의 파일·시그니처·테스트 (2026-12-08~09, 오너 선택 반영) |
| [`구현계획_달력개편.md`](구현계획_달력개편.md) | 구현 계획 (달력 개편: 한 해 4칸·240초, 한 달 = 하루, 밤에는 잠, 하늘·어둡기, 대학 계절학기 (결정 385·387~404). 2026-12-09 구현함, feature/calendar-4slots) | Approved | 직장 뼈대 다음 작업 단위의 파일·시그니처·테스트 (2026-12-08~09, 오너 선택 반영) |
| [`구현계획_대학4년.md`](구현계획_대학4년.md) | 구현 계획 (대학 4년 설계를 Task 9개로 나눔, 결정 327로 실행함) | Draft | 설계 승인 뒤 파일·시그니처·테스트를 정해 둘 필요 |
| [`구현계획_하루흐름.md`](구현계획_하루흐름.md) | 구현 계획 (칸 안에서 날짜가 하루씩 흐름, 날마다 쌓기, 말풍선 이벤트, 건너뛰기 삭제, Task 6개, 결정 329로 구현함) | Draft | 오너 요청: 학기 안에서도 하루하루 지나가게 |
| [`구현계획_취업.md`](구현계획_취업.md) | 구현 계획 (취업 설계를 Task 10개로 나눔: 취준 해·진로·회사 지원·코딩 테스트·면접·입사, 회사 근무 말풍선, 병역도 하루씩, 결정 330으로 구현함) | Draft | 오너 요청: 취업도 기간을 건너뛰지 않고 하루 흐름으로 작업 |
| [`구현계획_수능대학.md`](구현계획_수능대학.md) | 구현 계획 (수능·대학 입학 설계를 코드로 옮기는 작업 8개) | Draft | 설계 승인 뒤 코드로 옮길 순서가 필요했음 (2026-12-05) |
| [`작업_기록_2026-12-05.md`](작업_기록_2026-12-05.md) | 없음 (작업 기록, 인수인계) | Draft | 결정 310~314 작업 내역과 다른 세션이 이어 갈 방법 (2026-12-05, 오너 요청) |
| [`UI_UX_설계.md`](UI_UX_설계.md) | UI_UX_DESIGN | Draft | 필수인데 맡는 문서가 없었음. 세로 고정(결정 73), uGUI(결정 74) 기준 (2026-11-29) |
| [`화면_명세.md`](화면_명세.md) | SCREEN_SPECIFICATION (프로토타입 범위, 11장은 MVP 범위) | Draft | 프로토타입 명세 3장은 흐름만 있고 화면별 구성·수용 기준이 없었음 (2026-11-29) |
| [`화면_시안_기록.md`](화면_시안_기록.md) | 없음 (작업 기록, 화면 명세의 시안 보조) | Draft | Figma 화면 시안 v0.1(화면 31장 + 플러그인 67장)의 구성·근거·수치 출처·미확정 사항 (2026-12-01) |
| [`면접_시험_등급_설계.md`](면접_시험_등급_설계.md) | GAME_DESIGN 보완 (면접·시험·등급 보상) | Approved (2026-12-01 오너 승인, 값은 초안) | 학과·회사 면접의 등급별 출제, 보상 차등, 문제 은행 규칙이 없었음 (2026-12-01, 결정 246~269) |
| [`quiz_bank/README.md`](quiz_bank/README.md) | CONTENT_DESIGN 보완 (문제 은행, 형식·버전 규칙) | Draft | 문제 목록을 버전 관리하는 폴더 (결정 259~261, 폴더 위치는 오너 지정) |
| [`character-redesign-analysis.md`](character-redesign-analysis.md) | 아트 방향을 정하기 위한 분석 (ART_GUIDE 전 단계) | Draft | 지금 캐릭터·Unity 에셋 분석과 디자인 방향 3가지 비교가 없었음 (2026-12-01). 파일 이름은 오너 지정(영문) |
| [`아트_가이드.md`](아트_가이드.md) | ART_GUIDE (캐릭터) | Draft | 아트 방향을 정해서 제작 기준이 필요함 (2026-12-01, 결정 275·276) |
| [`작업_기록_2026-12-01.md`](작업_기록_2026-12-01.md) | 없음 (작업 기록) | Draft | 2026-11-30~12-01 Claude Code 작업 내역을 한 파일로 (2026-12-01, 오너 요청) |
| [`마을_방치_화면_설계.md`](마을_방치_화면_설계.md) | SYSTEM_DESIGN 부분 (마을 방치 화면) | Approved | 선택 빈도, 장소 이동, 행동 애니메이션의 설계가 없었음 (2026-12-01, 오너 요청) |
| [`SPRITE_PIPELINE_STATUS.md`](SPRITE_PIPELINE_STATUS.md) | 없음 (작업 기록, 캐릭터 스프라이트 파이프라인 현황) | Draft | ComfyUI·Python·Figma MCP·Unity CLI 파이프라인의 실행 결과를 남길 곳이 없었음 (2026-12-02, 오너 요청. 파일 이름은 오너 지정(영문)) |
| [`선택_데이터_문제_모음.md`](선택_데이터_문제_모음.md) | CONTENT_DESIGN 보완 (모음, 원본은 각 문서와 데이터) | Draft | 학교·학과·회사 선택 데이터와 면접·시험 문제를 한곳에서 보려고 (2026-12-01, 오너 요청) |
| [`기술설계_로드맵1단계.md`](기술설계_로드맵1단계.md) | ARCHITECTURE·TECHNICAL_DESIGN (로드맵 1단계, 프로토타입) | Draft | 프로토타입 코드의 폴더·어셈블리·클래스·테스트·작업 순서가 없었음 (2026-11-29). 이전 이름 `프로토타입_기술설계.md` (2026-11-30, 결정 204) |
| [`기술설계_로드맵2단계.md`](기술설계_로드맵2단계.md) | ARCHITECTURE·TECHNICAL_DESIGN (로드맵 2단계, 핵심 루프) | Draft | 서버 시간·나이 시계·방치 수입·오프라인 보상·저장의 구조와 작업 순서가 없었음 (2026-11-30, 결정 203~205) |
| [`MVP_수치초안_고교_취업.md`](MVP_수치초안_고교_취업.md) | GAME_BALANCE (고교~취업 범위) | Draft | 결정 64·67의 다음 작업 (2026-11-29) |
| [`MVP_수치초안_인생전체.md`](MVP_수치초안_인생전체.md) | GAME_BALANCE (대학 이후 범위) | Draft | 결정 116·120의 다음 작업. 대학 생활부터 엔딩·환생석까지 (2026-11-29) |
| [`콘텐츠_목록.md`](콘텐츠_목록.md) | CONTENT_DESIGN 보완 | Draft | 면접 질문·승진 시험 문제·업적 목록이 없었음 (2026-11-29) |
| [`저장_데이터_설계.md`](저장_데이터_설계.md) | DATA_DESIGN 보완 (세이브) | Draft | 세이브 구조와 결정사항 3장 "보류한 오프라인 시간 기록 방식"이 없었음 (2026-11-29) |
| [`프로토타입_결과.md`](프로토타입_결과.md) | PROTOTYPE_RESULT | Draft | 필수 문서인데 없었음. 양식만 작성(2026-11-29, 오너가 "결과 문서 양식만"을 고름). 결과는 프로토타입을 해 본 뒤 채움 |
| [`플레이테스트_보고서_틀.md`](플레이테스트_보고서_틀.md) | QA 보완 (판마다 쓰는 플레이 기록 틀, 4-7 BALANCE_TEST·QA_REPORT의 입력) | Draft | 실기기 플레이를 같은 모양으로 남기고 설계·수치·버그로 나눌 양식이 없었음. 프로토타입_결과.md는 1단계 판단 한 번용이라 판마다 쓰는 틀을 따로 둠 (2026-12-06, 오너 요청). 틀만 있고 결과는 없음 |
| [`세션_답변_정리와_할_일.md`](세션_답변_정리와_할_일.md) | 없음 (작업 기록) | Draft | 2026-11-28~29 세션의 답변 요약과 남은 할 일. 할 일의 원본은 각 문서 |

- 파일 이름은 기존 문서처럼 한글로 짓고 `docs/` 바로 아래에 두었어요 (6장).

---

## 4. 43개 문서 적용 판단

### 판단 기준

| 판단 | 기준 |
|---|---|
| **필수** | 지금 단계(기획, 프로토타입 준비)에 필요하거나, 기존 문서가 이미 그 역할을 하고 있는 문서 |
| **조건부** | 특정 단계에 들어가거나 특정 조건이 생기면 필요한 문서. 조건을 "사유·작성 시점" 칸에 적음 |
| **해당 없음** | 지금 설계에는 그 대상이 없는 문서. 다시 볼 조건을 함께 적음 |

### 조치 표기

| 조치 | 뜻 |
|---|---|
| 재사용 | 기존 문서가 그 역할을 함. 새 파일을 만들지 않음 |
| 재사용 (부분) | 기존 문서가 일부만 다룸. 나머지는 필요할 때 보완 |
| 보완 필요 | 필수인데 기존 문서에 빠진 부분이 있음 |
| 신규 작성 | 이번에 새로 만듦 |
| 미작성 | 아직 만들지 않음. 만들 때 [`templates/DOCUMENT_TEMPLATE.md`](templates/DOCUMENT_TEMPLATE.md)를 씀 |

### 요약

| 판단 | 개수 | 그중 기존 문서 재사용 | 신규 작성 | 미작성·보완 필요 |
|---|---|---|---|---|
| 필수 | 19 | 13 | 6 (RISK_MANAGEMENT, DEVELOPMENT_GUIDE, GAME_FLOW, UI_UX_DESIGN, SCREEN_SPECIFICATION, PROTOTYPE_RESULT 양식) | 0 (PROTOTYPE_RESULT는 결과 칸이 비어 있음) |
| 조건부 | 22 | 3 (MARKET_RESEARCH, WORLD_LORE, RELEASE_PLAN) | 0 | 19 미작성 |
| 해당 없음 | 2 | 0 | 0 | - |
| **합계** | **43** | | | |

- 2026-11-29: GAME_FLOW와 SCREEN_SPECIFICATION은 "재사용(보완 필요)"에서 "신규 작성"으로, UI_UX_DESIGN은 "미작성"에서 "신규 작성"으로 바꿨어요. GAME_BALANCE와 ARCHITECTURE는 기존 문서를 그대로 쓰면서 새 문서로 보완했어요 (표의 맡는 문서 칸).

### 4-1. 기획 (01_planning)

| 문서 | 판단 | 맡는 기존 문서 | 조치 | 사유·작성 시점 |
|---|---|---|---|---|
| GAME_CONCEPT | 필수 | 기획서 1장(한 줄 소개, 핵심 재미, 차별점), 2장(앱 이름) | 재사용 | |
| GAME_PITCH | 조건부 | 기획서 1장 한 줄 소개 | 미작성 | 퍼블리셔·투자자·협력자에게 소개할 일이 생기면 작성. 기존 문서에서 그런 계획을 찾지 못함 |
| MARKET_RESEARCH | 조건부 | 기획서 1장 비슷한 게임 표, 20장 출처, 결정 62 검색 결과 | 재사용 (부분) | 목표 이용자·시장 자료는 없음. 출시 준비 때 필요하면 보완 |
| PROJECT_CHARTER | 조건부 | 명세서 머리말(플랫폼·엔진·장비), 12장(단계별 완료 기준), 결정 49(혼자 개발) | 미작성 | 1인 개발이라 기존 문서로 대신함. 협업자가 생기면 작성 |

### 4-2. 게임 디자인 (02_game_design)

| 문서 | 판단 | 맡는 기존 문서 | 조치 | 사유·작성 시점 |
|---|---|---|---|---|
| GDD | 필수 | 기획서 v3 전체. MVP 범위는 결정사항.md와 명세서 5-1-1이 최신 | 재사용 | 처음 18장 MVP 범위는 결정으로 바뀌었고(결정사항 2장), 2026-11-29에 18장을 결정에 맞춰 다시 씀 (결정 72) |
| SYSTEM_DESIGN | 필수 | 기획서 4~11장, 명세서 5장 | 재사용 | |
| GAME_FLOW | 필수 | [`게임_흐름.md`](게임_흐름.md). 바탕: 기획서 3장(막별 줄거리), 명세서 5-1 LifeStage, 프로토타입 명세 3장 | **신규 작성** | 인생 전체 흐름(탄생 → 노후 → 환생, 병역 시점 선택 포함)과 프로토타입 상태 전이 (2026-11-29) |
| CONTENT_DESIGN | 필수 | 기획서 7장(엔딩), 12장(선택 항목), 13장(아이템·상품), 프로토타입 명세 6장(선택지 후보), [`콘텐츠_목록.md`](콘텐츠_목록.md)(면접·승진 시험·업적), [`quiz_bank/`](quiz_bank/README.md)(문제 은행) | 재사용 + 신규 보완 | 콘텐츠 목록과 문제는 모두 제안 (2026-12-01) |
| LEVEL_DESIGN | 해당 없음 | - | 미작성 | 메뉴·선택지·게이지 중심이라 맵·스테이지 설계가 없음. 기획서 6-8 "지방 발령(맵이 바뀜)"은 업데이트 항목이라 그때 다시 판단 |
| GAME_BALANCE | 필수 | 프로토타입 수치 초안(초1~중3), [`MVP_수치초안_고교_취업.md`](MVP_수치초안_고교_취업.md)(고교~취업), [`MVP_수치초안_인생전체.md`](MVP_수치초안_인생전체.md)(대학 이후), 시뮬레이터·계산 스크립트, 기획서의 예시 수치 | 재사용 + 신규 보완 | 고교~취업 v4 (결정 64, 67, 108~111, 117, 251~269), 대학 이후 v5 (결정 116, 120, 121~133, 138, 140~152, 195, 255~257). 직장 방치 생산 곡선은 프로토타입 뒤 |
| WORLD_LORE | 조건부 | 기획서 3장(전체 틀, 고정 NPC, 막별 줄거리, 개발자 메인 스토리) | 재사용 | 이벤트 문구·NPC 대사를 본격적으로 쓸 때 따로 만들지 판단 |

### 4-3. UI/UX·아트 (03_ui_ux_art)

| 문서 | 판단 | 맡는 기존 문서 | 조치 | 사유·작성 시점 |
|---|---|---|---|---|
| UI_UX_DESIGN | 필수 | [`UI_UX_설계.md`](UI_UX_설계.md) | **신규 작성** | 프로토타입 화면 기준 (2026-11-29). 아트 방향은 미정 |
| SCREEN_SPECIFICATION | 필수 | [`화면_명세.md`](화면_명세.md). 바탕: 프로토타입 명세 3장 | **신규 작성** | 프로토타입 화면 6개 + 팝업 2개, MVP 화면 19개 + 팝업 7개 (11장, 2026-12-01, 결정 166·177·220~222) |
| ART_GUIDE | 조건부 | [`아트_가이드.md`](아트_가이드.md) (캐릭터), 명세서 1장(2D) | **신규 작성 (캐릭터)** | 아트 방향을 정해서(결정 275) 캐릭터 부분을 작성 (2026-12-01). 배경·아이콘은 아직 |
| ANIMATION_GUIDE | 조건부 | 없음 | 미작성 | 애니메이션 범위가 문서에 없음. 연출 범위를 정한 뒤 판단 |
| SOUND_DESIGN | 조건부 | 명세서 4장 폴더 구조의 `Audio/`만 있음 | 미작성 | 사운드 계획이 문서에 없음 |

### 4-4. 기술 (04_technical)

| 문서 | 판단 | 맡는 기존 문서 | 조치 | 사유·작성 시점 |
|---|---|---|---|---|
| TECHNICAL_DESIGN | 필수 | 명세서 1장(기술 선택), 2장(개발 환경), 3장(도구), 9장(보안), 11장(비용) | 재사용 | |
| ARCHITECTURE | 필수 | 명세서 4장(폴더·씬), 5장(모듈), 7장(Firebase), [`기술설계_로드맵1단계.md`](기술설계_로드맵1단계.md)(로드맵 1단계), [`기술설계_로드맵2단계.md`](기술설계_로드맵2단계.md)(로드맵 2단계). 단계마다 `기술설계_로드맵N단계.md` (결정 204) | 재사용 + 신규 보완 | Built-in 2D 프로젝트를 다시 만들고 프로토타입 로직을 옮김 (2026-11-30, 결정 219). 화면을 만들면서 구현과 맞는지 확인 |
| DATA_DESIGN | 필수 | 명세서 5-3(저장), 6장(데이터), 프로토타입 명세 10장(시트·파일 형식), `data/prototype/`, [`저장_데이터_설계.md`](저장_데이터_설계.md)(세이브 구조) | 재사용 + 신규 보완 | 데이터 폴더는 결정 77, 읽기는 결정 85. 세이브 구조는 제안 (2026-11-29) |
| DEVELOPMENT_GUIDE | 필수 | 명세서 2장(설치 순서), [`맥_개발환경_구성.md`](맥_개발환경_구성.md)(설치 항목 도표, 설치 절차, Git 기본 설정, 저장소 클론, 시뮬레이터 실행) | **신규 작성** → [`개발_가이드.md`](개발_가이드.md) | 개발 환경 설치는 맥 개발 환경 문서가 맡고, 코드 작성 규칙·Git 규칙은 개발 가이드가 맡음. 미정 항목은 9차 결정으로 닫고 TBD-008(설치 버전 매뉴얼 재확인)만 남음 (개발 가이드 13장) |
| BUILD_DEPLOYMENT | 필수 | 명세서 10장(Android·iOS 빌드와 출시), 맥 개발 환경 문서 10장(로드맵 0단계 완료 확인) | 재사용 | 로드맵 0단계 완료 기준이 실기기 설치라서, 그때 실제 절차로 갱신 |

### 4-5. 관리 (05_project_management)

| 문서 | 판단 | 맡는 기존 문서 | 조치 | 사유·작성 시점 |
|---|---|---|---|---|
| PROJECT_SCHEDULE | 필수 | 명세서 12장(단계 0~9와 완료 기준), 12-1(예상 기간) | 재사용 | 날짜 없이 주 20시간 기준 예상 기간만 둠 (2026-11-29, 결정 118·119) |
| WBS | 조건부 | 프로토타입 명세 12장(작업 순서 제안) | 미작성 | 1인 개발. 단계별 작업이 많아지면 작성 |
| RISK_MANAGEMENT | 필수 | 여러 문서에 흩어져 있음 | **신규 작성** → [`리스크_관리.md`](리스크_관리.md) | |
| DECISION_LOG | 필수 | 결정사항.md (결정 1~294) | 재사용 | 템플릿의 `DEC-번호` 개별 파일 방식 대신 기존 차수별 표 방식을 유지 |
| CHANGELOG | 조건부 | Git 커밋 이력, 수치 초안 v1 → v2 표기 | 미작성 | 빌드 버전이 생기면 작성 |

### 4-6. 제작 (06_production)

| 문서 | 판단 | 맡는 기존 문서 | 조치 | 사유·작성 시점 |
|---|---|---|---|---|
| PROTOTYPE_PLAN | 필수 | 프로토타입_명세.md | 재사용 | |
| PROTOTYPE_RESULT | 필수 | [`프로토타입_결과.md`](프로토타입_결과.md) (양식). 수치 초안 8장은 시뮬레이션 결과이고 실제 플레이 결과가 아님 | **신규 작성 (양식)** | 2026-11-29에 양식만 작성. 결과는 프로토타입을 직접 해 본 뒤 채움. 프로토타입 명세 11장 체크 항목, 결정 46(플레이 시간), 57(생존 게이지 압박)을 확인할 자리 |
| VERTICAL_SLICE | 조건부 | 없음 | 미작성 | 명세서 12장 로드맵에 버티컬 슬라이스 단계가 없음 |
| ASSET_LIST | 조건부 | 없음 | 미작성 | 저장소에 에셋이 없음. 에셋 제작·구매를 시작할 때 작성 |
| DEVELOPMENT_REPORT | 해당 없음 | - | 미작성 | 혼자 개발해서(결정 49) 보고받을 사람이 없음. 협업자가 생기면 다시 판단 |

### 4-7. QA (07_qa)

| 문서 | 판단 | 맡는 기존 문서 | 조치 | 사유·작성 시점 |
|---|---|---|---|---|
| TEST_PLAN | 조건부 | 명세서 13장(출시 전 점검표), 프로토타입 명세 11장(재미 판단 체크) | 미작성 | 테스트할 빌드가 없음. 로드맵 7단계(테스트) 전에 작성 |
| TEST_CASES | 조건부 | 명세서 13장(출시 전 점검표) | 미작성 | 위와 같음 |
| BUG_REPORT | 조건부 | 없음 | 미작성 | 빌드가 생기면 작성 |
| PERFORMANCE_REPORT | 조건부 | 없음 | 미작성 | 실기기 빌드를 만든 뒤 작성 |
| BALANCE_TEST | 조건부 | 수치 초안 8·9장 (시뮬레이션) | 미작성 | 프로토타입 플레이 결과로 수치를 검증할 때 작성 |
| QA_REPORT | 조건부 | 없음 | 미작성 | 출시 전에 작성 |

### 4-8. 출시·운영 (08_release)

| 문서 | 판단 | 맡는 기존 문서 | 조치 | 사유·작성 시점 |
|---|---|---|---|---|
| RELEASE_PLAN | 조건부 | 명세서 10-3(스토어 등록 항목), 13장(출시 전 점검표) | 재사용 (부분) | 로드맵 8단계(출시) 전에 보완 |
| PATCH_NOTES | 조건부 | 없음 | 미작성 | 출시 뒤 업데이트할 때 작성 |
| USER_GUIDE | 조건부 | 게임 안 안내 (예: 첫 플레이 안내·도움말, 제안) | 미작성 | 따로 문서를 쓰지 않고 게임 안 안내로 대신함 (2026-11-29, 결정 188) |
| OPERATIONS_GUIDE | 조건부 | 명세서 7장(Firebase), 8-3(결제 처리 흐름) | 미작성 | Firebase 운영을 시작하기 전(로드맵 6단계)에 작성 |
| ROADMAP | 필수 | 명세서 12장, 기획서 18장, 기능 정리 3장 | 재사용 | |
| POSTMORTEM | 조건부 | 없음 | 미작성 | 출시 뒤, 또는 큰 단계를 마친 뒤 작성 |

---

## 5. 참조 관계

기존 문서 머리말의 "기준 문서"와 본문 링크를 기준으로 그렸어요. 화살표는 "왼쪽 문서가 오른쪽 문서를 참조한다"는 뜻이에요.

```mermaid
flowchart LR
    README["README.md"]
    PLAN_DOC["인생방치_기획서_v3.md"]
    SPEC["인생방치_개발명세서.md"]
    FEAT["기능_정리_필수_추가개선.md"]
    DEC["결정사항.md"]
    PROTO["프로토타입_명세.md"]
    NUM["프로토타입_수치초안.md"]
    SIM["tools/prototype_sim"]
    MAC["맥_개발환경_구성.md"]

    PLAN_DOC --> DEC
    PLAN_DOC --> SPEC
    PLAN_DOC --> NUM
    SPEC --> PLAN_DOC
    SPEC --> DEC
    SPEC --> PROTO
    FEAT --> PLAN_DOC
    FEAT --> SPEC
    FEAT --> DEC
    DEC --> FEAT
    DEC --> PLAN_DOC
    DEC --> SPEC
    DEC --> NUM
    PROTO --> PLAN_DOC
    PROTO --> SPEC
    PROTO --> DEC
    PROTO --> NUM
    NUM --> PROTO
    NUM --> SIM
    README --> PLAN_DOC
    README --> SPEC
    README --> FEAT
    README --> DEC
    README --> PROTO
    README --> NUM
    README --> SIM
    README --> MAC
    MAC --> SPEC
    MAC --> NUM
    MAC --> PROTO
    DEC --> PROFILE["PROJECT_PROFILE.md"]
    PROTO --> PROFILE
```

| 문서 | 참조하는 문서 |
|---|---|
| 기획서 v3 | 결정사항, 명세서, 수치 초안, MVP 수치 초안 (2026-11-29 결정 반영 때 생김. 그전에는 참조 없음) |
| 개발명세서 | 기획서, 결정사항, 프로토타입 명세 (2026-11-29부터 맥 문서, 개발 가이드, UI/UX 설계, 화면 명세, 기술 설계도 이름으로 가리킴) |
| 기능 정리 | 기획서, 명세서, 결정사항 |
| 결정사항 | 기능 정리, 기획서, 명세서, 수치 초안, `PROJECT_PROFILE.md`, UI/UX 설계, 개발 가이드 |
| 프로토타입 명세 | 기획서, 명세서, 결정사항, 수치 초안, `PROJECT_PROFILE.md`, 게임 흐름, 화면 명세, 기술 설계, `data/prototype/` |
| 수치 초안 | 프로토타입 명세, `sim.py`, `params_draft_v1.json`, `params_draft_v2.json` |
| 맥 개발 환경 문서 | 명세서, 수치 초안, 프로토타입 명세, 개발 가이드 |
| README | 기존 문서 6개, `tools/prototype_sim` (이번 작업 전 기준. 지금은 맥 개발 환경 문서와 아래 새 문서들도 링크함) |

새 문서의 참조 관계 (본문 링크 기준):

| 문서 | 참조하는 문서 |
|---|---|
| `README.md` (추가한 부분) | `docs/리스크_관리.md`, `docs/INDEX.md`, `PROJECT_PROFILE.md`, `DESIGN.md`, `PLAN.md`, `docs/WORKFLOW.md`, `docs/ROLES_AND_RESPONSIBILITIES.md`, `docs/templates/DOCUMENT_TEMPLATE.md`, `CLAUDE.md`, `AGENTS.md` |
| `CLAUDE.md` | `README.md`, `PROJECT_PROFILE.md`, `docs/INDEX.md`, `DESIGN.md`, `docs/WORKFLOW.md`, `docs/결정사항.md`, `docs/프로토타입_수치초안.md`, `docs/프로토타입_명세.md`, `docs/개발_가이드.md`, `docs/게임_흐름.md`, `docs/화면_명세.md`, `docs/기술설계_로드맵1단계.md`, `docs/기술설계_로드맵2단계.md`, `docs/MVP_수치초안_고교_취업.md`, `docs/templates/DOCUMENT_TEMPLATE.md` |
| `DESIGN.md` | 기존 문서 6개, `PROJECT_PROFILE.md`, `docs/INDEX.md`, `docs/WORKFLOW.md` |
| `PROJECT_PROFILE.md` | 기존 문서 6개, 시뮬레이터, `CLAUDE.md`, `DESIGN.md`, `docs/INDEX.md` |
| `docs/리스크_관리.md` | 기획서, 명세서, 결정사항, 프로토타입 명세, 수치 초안, `docs/INDEX.md`, `PROJECT_PROFILE.md` |
| `docs/게임_흐름.md` | 기획서, 명세서, 결정사항, 프로토타입 명세, 수치 초안, `sim.py`, `verify_prototype.py`, 화면 명세, UI/UX 설계, 기술 설계, MVP 수치 초안, 리스크 |
| `docs/UI_UX_설계.md` | 기획서, 명세서, 결정사항, 프로토타입 명세, 화면 명세, 게임 흐름, 기술 설계, 개발 가이드 |
| `docs/화면_명세.md` | 프로토타입 명세, 수치 초안, 기획서, 결정사항, UI/UX 설계, 게임 흐름, 기술 설계 |
| `docs/기술설계_로드맵1단계.md` | 명세서, 프로토타입 명세, 개발 가이드, 게임 흐름, 화면 명세, UI/UX 설계, 결정사항, `verify_prototype.py` |
| `docs/MVP_수치초안_고교_취업.md` | 기획서, 결정사항, 명세서, 수치 초안, 프로토타입 명세, 게임 흐름, 리스크, `sim_high.py`, `verify_prototype.py`, MVP 수치 초안 인생 전체 |
| `docs/MVP_수치초안_인생전체.md` | 기획서, 결정사항, 명세서, MVP 수치 초안 고교~취업, 콘텐츠 목록, 저장 데이터 설계, `PROJECT_PROFILE.md`, `life_calc.py` |
| `docs/콘텐츠_목록.md` | 기획서, 결정사항, 명세서, MVP 수치 초안 2개, 프로토타입 명세, 기술 설계, 화면 명세 |
| `docs/저장_데이터_설계.md` | 명세서, 결정사항, 기획서, 기술 설계, 개발 가이드, MVP 수치 초안 인생 전체, 콘텐츠 목록, 리스크 |
| `docs/면접_시험_등급_설계.md` | 결정사항, 기획서, 콘텐츠 목록, MVP 수치 초안 2개, `data/mvp_draft/`, `data/quiz_bank/`, `tools/figma_screens/` |
| `docs/quiz_bank/README.md` | 면접·시험 등급 설계, 결정사항, 프로토타입 명세, `build_quiz_bank.py`, `data/quiz_bank/` |
| 나머지 관리 문서 | 각 문서 본문의 링크를 봐요 |

---

## 6. 새 문서 배치 규칙

> 결정 105(2026-11-29)로 이 방식을 그대로 쓰기로 했어요 (`PROJECT_PROFILE.md` OPEN-004 해결).

- 새 내용 문서는 기존 문서처럼 `docs/` 바로 아래에 두고, 한글 파일 이름을 써요. 예: `docs/리스크_관리.md`
- 4장 표의 영문 이름(GDD, RISK_MANAGEMENT 등)은 문서 체계 안의 역할 이름으로만 쓰고, 파일 이름으로 강제하지 않아요.
- 관리 문서(`INDEX.md`, `WORKFLOW.md`, `ROLES_AND_RESPONSIBILITIES.md`)와 루트 문서(`CLAUDE.md` 등)는 문서 체계 템플릿의 이름을 그대로 썼어요.
- 템플릿처럼 `docs/01_planning/` 같은 하위 폴더를 쓰려면 기존 문서 7개를 옮겨야 해요. 옮기면 문서 사이 링크가 깨지므로, 오너가 정한 뒤 링크를 함께 고쳐요.

## 7. 이 인덱스를 고치는 때

- 문서를 새로 만들거나, 이름을 바꾸거나, 옮길 때
- 조건부 문서의 조건이 생겨서 작성할 때
- 기존 문서가 맡는 역할이 바뀔 때 (예: 기획서 v4가 나올 때)

## 8. 변경 이력

| 버전 | 날짜 | 변경자 역할 | 내용 |
|---|---|---|---|
| 0.1.0 | 2026-11-28 | Claude Code | 최초 작성. 기존 문서 6개 매핑, 43개 문서 적용 판단, 참조 관계 등록 |
| 0.1.1 | 2026-11-28 | Claude Code | 병합 `c5abed9`로 들어온 `맥_개발환경_구성.md` 등록 (2장, 4-4 DEVELOPMENT_GUIDE·BUILD_DEPLOYMENT, 5장 참조 관계) |
| 0.1.2 | 2026-11-28 | Claude Code | `개발_가이드.md` 신규 작성 등록 (3장, 4-4 DEVELOPMENT_GUIDE, 4장 요약 개수) |
| 0.1.3 | 2026-11-29 | Claude Code | `세션_답변_정리와_할_일.md` 등록 (3장) |
| 0.2.0 | 2026-11-29 | Claude Code | 새 문서 5개, 도구·데이터(2-1) 등록. 4장 GAME_FLOW·UI_UX_DESIGN·SCREEN_SPECIFICATION 신규 작성, GAME_BALANCE·ARCHITECTURE 보완, 요약 개수, 5장 참조 관계. `documentation-starter/` 삭제(결정 84) |
| 0.2.1 | 2026-11-29 | Claude Code | 10차 결정 반영: 관리 문서 Approved(결정 104), 기존 문서 상태(결정 103), 배치 규칙(결정 105), v2 수치 파일 |
| 0.2.2 | 2026-11-29 | Claude Code | `main` 병합: 다른 세션이 등록한 `세션_답변_정리와_할_일.md`(0.1.3)와 충돌 해결 |
| 0.2.3 | 2026-11-29 | Claude Code | 11차 결정: v3 수치 파일, 결정 범위 1~116 |
| 0.2.4 | 2026-11-29 | Claude Code | 12차 결정: 새 문서 3개(수치 초안 인생 전체, 콘텐츠 목록, 저장 데이터 설계)와 `life_calc.py` 등록. 4장 GAME_BALANCE·CONTENT_DESIGN·DATA_DESIGN·PROJECT_SCHEDULE, 결정 범위 1~120 |
| 0.2.5 | 2026-11-29 | Claude Code | 13차 결정: 결정 범위 1~139, `params_life_draft_v2.json` 등록 |
| 0.2.6 | 2026-11-29 | Claude Code | 14차 결정: 결정 범위 1~143 |
| 0.2.7 | 2026-11-29 | Claude Code | 15차 결정: 결정 범위 1~155, `params_life_draft_v3.json` 등록 |
| 0.2.8 | 2026-11-29 | Claude Code | 16차 결정: 결정 범위 1~166 |
| 0.2.9 | 2026-11-29 | Claude Code | 화면 명세에 MVP 화면 장 추가 (4장 SCREEN_SPECIFICATION) |
| 0.3.0 | 2026-11-29 | Claude Code | 17차 결정: 결정 범위 1~176, 문제 은행 생성 스크립트와 `data/mvp_draft/` 등록 (2-1) |
| 0.3.1 | 2026-11-29 | Claude Code | `prototype_code/` 등록 (2-1) |
| 0.3.2 | 2026-11-29 | Claude Code | 18차 결정: 결정 범위 1~180 |
| 0.3.3 | 2026-11-29 | Claude Code | 19차 결정: 결정 범위 1~192, `프로토타입_결과.md` 양식 등록(3장, 4-6, 요약), USER_GUIDE(결정 188) |
| 0.3.4 | 2026-11-30 | Claude Code | 20차 결정: 결정 범위 1~198, `params_life_draft_v4.json` 등록(2-1) |
| 0.3.5 | 2026-11-30 | Claude Code | 21차 결정: 결정 범위 1~205, `프로토타입_기술설계.md` → `기술설계_로드맵1단계.md`(결정 204), `기술설계_로드맵2단계.md` 등록(3장, 4-4) |
| 0.3.6 | 2026-11-30 | Claude Code | 22차 결정: 결정 범위 1~210 |
| 0.3.7 | 2026-11-30 | Claude Code | 23차 결정: 결정 범위 1~215, Unity 프로젝트 위치(저장소 루트) 반영 |
| 0.3.8 | 2026-11-30 | Claude Code | 24차 결정: 결정 범위 1~217 |
| 0.3.9 | 2026-11-30 | Claude Code | 25차 결정: 결정 범위 1~219, Built-in 2D 다시 만듦(4장 ARCHITECTURE) |
| 0.3.10 | 2026-12-01 | Claude Code | `화면_시안_기록.md` 등록 (3장) |
| 0.3.11 | 2026-12-01 | Claude Code | 26차 결정: 결정 범위 1~223, MVP 화면 19개·팝업 7개 (4-3) |
| 0.3.12 | 2026-12-01 | Claude Code | 27차 결정: 결정 범위 1~245 |
| 0.3.13 | 2026-12-01 | Claude Code | 28차 결정: 결정 범위 1~269, `면접_시험_등급_설계.md`·`quiz_bank/` 등록(3장), 새 스크립트·수치 파일(2-1), 4장 CONTENT_DESIGN·GAME_BALANCE |
| 0.3.14 | 2026-12-01 | Claude Code | 29차 결정: 결정 범위 1~270 |
| 0.3.15 | 2026-12-01 | Claude Code | 30차 결정: 결정 범위 1~273 |
| 0.3.16 | 2026-12-01 | Claude Code | 결정 274: 결정 범위 1~274, 화면 시안 67장 추가 |
| 0.3.17 | 2026-12-01 | Claude Code | `character-redesign-analysis.md` 등록 (3장) |
| 0.3.18 | 2026-12-01 | Claude Code | 31차 결정: 결정 범위 1~276, `아트_가이드.md` 등록 (3장, 4-3 ART_GUIDE) |
| 0.3.19 | 2026-12-01 | Claude Code | 결정 277·278: 결정 범위 1~278 |
| 0.3.20 | 2026-12-01 | Claude Code | `작업_기록_2026-12-01.md` 등록 (3장) |
| 0.3.21 | 2026-12-01 | Claude Code | `선택_데이터_문제_모음.md` 등록 (3장) |
| 0.3.22 | 2026-12-01 | Claude Code | `마을_방치_화면_설계.md` 등록 (3장) |
| 0.3.23 | 2026-12-01 | Claude Code | 32차 결정: 결정 범위 1~286, `마을_방치_화면_설계.md` Approved |
| 0.3.24 | 2026-12-01 | Claude Code | 33차 결정: 결정 범위 1~290 |
| 0.3.25 | 2026-12-02 | Claude Code | 34차 결정 291~294: 결정 범위 1~294 |
| 0.3.26 | 2026-12-02 | Claude Code | `SPRITE_PIPELINE_STATUS.md` 등록 (3장) |
| 0.3.27 | 2026-12-06 | Claude Code | `플레이테스트_보고서_틀.md` 등록 (3장) |
| 0.3.28 | 2026-12-08 | Claude Code | `생애_스토리보드_누락_점검.md` 등록 (3장) |
| 0.3.29 | 2026-12-08 | Claude Code | `직장_뼈대_설계.md`, `구현계획_직장뼈대.md` 등록 (3장) |
| 0.3.30 | 2026-12-08 | Claude Code | `구현항목_뼈대이후.md` 등록 (3장) |
| 0.3.31 | 2026-12-08 | Claude Code | `구현계획_직장말풍선.md` 등록 (3장) |
| 0.3.32 | 2026-12-08 | Claude Code | `직장_뼈대_설계.md`·`구현계획_직장뼈대.md` 줄에 "구현함" (3장) |
| 0.3.33 | 2026-12-08 | Claude Code | `구현계획_직장말풍선.md` 줄에 "구현함" (3장) |
| 0.3.34 | 2026-12-09 | Claude Code | 구현 계획 11개(승진시험·직장후속·개발자특화·이직휴직·주말출근·돈메뉴·어른메뉴·출석업적·저장·오프라인·달력개편) 등록 (3장) |
| 0.3.35 | 2026-12-09 | Claude Code | `구현계획_달력개편.md` 줄에 "구현함"과 결정 범위 385·387~404 (3장) |
| 0.3.36 | 2026-12-09 | Claude Code | `구현계획_직장후속.md` 줄에 "구현함" (3장) |
| 0.3.37 | 2026-12-09 | Claude Code | `구현계획_승진시험.md` 줄에 "구현함" (3장) |
| 0.3.38 | 2026-12-09 | Claude Code | `구현계획_개발자특화.md` 줄에 "구현함" (3장) |
| 0.3.39 | 2026-12-09 | Claude Code | `구현계획_이직휴직.md` 줄에 "구현함" (3장) |
| 0.3.40 | 2026-12-10 | Claude Code | `구현계획_주말출근.md` 줄에 "구현함"과 결정 419~421 (3장) |
| 0.3.41 | 2026-12-10 | Claude Code | `구현계획_돈메뉴.md` 줄에 "구현함"과 결정 370~372·422 (3장) |
| 0.3.42 | 2026-12-10 | Claude Code | `구현계획_어른메뉴.md` 줄에 "구현함"과 결정 377·378 (3장) |
| 0.3.43 | 2026-12-10 | Claude Code | `구현계획_출석업적.md` 줄에 "구현함"과 결정 379~381·427 (3장) |
| 0.3.44 | 2026-12-11 | Claude Code | `구현계획_저장.md` 줄에 "구현함"과 결정 428~433 (3장) |
| 0.3.45 | 2026-12-11 | Claude Code | `구현계획_오프라인.md` 줄에 "구현함" (3장) |
