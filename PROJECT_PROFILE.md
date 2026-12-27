# 프로젝트 현황 프로필

## 문서 정보

| 항목 | 내용 |
|---|---|
| 문서 ID | DOC-ROOT-PROFILE |
| 작성 책임 역할 | Claude Code (조사 보조) |
| 검토·승인 역할 | 프로젝트 오너 |
| 상태 | Approved (결정 104) |
| 버전 | 0.4.103 |
| 조사일 | 2026-11-28 (갱신 2026-12-27) |
| 조사 기준 | `main` 브랜치, 커밋 `85f6a2f` (최초 조사). 병합 커밋 `c5abed9` 기준으로 갱신. 2026-11-29 갱신은 커밋 `1790946`에서 시작한 작업을 마친 뒤의 상태 |

> 저장소에서 직접 확인한 사실과 기존 문서에 적힌 계획을 나눠 적었어요. 확인하지 못한 것은 `확인 필요`로 남겼어요.

---

## 1. 핵심 요약

- **지금 (2026-12-25, `main` `14d3814`):** 고교부터 100세까지 한 판을 하는 Unity 화면이 있어요. 고객 게시판 123개 가운데 113개를 반영했고 10개는 일부예요 (결정 715. 2026-12-27 작업 브랜치 `feature/board-followup-7`까지는 117개·일부 6). 첫째 묶음은 PR #60, 둘째 묶음과 새 직업 셋, 92·93차 결정은 PR #61(`843da23`)로 머지했어요. 자영업 후속(결정 693~709)은 PR #62로 머지했어요([`docs/구현설계_고객게시판.md`](docs/구현설계_고객게시판.md) 3장). 전체 자동 테스트는 커밋 `b01095d`의 깨끗한 복사본에서 3,727개가 통과했어요. 화면은 Claude Code가 시뮬레이터에서 일부만 봤어요([`docs/구현항목_뼈대이후.md`](docs/구현항목_뼈대이후.md) 8-3). 고교 자퇴·검정고시는 구현함 (브랜치 `feature/dropout-ged-a`, PR #63 머지), 화면 확인은 2026-12-26 Claude Code가 시뮬레이터에서 했어요 (결정 710~721). 아래 줄들은 그때그때의 기록이에요 (MISMATCH-109).
- **저장소 루트에 Unity 프로젝트가 있어요** (`Assets/`, `Packages/`, `ProjectSettings/`, 2026-11-30 커밋 `fe32ad7`, 결정 211). 처음 올린 것은 URP 2D 템플릿이라, 2026-11-30에 Claude Code가 Unity CLI로 Built-in 2D 템플릿 프로젝트를 다시 만들어 바꿨어요 (결정 213, 218, 219, MISMATCH-022 해결). 2026-11-29까지는 Unity 파일이 없었어요.
- 저장소에 있는 것은 **기존 기획·설계 문서 6개**, **Mac 개발 환경 구성 문서 1개**(병합 `c5abed9`로 들어옴), **새 내용 문서 14개**(리스크, 개발 가이드, 게임 흐름, UI/UX 설계, 화면 명세, 화면 시안 기록, 기술 설계 로드맵 1단계·2단계, MVP 수치 초안 2개, 콘텐츠 목록, 저장 데이터 설계, 면접·시험 등급 설계, 프로토타입 결과 양식)와 **문제 은행 폴더**(`docs/quiz_bank/`), 관리 문서, **Python 스크립트 7개**(시뮬레이터 2개, 계산 예 1개, 데이터 변환·확인 2개, 문제 은행 생성 1개, 문제 은행 변환 1개), **프로토타입 게임 데이터 JSON 3개**, **문제 은행 JSON 15개**(`data/quiz_bank/v1/`), Figma 화면 시안 플러그인(`tools/figma_screens/`)예요.
- 문서 기준 진행 단계는 **로드맵 1단계(프로토타입) 코딩을 시작하기 전**이에요. 2026-11-28에 프로젝트를 만들고 Android 실기기 설치를 했어요. 아이폰이 없어 iOS 실기기 설치는 아직이고, Android만으로 0단계를 진행해요 (결정 207, 208). 처음 올린 URP 2D 프로젝트는 Built-in 2D로 다시 만들었고, 프로토타입 로직과 테스트를 `Assets/_Project/`로 복사했어요. Unity 6000.6.11f1 배치 실행에서 Edit Mode 테스트 35개가 통과했어요 (결정 213, 218, 219). 화면(UI)은 아직 없어요. MVP 수치 초안은 고등학교~취업 v4(결정 64, 67, 108~111, 117, 251~269)와 대학 이후 v5(결정 116, 120, 121~133, 138, 140~152, 195, 255~257)까지 만들었어요.
- Unity 프로젝트는 저장소 루트에 있어요 (`Assets/`, `Packages/`, `ProjectSettings/`, 결정 211). 처음 정한 `NthLife/` 하위 폴더(결정 68)를 바꿨어요.

---

## 2. 프로젝트 기본 정보

| 항목 | 값 | 근거 | 상태 |
|---|---|---|---|
| 저장소 이름 | Nth-Life | `README.md` 1행 | 확인됨 |
| 부제 | Nth Life: Idle Life Simulator | `README.md` 2행 | 확인됨 |
| 앱 이름 | N회차 인생, 영어 이름 Nth Life | `docs/결정사항.md` 결정 17·201·736·748, `ProjectSettings`의 `productName` | 기존 문서의 결정 (영어 이름은 제안) |
| 장르 | 방치형 인생 시뮬레이션 | `docs/인생방치_기획서_v3.md` 제목, 1장 | 기존 문서 |
| 엔진 | Unity 6, C# | `docs/인생방치_개발명세서.md` 1장 | 저장소 루트에 프로젝트 있음 (결정 211) |
| Unity 프로젝트 위치 | 저장소 루트 | 결정 211 (결정 68을 바꿈) | 결정됨 |
| 정확한 Unity 버전 | 6000.6.11f1 (Unity 6.6). 6.7 LTS가 나오면 옮김 | 결정 212 (결정 69를 바꿈), `ProjectSettings/ProjectVersion.txt` | 결정됨 |
| 렌더링 파이프라인 | Built-in 렌더러 2D 템플릿 (URP 2D 쓰지 않음). 처음 올린 URP 2D 프로젝트는 2026-11-30에 다시 만듦. Unity는 6.5부터 Built-in을 deprecated로 표시했지만 6.7 LTS까지 제공해요 | 결정 70, 213, 218, 219 | 결정됨 |
| Git LFS | 사용 (`.gitattributes`) | 결정 71, 291 | 확정 |
| 화면 방향 | 세로 고정 | 결정 73 | 결정됨 |
| UI 시스템 | uGUI (Unity UI) | 결정 74 | 결정됨 |
| 최상위 네임스페이스 | `NthLife` | 결정 75 | 결정됨 |
| 코드 테스트 | Unity Test Framework, Edit Mode | 결정 78 | 결정됨 |
| 기획 데이터 | `Assets/_Project/Data/`, JsonUtility로 읽음 | 결정 77, 85 | 결정됨 |
| 코드 편집기 | VS Code | 결정 86 | 결정됨 |
| 에디터 도구 패키지 | MCP for Unity (`com.coplaydev.unity-mcp`). 오너가 2026-11-30에 더함. 커밋 `81542a7e86292b5c4c21b1782c5af23b567f45ce`로 고정 | 결정 216, `Packages/manifest.json` | 결정됨 |
| 그래픽 | 2D | 명세서 1장 | 계획 |
| 대상 플랫폼 | Android, iOS | 명세서 머리말 | 계획 |
| 입력 방식 | 터치 (미니게임 터치, 접근성용 리듬 터치) | 기획서 5-3 | 기존 문서 |
| 저장 방식 | 로컬 JSON(중요 값 암호화) + 로그인 이용자는 Firestore 백업 | 명세서 5-3 | 계획 |
| 서버·네트워크 | Firebase (익명 로그인, Firestore, Remote Config, Analytics, Crashlytics, Cloud Functions). 인터넷이 없어도 실행 | 명세서 7장 | 계획 |
| 광고·결제 | Google AdMob 보상형 광고, Unity IAP | 명세서 1장, 8장 | 계획 |
| 멀티플레이 | 기존 문서에서 멀티플레이 설계를 찾지 못함. 이용자끼리 주식·게임 머니를 사고파는 기능은 두지 않음 | 기획서 9-4, 명세서 8-4 | 기존 문서 |
| 연령 등급 목표 | 15세 | 결정 18, 명세서 10-3 | 기존 문서의 결정 |
| 개발 인원 | 혼자 | 결정 49 | 기존 문서의 결정 |
| 개발 장비 | MacBook Pro | 명세서 머리말, 2장 | 기존 문서 |
| 문서 언어 | 한국어 | 모든 문서 | 확인됨 |

---

## 3. 저장소 구조

```text
Nth-Life/
├── README.md                    # 프로젝트 소개, 문서·도구 목록
├── CLAUDE.md, AGENTS.md, PLAN.md, DESIGN.md, PROJECT_PROFILE.md   # 관리 문서
├── .gitignore, .editorconfig    # Git 제외 규칙, C# 형식·이름 규칙 (결정 82)
├── Assets/, Packages/, ProjectSettings/   # Unity 프로젝트 (저장소 루트, 결정 211. 2026-11-30 Built-in 2D로 다시 만듦, 결정 219). 코드·테스트·데이터는 Assets/_Project/
├── docs/                        # 문서 (한글 파일 이름, 폴더 없이 한곳에 둠)
│   ├── 인생방치_기획서_v3.md      # 961줄 (기존, 2026-11-29 결정 반영, 13~15차는 결정 154)
│   ├── 인생방치_개발명세서.md      # 506줄 (기존, 2026-11-29 12-1 예상 기간 추가, 13·14차 결정 반영)
│   ├── 기능_정리_필수_추가개선.md  # 276줄 (기존)
│   ├── 결정사항.md                # 720줄 (기존, 결정 1~330)
│   ├── 프로토타입_명세.md          # 268줄 (기존)
│   ├── 프로토타입_수치초안.md      # 146줄 (기존)
│   ├── 맥_개발환경_구성.md         # 265줄 (기존, 병합 `c5abed9`로 들어옴)
│   ├── 리스크_관리.md, 개발_가이드.md                        # 새 문서 (2026-11-28)
│   ├── 게임_흐름.md, UI_UX_설계.md, 화면_명세.md,
│   │   기술설계_로드맵1단계.md, MVP_수치초안_고교_취업.md      # 새 문서 (2026-11-29)
│   ├── MVP_수치초안_인생전체.md, 콘텐츠_목록.md,
│   │   저장_데이터_설계.md                                  # 새 문서 (2026-11-29, 12차 결정 뒤)
│   ├── 프로토타입_결과.md        # 새 문서, 양식만 (2026-11-29, 결과는 프로토타입 뒤)
│   ├── 화면_시안_기록.md         # Figma 화면 시안 기록 (2026-12-01)
│   ├── 면접_시험_등급_설계.md     # 새 문서 (2026-12-01, 28차 결정)
│   ├── quiz_bank/               # 문제 은행 원본: README.md, v1/*.md 15개 (2026-12-01, 결정 259~261)
│   ├── 기술설계_로드맵2단계.md    # 새 문서 (2026-11-30, 결정 205). 1단계 문서는 위 기술설계_로드맵1단계.md (이전 이름 프로토타입_기술설계.md, 결정 204)
│   ├── 세션_답변_정리와_할_일.md  # 작업 기록 (2026-11-29, 다른 세션이 main에 추가, 커밋 `408b64c`)
│   ├── INDEX.md, WORKFLOW.md, ROLES_AND_RESPONSIBILITIES.md  # 관리 문서
│   └── templates/DOCUMENT_TEMPLATE.md
├── tools/
│   ├── prototype_sim/
│   │   ├── sim.py               # 70줄, 초1~중3 (기존)
│   │   ├── params_draft_v1.json # 선택지 17개 (기존)
│   │   ├── params_draft_v2.json # 선택지 19개 (기존)
│   │   ├── sim_high.py          # 고교~취업 (2026-11-29, v4 규칙 2026-12-01, v5 4칸 2026-12-09, v6 --game 2026-12-23)
│   │   ├── params_high_draft_v1.json  # 고교 선택지 20개 (2026-11-29)
│   │   ├── params_high_draft_v2.json  # v2, 10차 결정 반영 (2026-11-29)
│   │   ├── params_high_draft_v3.json  # v3, 11차 결정 반영 (2026-11-29)
│   │   ├── params_high_draft_v4.json  # v4, 28차 결정 반영 (2026-12-01)
│   │   ├── params_high_draft_v5.json  # v5, 달력 개편 (2026-12-09)
│   │   ├── params_high_draft_v6.json  # v6, 학교 카드 뽑기 규칙 비교 (2026-12-23)
│   │   ├── params_high_draft_v7.json  # v7, 91차 665·667 (2026-12-24)
│   │   ├── life_calc.py         # 대학 이후 계산 예 (2026-11-29, v5 규칙 2026-12-01, v6 D-20 비교 2026-12-14, 무작위 없음)
│   │   ├── living_loan_calc.py  # 노후 생활비 대출 경계 계산 (2026-12-18, 결정 552, life_calc.py의 식을 씀, 무작위 없음)
│   │   ├── career_calc.py       # 새 직업 셋의 수치 비교 (2026-12-23, 결정 585, 자영업만 시드 고정 무작위)
│   │   ├── campus_calc.py       # 대학 휴학 균형과 학점 (2026-12-23, 게시판 22·23, 무작위 없음)
│   │   ├── params_campus_draft_v1.json  # campus_calc.py의 수치 (2026-12-23)
│   │   ├── params_life_draft_v1.json  # 대학 이후 수치 초안 v1 (2026-11-29)
│   │   ├── params_life_draft_v2.json  # v2, 13차 결정 반영 (2026-11-29)
│   │   ├── params_life_draft_v3.json  # v3, 15차 결정 반영 (2026-11-29)
│   │   ├── params_life_draft_v4.json  # v4, v3 + 대표 60세 뒤 계산 예 (2026-11-30, 결정 195)
│   │   ├── params_life_draft_v5.json  # v5, 대학 등급별 월급 가산 (2026-12-01, 결정 255)
│   │   ├── params_life_draft_v6.json  # v6, v5 + D-20 유산 단계 비교 (2026-12-14, 결정 493·512)
│   │   ├── params_life_draft_v7.json  # v7, 노후 생활비 단계 (2026-12-23, 게시판 77)
│   │   ├── params_life_draft_v8.json  # v8, v7 + 새 직업 careers (2026-12-23, 결정 585)
│   │   └── params_life_draft_v9.json  # v9, v8 + 가게 자리 셋 careers.shop.spots (2026-12-24, 결정 701)
│   ├── content_gen/
│   │   ├── make_question_bank.py  # 문제 은행·면접 질문 초안 생성 (2026-11-29, 결정 171. v2는 2026-11-30, 결정 194)
│   │   ├── interview_questions_source.json  # 면접 질문 30개 원본
│   │   └── build_quiz_bank.py     # 276줄, 문제 은행 검사·JSON 변환 (2026-12-01)
│   ├── figma_screens/             # Figma 화면 시안 로컬 플러그인 (manifest.json, code.js)
│   └── data_export/
│       ├── convert_prototype.py # 145줄, 수치 초안 → 게임 데이터 (2026-11-29)
│       └── verify_prototype.py  # 152줄, 게임 데이터로 sim.py 결과 재현 (2026-11-29)
└── data/
    ├── mvp_draft/               # exam_questions.json(180문항), interview_questions.json(30개), 모두 제안
    ├── quiz_bank/v1/            # 문제 은행 JSON 15개, 508문항 (스크립트 출력)
    └── prototype/               # choices.json(28행), schools.json(5곳), prototype_rules.json
```

- 줄 수는 2026-11-29 `wc -l` 기준이에요.
- `documentation-starter/`(문서 체계 템플릿 원본 70개)는 결정 84로 지웠어요. 커밋 `7e3d358`부터 `1790946`까지에 남아 있어요.
- 작업별로 바뀐 파일은 [9장](#9-이번-작업으로-바뀐-파일)에 적었어요.
- Git 브랜치 (최초 조사 때): 로컬 `main`, 원격 `origin/main`과 `origin/claude/game-planner-app-features-84h3we` (세 브랜치 모두 `85f6a2f`), 커밋 12개, 모두 2026-11-27 작성
- 그 뒤: 원격 `claude/game-planner-app-features-84h3we`에 커밋 2개(`26d0cb4`, `a6369a6`)가 추가됐고, `main`에 병합함 (`c5abed9`). 브랜치는 원격에 남아 있음

---

## 4. Unity 구성

| 구분 | 저장소 상태 | 기존 문서의 계획 |
|---|---|---|
| Scene | `Assets/_Project/Scenes/Main.unity` 하나에 모든 화면이 있음. 템플릿 `Assets/Scenes/SampleScene.unity`도 남아 있음 (2026-12-23) | Boot, Main, Minigame, Ending (명세서 4장) |
| Script | `Assets/_Project/Scripts/`에 C# 파일 269개 (Core, DataModels, Characters, Gauges, Idle, Life, Save, UI. 2026-12-23) | `Assets/_Project/Scripts/` 아래 Core, Life, Gauges 등 16개 폴더 (명세서 4장) |
| Prefab | 1개 (`Art/CharacterAnim/male_elementary`, 2026-12-23) | `Assets/_Project/Prefabs/` (명세서 4장) |
| ScriptableObject | 없음 | 기존 문서에 언급 없음. 기획 데이터는 JSON으로 분리 (명세서 6장) |
| 어셈블리·테스트 | `NthLife.Core`, `NthLife.UI`, `NthLife.UI.Editor`, `NthLife.Core.Tests`, `NthLife.UI.Tests`. 테스트 코드 파일 163개 (2026-12-23) | `NthLife.Core`(UnityEngine 참조 없음), `NthLife.UI`, `NthLife.Core.Tests` (제안, [`docs/기술설계_로드맵1단계.md`](docs/기술설계_로드맵1단계.md) 3장) |
| 데이터 | `Assets/_Project/Data/` 아래 `Prototype`, `Outfits`, `QuizBank` (`QuizBank`의 폴더 이름은 MISMATCH-106. 2026-12-23) | Google Sheets → JSON → `Assets/_Project/Data/`에 기본값 저장 → Remote Config (명세서 6-4, 결정 77) |
| UI | uGUI 화면을 코드로 만들어 `Main.unity`에 저장 (2026-12-23. 세로 고정과 패키지 이름 `com.sw.nthlife`는 설정함, 결정 73, 215) | `Scripts/UI/` (명세서 4장), uGUI (결정 74), 세로 고정 (결정 73) |
| 오디오 | 효과음 12개 (2026-12-23, [`docs/소리_목록.md`](docs/소리_목록.md)). 배경 음악 없음 | `Assets/_Project/Audio/` 폴더만 있음 (명세서 4장) |
| 저장 | 기기에 저장하고 이어 하기 (2026-12-23, [`docs/저장_데이터_설계.md`](docs/저장_데이터_설계.md)). 서버 백업은 없음 | 명세서 5-3 |
| 외부 SDK | 없음 | Firebase, AdMob, IAP를 `Assets/Plugins/`에 둠 (명세서 4장) |

- 위 "기존 문서의 계획" 칸은 설계안이에요. 실제 구현과 맞는지는 Unity 프로젝트가 생긴 뒤 확인해야 해요.

---

## 5. 기존 문서 현황

| 문서 | 목적 | 작성 기준일 | 상태 표기 | 조치 |
|---|---|---|---|---|
| [`docs/인생방치_기획서_v3.md`](docs/인생방치_기획서_v3.md) | 게임 전체 기획 (개요, 스토리, 시스템, 인생 단계, 경제, 수익화, 정책, 범위) | 2026-11-27 (2026-11-29 관계있는 결정 반영) | Approved (결정 103) | 재사용 (GDD 역할) |
| [`docs/인생방치_개발명세서.md`](docs/인생방치_개발명세서.md) | 기술 선택, 개발 환경, 구조, 모듈, 데이터, 서버, 빌드, 비용, 로드맵 | 2026-11-27 | Approved (결정 103) | 재사용 (기술 문서 역할) |
| [`docs/기능_정리_필수_추가개선.md`](docs/기능_정리_필수_추가개선.md) | 필수 기능, MVP 범위 확인 필요 항목, 추가 개선 기능 분류 | 2026-11-27 | Approved (결정 103) | 재사용 (MISMATCH-004, 005 해결) |
| [`docs/결정사항.md`](docs/결정사항.md) | 결정 1~217 (1~24차)와 남은 결정 항목 | 2026-11-27 | Approved (결정 103) | 재사용 (결정 기록 역할) |
| [`docs/프로토타입_명세.md`](docs/프로토타입_명세.md) | 로드맵 1단계(초1~중3 + 고교 입시) 프로토타입 명세 | 2026-11-27 | Approved (결정 103) | 재사용 (프로토타입 계획 역할) |
| [`docs/프로토타입_수치초안.md`](docs/프로토타입_수치초안.md) | 프로토타입 수치 초안 v2와 시뮬레이션 결과 | 2026-11-27 | Approved (결정 103), 수치는 초안 | 재사용 (밸런스 역할) |
| [`docs/맥_개발환경_구성.md`](docs/맥_개발환경_구성.md) | Mac 로컬 개발 환경 설치 항목과 절차, 로드맵 0단계 완료 확인, Smart Merge 설정 (병합 `c5abed9`로 들어옴) | 2026-11-28 | Approved (결정 103) | 재사용 (DEVELOPMENT_GUIDE의 개발 환경 부분, MISMATCH-010, 011 해결) |
| [`tools/prototype_sim/`](tools/prototype_sim/) | 수치 초안의 학교별·집안 형편별 입학 성공률 계산 | - | - | 재사용 |

- 기존 문서에는 상태 표기가 없었어요. 2026-11-29에 결정 103으로 7개 모두 Approved로 정하고 머리말에 적었어요 (OPEN-003 해결).
- 관리 문서는 Approved(결정 104), [`docs/INDEX.md`](docs/INDEX.md) 3장의 새 내용 문서는 Draft예요 (결정 182).
- 43개 문서 체계와 연결한 결과는 [`docs/INDEX.md`](docs/INDEX.md)에 있어요.

### 기존 문서에서 확인한 작성 규칙

기존 문서 6개에 공통으로 보이는 방식이에요. [`CLAUDE.md`](CLAUDE.md)에 그대로 옮겼어요.

| 규칙 | 확인한 위치 |
|---|---|
| 문서 머리에 날짜와 바탕 문서를 적음. 표기는 문서마다 다름: "작성 기준일"(기획서·명세서·기능 정리·프로토타입 명세·수치 초안), "결정일"(결정사항) / "기준 문서"(명세서·기능 정리·결정사항·프로토타입 명세), "대상"(수치 초안), "범위"(기획서) | 6개 문서 머리말 |
| 표에 "근거" 칸을 두고 기획서 장·절 번호, "결정 N", "명세서 N"으로 출처를 적음. 명세서 5-1은 같은 역할의 칸 이름이 "기획서 위치" | 기능 정리, 결정사항, 프로토타입 명세, 명세서 5-1 |
| 기준 문서에 없는 내용은 "제안", "팀장 의견"으로 따로 표시 | 프로토타입 명세 머리말·2장·4장·5장·12장, 기능 정리 5장 |
| 수치는 초안으로 표시하고 프로토타입 뒤에 확정 | 결정 34, 수치 초안 머리말 |
| 실제 제도 수치에는 기준일과 출처를 붙임 | 기획서 8장, 17장, 20장 |
| 결정은 결정사항.md에 차수별 표로 쌓고, 명세서·프로토타입 문서에 반영. 기획서 v3는 처음 커밋(`b98adcb`) 뒤로 고친 적이 없다가, 2026-11-29에 결정 1~86 가운데 기획서와 관계있는 결정을 반영함 (결정 72, MISMATCH-008 해결) | 결정사항 1장, 명세서 5-1-1, 커밋 `085d44c`, `git log -- docs/인생방치_기획서_v3.md` |

---

## 6. 시스템 구현 현황

| 시스템 | 구현 상태 | 근거 |
|---|---|---|
| 명세서 5-1의 게임 모듈 22개 (AgeClock ~ Shop) | 저장소에 구현 코드 없음 | 명세서 5-1, 저장소 검색 |
| 프로토타입 수치 시뮬레이터 | Python으로 구현됨. 게임 코드가 아니라 수치 확인용 | `tools/prototype_sim/sim.py` |
| 고교~취업 수치 시뮬레이터 | Python으로 구현됨 (2026-11-29) | `tools/prototype_sim/sim_high.py` |
| 새 직업·대학 휴학과 학점 계산 | Python으로 구현됨 (2026-12-23) | `tools/prototype_sim/career_calc.py`, `campus_calc.py` |
| 게임 데이터 변환·확인 | Python으로 구현됨 (2026-11-29). 변환한 데이터로 `sim.py`와 같은 결과가 나오는 것을 확인함 | `tools/data_export/` |

### 시뮬레이터가 다루는 규칙 (sim.py 기준)

- 선택 27칸(초등 18칸, 중학교 9칸), 보기 3개(공부·놀기·예체능에서 하나씩, 가중치 반영)
- 칸마다 용돈 지급과 생존 게이지 자연 감소
- 생존 게이지가 경고 기준 아래로 내려가면 강제 휴식, 0이 처음이면 다음 칸 입원, 두 번째면 조기 종료
- 성향(중학교부터)과 재능(예체능 횟수) 배율
- 목표 학교 4곳(과학고, 외고·국제고, 예술고, 취업학교)의 입학 성공률. 일반고는 계산하지 않음

### 실행 확인 (2026-11-28, Python 3.13.18)

```bash
cd tools/prototype_sim && python3 sim.py params_draft_v2.json
```

| 학교 | 형편 1 | 형편 2 | 형편 3 | 형편 4 | 형편 5 |
|---|---|---|---|---|---|
| 과학고 | 65% | 71% | 73% | 74% | 79% |
| 외고·국제고 | 65% | 72% | 75% | 76% | 80% |
| 예술고 | 73% | 76% | 81% | 80% | 78% |
| 취업학교 | 70% | 70% | 69% | 70% | 71% |

- 위 결과는 `docs/프로토타입_수치초안.md` 8장 표와 모두 같아요.
- `params_draft_v2.json`의 시작값, 자연 감소, 용돈, 경고 기준, 강제 휴식·입원 회복량, 성향·재능 기준과 배율, 선택지 19개의 효과·비용·가중치도 수치 초안 2~7장과 모두 같아요.
- 실행은 결과 확인용이었고, 파일은 바꾸지 않았어요.
- 2026-11-29: 같은 명령으로 다시 돌려 같은 결과를 확인했고, `verify_prototype.py`(게임 형식 데이터 사용)도 한 글자도 다르지 않은 결과를 냈어요.

---

## 7. 미확정 사항과 문서 간 불일치

### 7-1. 미확정 사항

| ID | 항목 | 확인한 사실 | 확인할 것 | 확인 역할 |
|---|---|---|---|---|
| OPEN-001 **(해결)** | Unity 프로젝트 위치 | 저장소에 Unity 파일이 하나도 없음. 2026-11-28 프로젝트 오너가 이 저장소 폴더를 Unity Hub에서 열려다 "Unity 프로젝트가 아님"으로 열지 못함 → 아직 만들지 않았고, 이 저장소에 넣으려는 것으로 보임 | **결정 68로 정함: 저장소 안 `NthLife/` 폴더.** 남은 것: 실제로 프로젝트를 만든 뒤 이 프로필을 다시 조사 | 프로젝트 오너 → 2026-11-30 결정 211로 저장소 루트로 바뀜 |
| OPEN-002 **(해결)** | Unity 버전·렌더링 파이프라인 | 명세서에는 "Unity 6 (LTS 버전 사용 권장)", "2D"만 있음 | **결정 69·70으로 정함:** 설치 때 가장 최신 Unity 6 LTS, Built-in 렌더러 2D 템플릿. 남은 것: 프로젝트를 만든 뒤 `NthLife/ProjectSettings/ProjectVersion.txt`의 버전 번호 기록 | 프로젝트 오너 → 2026-11-30 버전 6000.6.11f1(결정 212), 템플릿은 Built-in으로 다시 만듦(결정 213) |
| OPEN-003 **(해결)** | 기존 문서의 승인 상태 | 7개 문서(병합으로 들어온 맥 개발 환경 문서 포함) 모두 상태 표기 없음 | **결정 103으로 7개 모두 Approved** (2026-11-29). 각 문서 머리말에 적음 | 프로젝트 오너 |
| OPEN-004 **(해결)** | 새 문서 배치 방식 | 기존 문서는 `docs/` 바로 아래, 한글 파일 이름 | **결정 105로 지금 방식 유지** (`docs/` 바로 아래, 한글 이름, [`docs/INDEX.md`](docs/INDEX.md) 6장) | 프로젝트 오너 |
| OPEN-005 **(해결)** | `documentation-starter/` 처리 | 참고용으로 압축을 푼 템플릿 70개 파일. 커밋 `7e3d358`에 함께 커밋함 | **결정 84로 삭제함** (2026-11-29). 커밋 이력에서 되살릴 수 있음 | 프로젝트 오너 |
| OPEN-006 | 게임 기획 미결정 항목 | 결정사항.md 4장과 기획서 19장에 정리돼 있음. 새 문서의 미정 항목은 각 문서의 "미확정 사항" 표와 MVP 수치 초안 9장 | 이 문서에서 다시 적지 않고 원본을 따름 | 프로젝트 오너 |
| OPEN-007 | 취업 구현에서 오너가 정할 표시 문구 (결정 330) | 구현은 확인 필요인 채 둠: (1) 취준 해 여름 칸에서 회사가 아닌 장소가 "방학 · …"으로 표시되고 칸 이름도 "여름방학"임(취업_설계 4-1은 "학기·방학·학기"라 부름), (2) 해 시작 병역 중 마을 시계(HUD)가 지난 해 마지막 칸("○세 · 취업 준비 N년차 · 2학기")을 보임(날짜 줄은 "○월 ○일 · 병역 중"으로 맞음), (3) 병역 중 대학 연애 상대 캐릭터가 집에 서 있음(기존 연애 표시, 이번 범위 밖), (4) POP-20이 결과 화면 위에 그려져 [다음] 버튼이 아래에 활성으로 남음(무해) | 문구를 정하고 고칠지 오너가 고름. 병역 중 HUD는 "병역" 고정 문구로 바꾸는 방법이 있음(제안) | 프로젝트 오너 |

### 7-2. 문서 간 불일치

처음에는 고치지 않고 기록만 했어요. 2026-11-29에 오너 요청("모든 문서 정리")으로 MISMATCH-003~012를 모두 고쳤어요. 해결된 항목은 ID에 **(해결)**을 붙이고 어떻게 해결됐는지 적었어요. 새로 찾은 불일치는 MISMATCH-013부터 이어서 적어요.

| ID | 위치 | 내용 | 비교한 위치 |
|---|---|---|---|
| MISMATCH-001 **(해결)** | `README.md` 문서 표 | 수치 초안을 "수치 초안 v1과 시뮬레이션 결과"로 소개함 → 병합한 커밋 `26d0cb4`에서 "v2"로 고쳐짐 (병합 `c5abed9`) | `docs/프로토타입_수치초안.md` 제목은 "v2" |
| MISMATCH-002 **(해결)** | `README.md` 도구 표, `sim.py` 2행 주석 | 사용법 예시가 `params_draft_v1.json` → 같은 커밋 `26d0cb4`에서 둘 다 `params_draft_v2.json` 기준으로 고쳐짐 (`sim.py` 주석에는 v1 파일 이름도 함께 적음) | 수치 초안 문서의 기준 수치 파일은 `params_draft_v2.json` (v1도 실행은 됨) |
| MISMATCH-003 **(해결)** | 명세서 머리말 | "반영한 결정: 1차·2차 결정" | 명세서 5-1-1에는 3차~7차 결정 내용도 들어 있음 (예: 결정 21~28, 31, 33, 37, 39, 40, 44, 60, 65) → 2026-11-29 해결: 머리말을 "1~7차 결정 가운데 MVP 범위·설계에 관한 결정, 8차 68~71, 9차 73·74·77·85·86"으로 고침 |
| MISMATCH-004 **(해결)** | 기능 정리 1장 | 능력치 4~5개, 고교 3~4종, 회사 1곳, 엔딩 3~4개 | 결정 9(능력치 6개), 11(고교 5종), 14(회사 6곳), 31(엔딩 6개). 기능 정리 2장에는 결정사항.md를 보라는 안내가 있지만 1장은 그대로임 → 2026-11-29 해결: 1장 수치를 결정 9·11·14·8·31 기준으로 고치고 머리말에 갱신 안내를 넣음 |
| MISMATCH-005 **(해결)** | 기능 정리 4장 안내 문구 | "출처 링크의 `%20`은 아직 확인하지 않았어요" | 결정 63 결과: 확인하고 명세서를 고침 → 2026-11-29 해결: 안내 문구를 "같은 날 확인하고 지웠어요 (결정 63)"로 고침 |
| MISMATCH-006 **(해결)** | 결정사항 4장 "야근 세부" 행 | 칼퇴 문화 해금을 "MVP에 넣을지"를 남은 항목으로 적음 | 결정 60: MVP에 넣기로 함 (야식 버프·택시비 수치는 아직 남음) → 2026-11-29 해결: 행을 결정 60·65 기준(남은 것은 야식 버프·택시비 수치, 해금 조건)으로 고침 |
| MISMATCH-007 **(해결)** | 결정사항 4장 첫 표 | 표 머리글이 두 번 나오고, 그 사이에 설명 문장이 끼어 있어 표가 깨져 보임 | 같은 문서 168~173행 → 2026-11-29 해결: 중복된 표 머리글을 지움 |
| MISMATCH-008 **(해결)** | 기획서 19장 "아직 정하지 않은 것" | 이직과 환생, 앱 이름, 능력치 게이지 개수, 유료 게임 머니 판매 여부, 연령 등급 목표를 미정으로 적음 | 결정 19, 17, 9, 20, 18에서 정함 (유료 게임 머니 상한 값, 앱 이름 상표 확인, 학교별 입학 수치는 아직 미정) → 2026-11-29 해결: 결정 72로 기획서에 결정 1~86 가운데 기획서와 관계있는 결정을 반영하고 19장에 결정 번호를 표시함 |
| MISMATCH-009 **(해결)** | `tools/prototype_sim/params_draft_v*.json`의 `choices` 형식 | 키가 `cat`, `stage`(`elem`/`mid`/`both`), `name`, `cost`(만원 단위), `eff`(`top` 포함), `weight`. 학교 입학 조건은 JSON이 아니라 `sim.py`의 `SCHOOL`에 있음 | 프로토타입 명세 10장 데이터 시트: `id`, `category`, `stage`(`elementary`/`middle`), `slot`, `title`, `cost.money`, `effects.*`, `tendency`, `conditions.*`. 학교는 별도 `schools` 시트 → 2026-11-29 해결: 형식은 그대로 두고 `tools/data_export/convert_prototype.py`로 게임 형식(`data/prototype/`)으로 바꿈. 바꾼 데이터로 `sim.py`와 같은 결과가 나오는 것을 `verify_prototype.py`로 확인함 |
| MISMATCH-010 **(해결)** | 맥 개발 환경 문서 3장 "저장소 클론" | `git checkout claude/game-planner-app-features-84h3we`를 안내하고, "2026년 11월 28일 기준으로 `main`에는 아직 병합하지 않았어요"라고 적음 | 같은 날 `main`에 병합함 (`c5abed9`). 이제 `main`에 모든 문서와 시뮬레이터가 있음 → 2026-11-29 해결: 3장을 `main` 기준 클론 안내로 고침 |
| MISMATCH-011 **(해결)** | 맥 개발 환경 문서 머리말 | "편집기: VS Code (결정)" | 결정사항.md에 편집기 결정이 없음. 명세서 2장·3장은 "VS Code 또는 Rider" → 2026-11-29 해결: 결정 86(VS Code)을 내리고 맥 문서 머리말, 명세서 2·3장, 개발 가이드 1장을 맞춤 |
| MISMATCH-012 **(해결)** | 명세서 4장 폴더 구조 | 기획 데이터 JSON 폴더를 `Assets/_Project/Data/`로 그림 | 명세서 6-4 데이터 작업 흐름은 "Assets/Data에 기본값 저장" → 2026-11-29 해결: 결정 77(`Assets/_Project/Data/`)로 명세서 6-4, 기능 정리 1-7, 개발 가이드를 맞춤 |
| MISMATCH-013 **(해결)** | 과학고 결과 문구: `data/prototype/schools.json`, `tools/data_export/convert_prototype.py`, 프로토타입 명세 8장·10-2 | "공대·의대 보너스" (기획서 5-2 원문을 그대로 씀). 프로토타입 결과 화면(SCR-06)에 보임 | 결정 91: MVP 전공에 의대를 넣지 않음. 문구를 고칠지는 오너가 정함 (2026-11-29 기록) → 2026-11-29 해결: 결정 112로 "공대·자연과학 보너스"로 고침 (데이터·변환 스크립트·프로토타입 명세. 기획서 5-2 표는 원문으로 두고 MVP 안내에 적음) |
| MISMATCH-014 **(해결)** | `tools/prototype_sim/params_high_draft_v3.json`의 `track_weights`, MVP 수치 초안 3장 | 이과만 비중을 바꾸고(0.5·1.5·0.5·1.5) 문과는 1·1·1·1 | 결정 109를 고를 때 보기 설명: "이과는 수학·탐구, 문과는 국어·영어 비중을 높임". 시험해 보니 문과 비중까지 올리면 차이가 커졌다는 이유로 다르게 구현함. 오너 확인 필요 (2026-11-29 기록) → 2026-11-29 해결: 결정 117로 v3대로(이과만 바꿈) 확정 |
| MISMATCH-015 **(해결)** | 기획서 18장, `docs/기능_정리_필수_추가개선.md` 1-3 "직급 5단계" | 직급 5단계 | 기획서 6-2 개발자 관리 트랙은 "시니어 → 팀장 → 본부장 → 대표"라서 신입·주니어부터 세면 6단계. [`docs/MVP_수치초안_인생전체.md`](docs/MVP_수치초안_인생전체.md) 3-1은 6단계로 초안을 잡음. 오너 확인 필요 (2026-11-29 기록) → 2026-11-29 해결: 결정 125(관리 트랙만 6단계, "직급 5단계"는 회사원·기술 트랙 기준). 기능 정리 1-3과 명세서 5-1-1에 적어 둠. 기획서 18장은 고치지 않음 |
| MISMATCH-016 **(해결)** | 기획서 9-1 투자 상품 표 | 개별 주식 "가상 기업 20곳" | 기획서 18장 MVP와 기능 정리 1장은 "가상 기업 10곳 정도". [`docs/MVP_수치초안_인생전체.md`](docs/MVP_수치초안_인생전체.md) 5장은 MVP 기준 10곳으로 초안을 잡음 (9-1이 업데이트 뒤 전체 규모인지 확인 필요). 오너 확인 필요 (2026-11-29 기록) → 2026-11-29 해결: 결정 128(MVP 10곳, 9-1의 20곳은 업데이트 뒤 규모) |
| MISMATCH-017 **(해결)** | 기획서 18장 MVP 목록 | 전문대, 재수, 청년월세 지원, 개발자 특화 시스템(기술 부채·서버 장애 대응·기술 스택 카드), 복권, 청년미래적금, 주식 이벤트(폭락장·소문 함정·회사 실적 연동·정보 아이템)가 MVP 목록에 없음 | 13차 결정 124, 126, 127, 138과 14차 결정 140, 141, 143으로 MVP에 넣음. 기획서는 오너 요청 없이 고치지 않으므로(CLAUDE.md 5장) 결정사항.md 2장과 명세서 5-1-1이 앞선다고 적음. 기획서 18장에 반영할지는 오너가 정함 (2026-11-29 기록) → 2026-11-29 해결: 결정 154로 기획서도 결정에 맞춰 고침 (바꿀 부분만, 결정 번호 표시) |
| MISMATCH-018 **(해결)** | 기획서 9-4, 명세서 13 점검표(바꾸기 전), 기능 정리 1-6 | "복권·카지노처럼 사행 행위를 그대로 흉내 낸 콘텐츠는 넣지 않는 것을 권장" | 결정 140으로 복권을 MVP에 넣음 (오너가 등급 상향 위험 감수). 명세서 13 점검표와 기능 정리 1-6, 리스크 R-04는 결정에 맞춰 고침. 기획서 9-4는 오너 요청 없이 고치지 않음 (2026-11-29 기록) → 2026-11-29 해결: 결정 154로 기획서도 결정에 맞춰 고침 (바꿀 부분만, 결정 번호 표시) |
| MISMATCH-019 **(해결)** | 기획서 7장(엔딩 표, 노후), 5-7 | 조기 종료 "생존 게이지가 0이 되어 종료", 행복한 노후 "가족과 건강을 지키며 마무리". 고졸 회사 등급 제한 규칙은 없음 | 결정 158(은퇴 뒤 두 번째 0은 정산), 159(행복한 노후에 가족 조건 없음), 156(고졸 첫 취업 B~E급). 기획서는 오너 요청 없이 고치지 않고 결정이 앞섬 (2026-11-29 기록) → 2026-11-29 해결: 결정 168로 기획서 5-7·7장에 반영 |
| MISMATCH-020 **(해결)** | [`PLAN.md`](PLAN.md) 3장 6단계 제목(73줄)과 4장 완료 판정 기준 6번(86줄) | 6단계 제목은 "6단계. 오너 확인 — 완료 (2026-11-29)", 완료 판정 기준 6번은 "6단계 오너 확인이 끝났다. ← 아직" | 같은 문서 안에서 서로 달라요. 어느 쪽이 맞는지는 오너가 정함 (2026-11-29 기록, PLAN.md는 고치지 않음) → 2026-11-29 해결: 결정 181(아직으로 봄)로 6단계 제목을 "진행 중"으로 고침 |
| MISMATCH-021 **(해결)** | [`AGENTS.md`](AGENTS.md) 17줄, [`docs/WORKFLOW.md`](docs/WORKFLOW.md) 52줄 | 지금 상태를 "새 내용 문서 7개는 Draft"로 적음 | [`docs/INDEX.md`](docs/INDEX.md) 3장의 새 문서는 지금 11개이고 모두 Draft (작업 기록 `세션_답변_정리와_할_일.md` 포함). 결정 104의 "7개"는 결정할 때의 개수라서 불일치로 보지 않음 (2026-11-29 기록, 두 문서는 고치지 않음) → 2026-11-29 해결: 결정 182로 두 문서에서 개수를 빼고 INDEX 3장을 가리킴 |
| MISMATCH-022 **(해결)** | 올라온 Unity 프로젝트 (`ProjectSettings/`, `Packages/manifest.json`, 2026-11-30 `fe32ad7`) | 템플릿 Universal 2D(URP 17.6.0, `Assets/Settings/UniversalRP.asset`), `defaultScreenOrientation: 4`(자동 회전), `applicationIdentifier` Standalone `com.DefaultCompany.2D-URP`만 있음 | 결정 70(Built-in 2D), 73(세로 고정), 215(`com.sw.nthlife`)와 다름 → 결정 213으로 Built-in 2D로 다시 만들어 올리고, 올라오면 세로 고정과 패키지 이름을 설정해요. 2026-11-30 두 번째 푸시(`1807b6d`, `949b9e9`)는 패키지와 `.gitignore`만 바꿔서 프로젝트는 그대로 URP 2D예요 (결정 217) → 2026-11-30 해결: Claude Code가 Built-in 2D 템플릿(`com.unity.template.2d`)으로 다시 만들어 바꾸고, `defaultScreenOrientation: 0`(세로), `applicationIdentifier` Android·iPhone `com.sw.nthlife`를 설정함. URP 패키지·에셋이 없고, QualitySettings의 `customRenderPipeline` 6곳과 GraphicsSettings의 `m_CustomRenderPipeline`은 모두 비어 있음 (결정 218, 219). 회사 이름(`DefaultCompany`)과 Standalone 식별자는 정한 결정이 없어 템플릿 기본값 그대로예요 |
| MISMATCH-023 | 기획서 13-4(환생석으로 성별·이름 다시 정하기), 18장(퇴근길 이벤트는 업데이트, 일일 퀘스트·점심 룰렛·인테리어는 MVP 목록에 없음) | 처음 설계 그대로임 | 결정 221(이름은 새 인생마다 무료), 220(네 기능을 MVP에 넣음). 기획서는 오너 요청 없이 고치지 않으므로 결정사항.md와 명세서 5-1-1이 앞섬 (2026-12-01 기록) |
| MISMATCH-024 | 기획서 4-1(게이지가 차면 생산이 멈춤) | 켜 둔 동안과 꺼 둔 동안을 나누지 않음 | 결정 245: 꺼 둔 동안은 1년 게이지가 가득 차도 8시간까지 생산하고, 켜 둔 동안만 멈춤. 기획서는 오너 요청 없이 고치지 않으므로 결정사항.md와 명세서 5-2가 앞섬 (2026-12-01 기록) |

- 처음 기획서 18장 MVP 범위와 결정 뒤 MVP 범위가 다른 점은 결정사항.md 2장에 이미 정리돼 있어서 불일치로 보지 않았어요. 2026-11-29에 18장도 결정에 맞춰 다시 썼어요 (결정 72). 기준은 결정사항.md와 명세서 5-1-1이에요 ([`DESIGN.md`](DESIGN.md) 2장).

| MISMATCH-025 | 기획서 5-7(답변 선택지 2~4개) | 처음 설계 그대로임 | 결정 248: S등급은 5지선다. 기획서는 오너 요청 없이 고치지 않으므로 결정사항.md와 명세서 5-1-1이 앞섬 (2026-12-01 기록) |
| MISMATCH-026 **(해결)** | [`CLAUDE.md`](CLAUDE.md) 7장 (실행 명령, "8장 표와 같아야 함", 스크립트 6개) | `sim_high.py params_high_draft_v3.json`과 `life_calc.py params_life_draft_v3.json`·v4의 결과가 수치 초안 8장 표와 같아야 한다고 적음 | 두 수치 초안의 표는 v4(고교)·v5(대학 이후) 결과로 바뀜. 스크립트는 `build_quiz_bank.py`를 더해 7개. `CLAUDE.md`는 오너 요청 없이 고치지 않음 (2026-12-01 기록). **2026-12-02 오너 요청으로 CLAUDE.md 7장을 v4·v5와 `build_quiz_bank.py` 기준으로 고침** |
| MISMATCH-027 | 기획서 5-4(대학, "대졸 월급 +10%") | 결정 123·124·148까지 반영된 설계 | 결정 255: 대졸 월급은 대학 등급별 가산(S 20%~E 5%). 기획서는 오너 요청 없이 고치지 않으므로 결정사항.md와 명세서 5-1-1이 앞섬 (2026-12-01 기록) |
| MISMATCH-028 | [`docs/START_HERE_CLAUDE.md`](docs/START_HERE_CLAUDE.md) (인수인계 문서) | 로컬 ComfyUI(SD 1.5급)로 프레임을 만들고 Unity AnimationClip·AnimatorController·Prefab으로 재생 | 결정 277(원화는 Figma AI), 결정 283·[`docs/마을_방치_화면_설계.md`](docs/마을_방치_화면_설계.md) 6·7장(동작마다 2장, `CharacterView`가 번갈아 보여 줌). 파이프라인은 시험 프레임으로만 돌렸고 게임 화면에 연결하지 않음. 어느 쪽으로 갈지는 오너가 정함 (2026-12-02 기록, [`docs/SPRITE_PIPELINE_STATUS.md`](docs/SPRITE_PIPELINE_STATUS.md) 9장) → 2026-12-04 방향 결정: 결정 295(혼합. 게임은 2장 교대·`CharacterView`, 2번 그림만 ComfyUI로 생성). 연결 작업은 아직 안 함 |
| MISMATCH-029 | 기획서·[`docs/아트_가이드.md`](docs/아트_가이드.md) 2~5장, [`docs/SPRITE_PIPELINE_STATUS.md`](docs/SPRITE_PIPELINE_STATUS.md), [`docs/START_HERE_CLAUDE.md`](docs/START_HERE_CLAUDE.md) | AI 원화(클레이 스티커, Figma AI·ComfyUI)와 동작 그림 2장 교대 | 결정 297: 부품 조립식 벡터 캐릭터(아트 가이드 7장). 이전 AI 그림·`CharacterSet`·파이프라인 파일은 지우지 않고 남겨 둠. 지울지는 오너가 정함 (2026-12-04 기록) |
| MISMATCH-030 | [`docs/저장_데이터_설계.md`](docs/저장_데이터_설계.md) 4장 | 옷장 필드 없음 | 코드 `SaveData.account.closet`(코인, 가진 옷, 입은 옷)을 더함(결정 299). 컨트롤러는 아직 메모리에만 들고 있고 세이브 파일에 쓰지 않음 (`shortcut` 주석). 저장 설계 반영과 연결은 다음 작업 (2026-12-04 기록) |
| MISMATCH-031 **(해결)** | [`CLAUDE.md`](CLAUDE.md) 7장 "한쪽을 고치면 다른 쪽도 같게 맞춘다 (제안)" | `prototype_code/`와 `Assets/_Project/Scripts/`가 같음 | 결정 297~300의 새 코드(`Characters/Wardrobe`·`Appearance`·`Closet`·`LifeCoins`·`CharacterLayers`, `DataModels/OutfitData`, `SaveData` 변경, 테스트)는 `Assets`에만 있음. 이 환경에 `dotnet`이 없어 `dotnet test`를 돌리지 못함 (2026-12-04 기록) → 2026-12-14 해결: 결정 524로 `prototype_code/`를 지워 맞출 복사본이 없음 (git 이력에는 남음) |
| MISMATCH-032 | [`docs/결정사항.md`](docs/결정사항.md) 결정 297, [`docs/아트_가이드.md`](docs/아트_가이드.md) 7-1 (2D 부품 PNG 49개), 결정 301의 몸 움직임 | 캐릭터가 2D 부품 그림 | 결정 302~304: 캐릭터는 코드로 만든 3D 모델(동물의 숲 느낌)(아트 가이드 7-6). 2D 부품 PNG·`CharacterSet`·`tools/character_parts`는 지우지 않고 남겨 둠(게임에서는 안 씀). 결정 302의 새 코드(`Figure3D*`, `FigureMeshes`, `CharacterStage`, `NthToon.shader`)는 `Assets`에만 있고 `prototype_code/`에는 없음(Unity 화면 코드라 대상 아님). 이 환경에 `dotnet`이 없어 `dotnet test`는 못 돌렸고 Unity Edit Mode 203개만 통과. 실제 기기에서는 확인하지 못함 (2026-12-05 기록) |
| MISMATCH-033 | [`docs/아트_가이드.md`](docs/아트_가이드.md) 7-5~7-7, MISMATCH-032의 3D 캐릭터 | 캐릭터·마을이 3D(또는 2D 부품) 그림 | 결정 305·306: 코드로 그린 쿼터뷰 도트 그림과 도트 화면 스킨(아트 가이드 7-8, `Scripts/UI/Pixel/`). `Figure3D*`·`CharacterStage`·`FigureMeshes`·`NthToon` 셰이더·`SceneSet`·`RoundedRect64.png`는 지우지 않고 남겼지만 게임은 안 씀. `prototype_code/`에는 도트 코드가 없음(`dotnet`이 없어 동기화·테스트 못 함). Unity Edit Mode 223개 통과, 실제 기기·한글 도트 글꼴은 확인 안 함 (2026-12-05 기록) |
| MISMATCH-034 **(해결)** | [`docs/마을_방치_화면_설계.md`](docs/마을_방치_화면_설계.md) 4장 "칸 중간에 이동", [`CLAUDE.md`](CLAUDE.md) 7장 `prototype_code/` 동기화 | 장소를 누르면 그 자리에서 이동하고 타이머를 처음부터 셈. `prototype_code/`와 `Assets`가 같음 | 결정 308: 진행 중인 칸은 바꾸지 못하고 다음 칸으로 예약. 설계 문서 4장 표를 고침. `TownLoop`(예약·`GoToBed`·`ClockMinutes`)과 새 `GameClock`, 테스트(`TownLoopTests`, `GameClockTests`)는 `Assets`에만 있음. `dotnet`이 없어 `prototype_code/`에 옮기지도 `dotnet test`를 돌리지도 못함 (2026-12-05 기록) → 2026-12-14 해결: 결정 524로 `prototype_code/`를 지워 맞출 복사본이 없음 (설계 문서 4장 표는 앞서 고침) |
| MISMATCH-035 | [`CLAUDE.md`](CLAUDE.md) 7장 `prototype_code/` 동기화, [`docs/마을_방치_화면_설계.md`](docs/마을_방치_화면_설계.md) 4장 장소 표, `data/prototype/` | 장소 5개(집·학교·놀이터·학원·회사), 선택지 배정은 계열별. 놀러가기 선택지는 없음 | 결정 310·311: 장소 6개(`Place`가 `Home, HomeStudy, School, Academy, Playground, Outing`)로 바뀌고 선택지는 `Places.Of`가 id로 배정. 놀러가기 8개(초안)는 `choices.json`이 아니라 `Life/Outings.cs`에 있음(데이터 파일·`convert_prototype.py`·`verify_prototype.py`와 따로). `dotnet`이 없어 `prototype_code/`는 옛 5개 장소·초·중 27칸(`Enroll` 포함) 그대로이고 `dotnet test`도 못 돌림 (2026-12-05 기록) → 2026-12-14: 결정 524로 `prototype_code/`를 지워 복사본 부분은 없어짐. `data/prototype/`와 다른 점은 그대로 |
| MISMATCH-036 | [`docs/게임_흐름.md`](docs/게임_흐름.md) 3-3·4장 ("다음 해로" 버튼으로 나이를 먹음) | 구현: 해마다 3칸이 끝나면 취침 뒤 자동으로 다음 해 (`PrototypeGameController`). 또 "여름방학"은 칸 이름표일 뿐 학교 버튼이 방학에도 열림 | 결정 279·308. 어느 쪽을 정답으로 하지 않고 [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) 6장 P-01·P-06에 기록 (2026-12-05) |
| MISMATCH-037 | [`docs/게임_흐름.md`](docs/게임_흐름.md) 3-2, [`docs/프로토타입_명세.md`](docs/프로토타입_명세.md), [`docs/MVP_수치초안_고교_취업.md`](docs/MVP_수치초안_고교_취업.md) 2장, `data/prototype/`, `Life/`·`UI/` 코드, 결정 11·12·36·38·44·45 | 초1~중3 27칸 + 고교 입시(능력치 조건)로 시작 | 결정 314·315: 고1 입학부터, 학교 직접 선택(조건 없음). **Unity 코드·데이터는 바꿈(Edit Mode 281개 통과). `data/prototype/`(초·중), `sim.py`·`sim_high.py`·`verify_prototype.py`, `prototype_code/`, 기획서·프로토타입 명세·게임 흐름은 안 바꿈** — 그래서 `data/prototype/`와 Unity `Data/Prototype/`가 서로 다름. 어느 쪽을 정답으로 하지 않고 [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) 6장 P-12~P-15·7-2에 기록 (2026-12-05) |
| MISMATCH-038 (코드 값은 MISMATCH-108에서 바뀜) | [`docs/MVP_수치초안_고교_취업.md`](docs/MVP_수치초안_고교_취업.md) 3장(수능 등급 컷 S 79.5 등), `tools/prototype_sim/`·`prototype_code/`, [`docs/수능_대학_입학_설계.md`](docs/수능_대학_입학_설계.md) | 초·중을 거친 능력치 기준 컷(일반 79.5·74.5·69.5·64.5·59.5, 예체능 79.8 등) | 결정 317: Unity 코드는 고1 시작(능력치 10에서 9칸) 기준 컷(일반 48.5·37.0·25.5·13.5·2.0, 예체능 33.5·29.0·24.5·20.5·16.0, 초안)을 씀. **MVP 수치 초안 3장·시뮬레이터·`prototype_code/`는 안 바꿈.** 어느 쪽을 정답으로 하지 않고 설계 문서 4-2에 기록 (2026-12-05) |
| MISMATCH-039 | [`docs/MVP_수치초안_고교_취업.md`](docs/MVP_수치초안_고교_취업.md) 8장 표, `tools/prototype_sim/sim_high.py`·`params_high_draft_v4.json`, `data/prototype_high/` | 고교 선택지에 알바(`choice_high_part_time`)가 있는 입력으로 계산한 값 | 결정 320·327: Unity 고교 선택지에서 알바를 뺌(알바는 대학생일 때만). **시뮬레이터 입력과 8장 표는 안 바꾸고 다시 계산하지 않음.** 어느 쪽을 정답으로 하지 않음 (2026-12-05) |
| MISMATCH-040 | `Assets/_Project/Data/Prototype/choices.json`의 대학 선택지 13개 `conditions.min_age`·`max_age`(19~22) | 대학 1학년이 19세 | Unity는 고1 시작(결정 314, `FirstAge` 17)이라 화면은 대학 1학년을 20세, 4학년을 23세로 표시함. 조건 값은 코드가 읽지 않음(대학 선택지는 단계 `university`로만 거름). 어느 쪽을 정답으로 하지 않음 (2026-12-05) |
| MISMATCH-041 **(해결)** | `prototype_code/`(.NET 확인용 복사본) | 대학 4년 코드(`UniversitySession`·`FamilyEventDirector`·`UniversityRules`·`SchoolLifeSession` 확장 등)가 없음 | `Assets/_Project/Scripts/`에는 있음. CLAUDE.md 7장의 "한쪽을 고치면 다른 쪽도 같게" 규칙을 이번에는 지키지 않음(수능·대학 입학 때도 같은 상태, MISMATCH-035). `dotnet test`는 옛 코드 기준 (2026-12-05). **취업 코드도 같음(결정 330, R21):** `JobSearchSession`·`JobPrepRules`·`HiringRules`·`Companies`·`QuizBank`·`QuizBankData`·`InterviewSession`·`LoanLedger` 확장·`Place.Work`와 하루 흐름(결정 329) 코드가 `Assets`에만 있고 `prototype_code/`에는 없음 (2026-12-06). **직장 뼈대 코드도 같음([`docs/구현계획_직장뼈대.md`](docs/구현계획_직장뼈대.md), 결정 333~338):** `WorkSession`·`WorkStart`·`WorkRules`, `SchoolLifeSession`의 직장 단계(`BeginWork`·`IsWorkPhase`, 단계 `"work"`), `Places`·`Outings`·`ChoiceSystem`·`TownLoop`의 직장 부분, `Assets/_Project/Data/Prototype/choices.json`의 `stage: "work"` 보기 5개가 `Assets`에만 있고 `prototype_code/`와 `data/prototype/`에는 없음 (2026-12-08, feature/work-skeleton). **직장 말풍선 코드도 같음([`docs/구현계획_직장말풍선.md`](docs/구현계획_직장말풍선.md), 결정 340~343·349~353):** `WorkEvents`·`TapRush`·`GameCalendar.DayOfYear`, `WorkSession`의 평판·상사 호감·워라밸·취미·칼퇴·사건 처리, `WorkRules`의 사건 수치, 취미 보기 3개(`choice_work_hobby_*`)가 `Assets`에만 있고 `prototype_code/`와 `data/prototype/`에는 없음 (2026-12-08, feature/work-events) **달력 개편 코드도 같음([`docs/구현계획_달력개편.md`](docs/구현계획_달력개편.md), 결정 385·387~404):** `GameCalendar`(한 해 4칸 122·62·122·59일, 한 달 = 하루, 밤)·`SlotWeight`(칸 날수 비례)·`EffectPlan.Weighed`, `TownLoop`·`SpanLoop`의 잠 상태, 대학 계절학기, 하늘·화면 어둡기(`TimeOfDay`)가 `Assets`에만 있고 `prototype_code/`는 한 해 3칸(122·62·181일)·하루 0.25초 그대로임. `dotnet test`는 옛 3칸 기준 (2026-12-09, feature/calendar-4slots). 최종 리뷰의 결정 405(대학 겨울 캠퍼스)·406(연애·이별 칸 확률 환산) 코드도 `Assets`에만 있음. **직장 후속 코드도 같음([`docs/구현계획_직장후속.md`](docs/구현계획_직장후속.md), 결정 355·356·360):** 가진 돈 `long`(`SchoolLifeSession.Money`, `UiText.Money`·`Number`·`Won`)과 고졸 직원의 기술 [공부](`choice_work_study_technical`)가 `Assets`에만 있고 `prototype_code/`와 `data/prototype/`에는 없음 (2026-12-09, feature/work-followups). `WorkSessionTests.MoneyPassesIntMaxOnBestPath`는 WU-02 Task 3(`bbda747`)에서 `SettleWithExam`·`ChooseTrack(WorkTrack.Tech)`로 바꿈. **승진 시험 코드도 같음([`docs/구현계획_승진시험.md`](docs/구현계획_승진시험.md), 결정 149·343·344·361~363·407):** `WorkTrack`·트랙별 직급·정수 승진 점수·특급승진·독기·이동 수단(`WorkRules`), `WorkSession`의 시험·트랙, `InterviewSession.PromotionExam`, 회사원 시험 묶음(`exam_office.json`)이 `Assets`에만 있고 `prototype_code/`에는 없음 (2026-12-09, feature/promotion). **개발자 특화 코드도 `prototype_code/`에 없음([`docs/구현계획_개발자특화.md`](docs/구현계획_개발자특화.md), 결정 131·138·366~369·408·409):** `WorkSession`의 기술 부채·리팩토링 보너스·스택 카드·블로그·앱·서버 증설·결과 알림(`WorkSession.Developer.cs`), `WorkRules`의 개발자 수치, `WorkFlow`의 `WorkStep.Servers`, 새 보기 3개(`choice_work_study_refactor`·`choice_work_side_job_blog`·`choice_work_side_job_app`)가 `Assets`에만 있고 `prototype_code/`와 `data/prototype/`에는 없음 (2026-12-09, feature/developer). **이직·사직·휴직 코드도 `prototype_code/`에 없음([`docs/구현계획_이직휴직.md`](docs/구현계획_이직휴직.md), 결정 345·346·401·412·413):** `SchoolLifeSession`의 휴직 예약·칸 끝 알림·`EndWork`, `WorkSession`의 번아웃 연속·휴직 까닭·회사 근속·이직·사직·재입사(`WorkSession.Career.cs`), `JobSearchSession`의 이직 시즌·재취업(`OpenTransfer`·`Rejoin`), `WorkFlow`의 `WorkStep.TransferOffer`·`Rejoin`이 `Assets`에만 있고 `prototype_code/`에는 없음 (2026-12-09, feature/job-change). **주말 출근 코드도 `prototype_code/`에 없음([`docs/구현계획_주말출근.md`](docs/구현계획_주말출근.md), 결정 133·347·358·376·419~421):** `Core`의 `IClock`·`SystemClock`, `WorkRules`의 `WeekendItem`·주말 수치·`IsWeekend`·`Cost`, `WorkSession.Weekend.cs`(`WorkWeekend`·`Exchange`·`WeekendBlockOn`), `WorkPresenter`의 `Weekend`와 `Company`의 [주말 출근] 버튼, `UiText`의 요일·주말 문구, `WorkFlow.OnLeave`가 `Assets`에만 있고 `prototype_code/`에는 없음 (2026-12-10, feature/weekend-work). **돈 메뉴 코드도 `prototype_code/`에 없음([`docs/구현계획_돈메뉴.md`](docs/구현계획_돈메뉴.md), 결정 140·141·143·153·354·370~372·422):** `FinanceSession`·`FinanceRules`·`StockMarket`·`SavingsAccount`·`YouthSaving`·`LotteryBox`, `WorkEvents`의 `StockRumor`·`Schedule`·`Cancel`, `MoneyPresenter`·`MoneyMenuView`, HUD 돈 칩 `HudBar.SetMoneyButton`, 컨트롤러 `PrototypeGameController.Money.cs`가 `Assets`에만 있고 `prototype_code/`에는 없음 (2026-12-10, feature/money-menu). **어른 메뉴 코드도 `prototype_code/`에 없음([`docs/구현계획_어른메뉴.md`](docs/구현계획_어른메뉴.md), 결정 299·300·352·359·377·378):** `GameSaveStore`(`Scripts/Save`)·`UnitySaveSerializer`, `SettingKey`·`SettingsRules`, `SettingsData.missed_overtime_accept`, `MenuPresenter`·`UiText.SettingLabel`, 컨트롤러 `PrototypeGameController.Menu.cs`가 `Assets`에만 있고 `prototype_code/`에는 없음 (2026-12-10, feature/adult-menu). **출석·업적 코드도 `prototype_code/`에 없음([`docs/구현계획_출석업적.md`](docs/구현계획_출석업적.md), 결정 6·32·358·379~381·427):** `Attendance`·`AchievementTable`·`AchievementBook`·`AchievementJudge`(`Scripts/Characters`), `AccountData`의 출석·업적·칭호 필드, `WorkSession`의 업적 횟수, `AchievementPresenter`·`AchievementView`·`HudBar.SetTitle`, 컨트롤러 `PrototypeGameController.Achievements.cs`가 `Assets`에만 있고 `prototype_code/`에는 없음 (2026-12-10, feature/attendance). **주거 코드도 `prototype_code/`에 없음([`docs/구현계획_주거.md`](docs/구현계획_주거.md), 결정 455~464):** `HousingRules`·`CreditGrade`·`HousingLedger`, `FinanceSession`의 `Housing`·`MoveHome`·`StudentLoanSettled`, `SchoolLifeSession.SetRecoveryBonus`, `HousingSection`·`HousingSaveData`, `MoneyPresenter.House.cs`, 컨트롤러 `PrototypeGameController.Housing.cs`가 `Assets`에만 있고 `prototype_code/`에는 없음 (2026-12-11, feature/housing-a). **주거 묶음 B 코드도 같음:** `HomeLoan`·`HouseMarket`·`FinanceSession.House.cs`(`PreviewPurchase`·`BuyHouse`·`PreviewSale`·`SellHouse`·`HouseSale.CanSell`)·`HousingLedger.Save.cs`, `WorkEventPresenter.BuyCard`·`SellCard`, `OfflinePresenter.LoanLine`·`SubsidyLine`이 `Assets`에만 있음 (2026-12-12, feature/housing-b). **가족 코드도 `prototype_code/`에 없음([`docs/구현계획_가족.md`](docs/구현계획_가족.md), 결정 436·446·469~477):** `FamilyRules`·`FamilyLedger`, `FinanceSession.Family.cs`(`RollFamilySlot`·`Marry`·`HoneymoonMove`·`YearEndHobby`·`ApplyRestBonus`), `HousingLedger.SpouseDeposit`, `WorkSession.HobbyCostCut`·`OfficeBreakup`, `FamilySaveData`·`FamilySection`, `FamilyPresenter`, 컨트롤러 `PrototypeGameController.Family.cs`, 테스트 `ConstantRandom`이 `Assets`에만 있고 `prototype_code/`에는 없음 (2026-12-12, feature/family-a). **가족 묶음 B 코드도 같음(결정 472·480~485):** `Child`·`ChildNames`·`ParentalLeave`·`FamilyLedger.Children.cs`, `FinanceSession.Family.cs`의 출산·`PassChildSlot`과 월급날 부모급여, `HomeLoan`·`HousingLedger`의 신생아 특례 금리 자르기, `WorkSession.Parental.cs`(`StartParentalLeave`·`CheckParentingMatches`), `SchoolLifeSession`의 육아 칸 예약, `TownLoop`의 `SlotKind.Parenting`, `WorkEvents.PassDay(parenting)`, `FamilyPresenter`의 아기 소식·이름·휴직 카드, `UiText.ChildAgeText`·`GrandchildText`가 `Assets`에만 있고 `prototype_code/`에는 없음 (2026-12-12, feature/family-b) **2026-12-13:** WU-13·14 묶음 A(엔딩·은퇴·노후, feature/ending-a, `14982a0`~`e2c3833`)의 코드와 테스트도 `prototype_code/`에 옮기지 않았어요 ([`docs/구현계획_엔딩대물림.md`](docs/구현계획_엔딩대물림.md) Global Constraints). `dotnet test`는 이번에 돌리지 않았어요 **2026-12-14:** 묶음 B(정산·유산·다음 인생, feature/ending-b, `3955337`~`94befb7`)의 코드와 테스트도 `prototype_code/`에 옮기지 않았어요. `dotnet test`는 이번에도 돌리지 않았어요 → 2026-12-14 해결: 결정 524로 `prototype_code/`를 지워 맞출 복사본과 `dotnet test`가 없어짐 (git 이력에는 남음) |
| MISMATCH-042 | [`docs/MVP_수치초안_고교_취업.md`](docs/MVP_수치초안_고교_취업.md) 6장 합격률 식, `tools/prototype_sim/sim_high.py`·`params_high_draft_v4.json` | 합격률 항목이 기본·대학·우대·능력치·경력·자격증·코딩 테스트·전공 일치뿐임 | 결정 330: Unity `HiringRules`에는 **면접 스터디·정장·진로별 연습(회사원은 연습 레벨 × 1%p)** 항목이 더 있음(취업_설계 4-2·4-9의 제안값, 근거 자료 없음, TBD-005·009). 시뮬레이터와 고교 초안 6장은 안 바꿈. 어느 쪽을 정답으로 하지 않음. 이 항목 없이 비교하는 테스트(`interview_cases` 9줄)는 따로 있음 (2026-12-06) |
| MISMATCH-043 | `tools/prototype_sim/sim_high.py`, [`docs/구현계획_취업.md`](docs/구현계획_취업.md) R14("계산 순서도 `sim_high.py`와 같게") | 면접 답 보정을 **자르지 않은** 값에 더한 뒤 합격률을 한 번만 1~95로 자름 | 결정 330: Unity `HiringRules.FinalRate`는 표시 합격률을 **먼저 1~95로 자른 뒤** 답 보정을 더함(화면에 보인 값에서 ±로 이어지게). 양 끝값에서만 다름(예: S·A급 대학 졸업생이 E급 회사에서 오답이 있을 때 sim 95% / Unity 87%, 전문대가 S급 회사에서 오답이 있을 때 sim 10% / Unity 20%). **오너 판단 필요(취업_설계 TBD-011).** 바꾸려면 `HiringRules.FinalRate` 한 줄 (2026-12-06) |
| MISMATCH-044 | [`docs/화면_명세.md`](docs/화면_명세.md) 2장 "소속 줄", 11-3 수용 기준 (결정 270~274) | 고교·대학 화면에 소속 줄이 있고, 수능 화면에 다니는 고등학교와 계열이 보임 | Unity 빌드: 고교·대학 화면에 소속 줄이 없고, 수능 결과에는 계열("○○ 준비")만 보임. 에디터 Play Mode에서 확인 ([`보고서`](production/qa/playtests/reports/individual/playtest-2026-12-07-tester-004.md) T004-BUG-08, 2026-12-07) |
| MISMATCH-045 | [`docs/화면_명세.md`](docs/화면_명세.md) 11-13 SCR-36 | 회사 카드 6장에 등급을 보임 | Unity `CompanyPickView`는 등급을 오브젝트 이름으로만 쓰고 화면에 안 보임 (T004-BUG-09, 2026-12-07) |
| MISMATCH-046 | [`docs/화면_명세.md`](docs/화면_명세.md) 11-3 수용 기준 | 재수는 "인생 초안 2-2의 횟수 한도"를 넘으면 보기가 사라짐 | [`docs/수능_대학_입학_설계.md`](docs/수능_대학_입학_설계.md) 4-5: "횟수 제한은 두지 않되". Unity는 재수 1번 뒤에도 [재수] 버튼이 있음(2번 이상은 눌러 보지 않음). (2026-12-07) → **해결** (2026-12-27): 코드를 인생 초안 2-2에 맞춰 최대 2번, 1칸 학원비 100만 원으로 했어요 (결정 728·729). 화면 확인은 남았어요 |
| MISMATCH-047 | [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) SB-00~SB-06 | SB-02의 07~19시 시계·취침, SB-00의 시작 돈 0원, SB-04~06의 📄(문서에만 있음) 표시 | Unity 빌드: 날짜가 흐름(결정 329), 시작 돈이 형편별 100만~400만 원, 수능·대학·병역·취업 구현됨(결정 317·327·330) (2026-12-07) |
| MISMATCH-048 | [`docs/화면_명세.md`](docs/화면_명세.md) 11-2 SCR-11 홈 (결정 169, 결정 236·245의 1년 게이지) | 직장은 수치 홈 + 아래 메뉴 5개 + 1년 게이지와 "다음 해로" | 결정 332와 [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) SB-07: 마을 방치 화면을 이어 가고 해는 자동으로 넘어감(결정 329). 오프라인 8시간 규칙(결정 245)도 1년 게이지를 전제로 해 다시 정해야 함. 화면 명세 11장은 아직 고치지 않음 (2026-12-07) |
| MISMATCH-049 | [`docs/직장_뼈대_설계.md`](docs/직장_뼈대_설계.md) 3-2 [공부] "진로 능력치 +2 (개발자 코딩, 회사원 언어)" | 직장 [공부]가 진로 능력치를 올림 | Unity: 고졸 직원의 진로 능력치는 `JobPrepRules.CareerAbility` 기준 기술(Technical)인데, 직장 [공부] 보기(`choice_work_study_coding`·`choice_work_study_language`)는 코딩·언어만 올림. 실적은 해마다 진로 능력치에서 시작하므로 고졸은 [공부]로 실적이 오르지 않음. 고졸 [공부]를 기술로 할지 오너 결정 필요 (2026-12-08, feature/work-skeleton). **2026-12-08 결정 356: 고졸이면 [공부]가 기술을 올림. 코드 반영함 ([`구현계획_직장후속.md`](docs/구현계획_직장후속.md), 2026-12-09, feature/work-followups)** |
| MISMATCH-050 | [`docs/직장_뼈대_설계.md`](docs/직장_뼈대_설계.md) 3-3·3-7 (월급·성과급·퇴직금), 돈 자료형 `int`(원) | 돈이 정년까지 그대로 쌓임 | Unity: 돈이 `int`(원)라서 최고 경로(S급 개발자, CTO까지 승진, 계산은 `WorkSessionTests.MoneyNeverOverflowsOnBestPath`)의 정년 합계 약 24.9억 원이 `int` 최댓값(약 21.47억 원)을 넘음. `WorkSession`이 월급·성과급·퇴직금을 더할 때 `int` 최댓값에서 멈추게 막아 둠(음수로 돌지 않음, 그 위로는 2,147,483,647원에서 멈춤). 돈 자료형을 `long`으로 바꿀지 오너 결정 필요 (2026-12-08, feature/work-skeleton). **2026-12-08 결정 355: `long`으로 바꿈. 코드 반영함 ([`구현계획_직장후속.md`](docs/구현계획_직장후속.md), 2026-12-09, feature/work-followups)** |
| MISMATCH-051 | `tools/prototype_sim/sim.py`, `tools/data_export/verify_prototype.py`, `data/prototype/`(초·중 규칙: `prototype_rules.json`의 `slots_per_year: 3`), [`docs/프로토타입_수치초안.md`](docs/프로토타입_수치초안.md) 8장 | 한 해 칸 3개, 칸마다 같은 값. 초1~중3 27칸 | Unity(결정 314로 초·중은 게임에서 안 씀, 결정 387로 한 해 4칸, 결정 390으로 칸 날수 비례). 결정 395로 `sim.py`는 3칸으로 두고 고교~취업 `sim_high.py`만 [`params_high_draft_v5.json`](tools/prototype_sim/params_high_draft_v5.json)(한 해 4칸, `slot_days`)을 더함. `verify_prototype.py`·`data/prototype/`는 `sim_high.py`가 가져다 쓰는 초·중 규칙이라 같이 3칸. v5 결과는 [`docs/MVP_수치초안_고교_취업.md`](docs/MVP_수치초안_고교_취업.md) 8장 (2026-12-09) |
| MISMATCH-052 | [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) SB 표 "입사~정년 약 40~50분"과 7-3 "고교 3년 약 2분", 결정 46(한 판 길이 목표) | 직장 구간 약 40~50분 | 결정 722의 1배속 한 해 300초(쉬는 시간 3초 4번을 더하면 약 312초)로 계산하면 직장 36년(24~60세)이 약 3시간(쉬는 시간 포함 약 3시간 7분), 고교 3년이 약 15분(약 15분 36초). **재 보지 않았고 확인 필요.** 목표 40~50분과 더 멀어졌고, 길면 한 해 길이(결정 385·722)나 배속을 오너가 다시 정함 (2026-12-09, 2026-12-26 다시 계산) |
| MISMATCH-053 | [`docs/콘텐츠_목록.md`](docs/콘텐츠_목록.md) 3-1 승진 시험 형식 "시간 1문항 20초 (제안)" | 승진 시험 문항마다 20초 제한 | 결정 344: 승진 시험 시간 제한 없음(코딩 테스트·면접과 같음). 구현([`docs/구현계획_승진시험.md`](docs/구현계획_승진시험.md))도 시간 제한 없이 만듦. 콘텐츠 목록은 고치지 않고 기록만 함 (2026-12-09) |
| MISMATCH-054 | [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) SB-07-4 사직 팝업 경고, 같은 문서 정년퇴직 엔딩 줄(기획서 7장) | 사직 팝업에 "⚠ '정년퇴직' 엔딩은 한 회사에서 60세까지 다녀야 받아요", 버튼 [이직 알아보기] [그만두기] [남기] | 결정 345: 60세 때 다니는 회사에 10년 이상이면 정년퇴직으로 인정(10년은 제안값). 구현([`docs/구현계획_이직휴직.md`](docs/구현계획_이직휴직.md) Task 5)의 사직 확인 카드는 "정년퇴직은 60세 때 다니는 회사에 10년 이상이어야 해요"이고 버튼은 [그만두기] [남기] 두 개(이직은 회사 카드의 [이직 알아보기]). 어느 쪽이 맞는지 정하지 않고 기록만 함 (2026-12-09, feature/job-change) |
| MISMATCH-055 | [`docs/MVP_수치초안_인생전체.md`](docs/MVP_수치초안_인생전체.md) 3-5 "현실 토·일(서버 시간)에만 열림", [`docs/인생방치_개발명세서.md`](docs/인생방치_개발명세서.md) 5-1-1 "주말 출근(현실 주말에만, 요일은 서버 시간으로 판정)", [`docs/저장_데이터_설계.md`](docs/저장_데이터_설계.md) 4장(시간은 모두 서버 시간), [`docs/화면_명세.md`](docs/화면_명세.md) 11-9 수용 기준 "주말 출근은 서버 날짜가 토·일일 때만 열린다" | 토·일 판정을 서버 시간으로 함 | 결정 347·358: 토·일 판정은 기기 날짜이고 서버 날짜는 로드맵 2단계에서 바꿈. Unity는 `SystemClock`(`DateTime.Now`)으로 판정해서 기기 시계를 바꾸면 주말 출근을 언제든 할 수 있음. 하루 한 번은 출근한 날짜를 모두 기억해서 막음(결정 420). 어느 쪽이 맞는지 정하지 않고 기록만 함 (2026-12-10, feature/weekend-work) |
| MISMATCH-056 | [`docs/MVP_수치초안_인생전체.md`](docs/MVP_수치초안_인생전체.md) 3-5 표 "커피 1개 체력 +5 (그날만)", 기획서 13-1 "체력 일시 회복" | "그날만"이 그날 하루만 유지되는 버프일 수 있음 | Unity는 "그날만"을 바로 +5 회복으로 읽어 시간이 지나면 사라지는 버프를 만들지 않음 ([`docs/구현계획_주말출근.md`](docs/구현계획_주말출근.md) W5, 제안). 어느 쪽이 맞는지 `확인 필요`, 기록만 함 (2026-12-10, feature/weekend-work) |
| MISMATCH-057 | [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) SB-07-6 "[팀]은 팀·부서·장비, 현실 토·일에는 [주말 출근] 버튼이 더 보여요" (같은 문서 직장 화면 설명)와 같은 절 표 "주말 출근 | 현실 토·일에만" | [주말 출근] 버튼이 [팀] 안에 있고 실제 토·일에만 보임 | 결정 375·419: 회사 상태 카드 안 [주말 출근] 버튼이 매일 보이고 토·일에는 이름이 "주말 출근!"으로 바뀜(평일에는 눌러도 주말 카드의 [출근하기]가 꺼지고 까닭을 보여 줌). [팀] 메뉴는 만들지 않음(결정 347). 어느 쪽이 맞는지 정하지 않고 기록만 함 (2026-12-10, feature/weekend-work 최종 리뷰) |
| MISMATCH-058 | [`docs/MVP_수치초안_인생전체.md`](docs/MVP_수치초안_인생전체.md) 5장 표의 "주가 평균 흐름" 행 "연 평균 +6% (8장 '주식 전부' 계산에 씀)" | 주가가 해마다 평균 +6% | 같은 5장의 "주가 변동" 행 "해마다 기업별 −30%~+40% 사이 무작위 + 업종 뉴스 ±10%"를 균등 분포로 읽으면 기업 평균은 +5%(업종 뉴스 ±10%는 평균 0)이고, [`docs/구현계획_돈메뉴.md`](docs/구현계획_돈메뉴.md) M8·Q3도 −30~+40% 균등(평균 +5%)으로 만듦(`StockMarket`, 폭락 −35%·회복 +20% 제외). 어느 쪽이 맞는지 정하지 않고 기록만 함. 8장 "주식 전부" 계산에 +6%를 쓴다고 적혀 있어(계산은 다시 보지 않음) 코드 값과 약 1%p 달라요 (2026-12-10, feature/money-menu) |
| MISMATCH-059 | [`docs/콘텐츠_목록.md`](docs/콘텐츠_목록.md) 5장 HINT-01 "전문가들은 내년 IT 업종을 밝게 보고 있어요", 같은 문서가 기획서 9-2의 정보 아이템으로 둠 | 신문 힌트는 내년 업종 흐름을 알려 줌 | [`docs/구현계획_돈메뉴.md`](docs/구현계획_돈메뉴.md) M12·결정 424: 힌트는 올해(그 해 시장 계획) 업종 뉴스의 부호를 60%로 맞게 알려 주고, 신문값을 낸 해(올해)에 보여 줌. 글자는 "내년"을 그대로 씀. 폭락 해에는 업종 뉴스를 쓰지 않는데도 힌트 한 줄은 그대로 나옴(항상 맞지는 않아요 문구에 기대). 어느 쪽이 맞는지 정하지 않고 기록만 함 (2026-12-10, feature/money-menu 최종 리뷰) |
| MISMATCH-060 | [`docs/저장_데이터_설계.md`](docs/저장_데이터_설계.md) 7장 "JsonUtility가 JSON에 없는 필드를 어떻게 다루는지는 확인 필요예요" (같은 항목: [`docs/개발_가이드.md`](docs/개발_가이드.md) 4-7 "없는 키", [`docs/기술설계_로드맵1단계.md`](docs/기술설계_로드맵1단계.md) 5장) | 확인 필요 | Unity 6000.6.11f1에서 `UnitySaveSerializerTests.MissingFieldsDefault`가 통과함: JSON에 `missed_overtime_accept`·`closet`이 없으면 필드가 기본값(false·코인 0·빈 목록·빈 글자)으로 채워짐 ([`docs/구현계획_어른메뉴.md`](docs/구현계획_어른메뉴.md) Task 1). 그래서 새 필드를 더해도 세이브 형식 번호를 올리지 않음. 저장_데이터_설계.md의 "확인 필요" 글자는 이 작업의 범위 밖이라 고치지 않고, 어느 쪽을 정답으로 하지 않고 기록만 함. 다른 필드 모양(중첩 목록·사전 등)은 이 테스트가 보지 않음 (2026-12-10, feature/adult-menu) |
| MISMATCH-061 | [`docs/구현계획_직장말풍선.md`](docs/구현계획_직장말풍선.md) E3 "놓쳤을 때의 기본 대답은 … 저장은 하지 않아요 (설정 화면은 WU-18)", [`docs/저장_데이터_설계.md`](docs/저장_데이터_설계.md) 4-2 `settings` "소리, 진동, 알림" (같은 문서 7장 표 "`save.json` 체크섬이 맞지 않거나 읽기 실패 → `save.bak`을 읽어요") | 놓친 야근 기본 대답은 저장하지 않음, 설정은 소리·진동·알림 셋, 읽기 실패도 백업으로 넘어감 | 코드는 놓친 야근 기본 대답을 `account.settings.missed_overtime_accept`에 저장함 (WU-18 M6, [`docs/구현계획_어른메뉴.md`](docs/구현계획_어른메뉴.md)). 또 세이브 파일을 읽는 일 자체가 실패하면(잠김·권한 등) 깨진 것으로 보지 않고 `.bad`로 치우지도, `save.bak`으로 넘어가지도 않으며 그 실행에서는 저장하지 않음 (`SaveLoadStatus.Unreadable`, 결정 425). 체크섬·내용이 틀린 경우만 7장 표대로 백업을 읽음. 두 문서는 이 작업의 범위 밖이라 고치지 않고, 어느 쪽을 정답으로 하지 않고 기록만 함 (2026-12-10, feature/adult-menu 최종 리뷰) |
| MISMATCH-062 | [`docs/구현항목_뼈대이후.md`](docs/구현항목_뼈대이후.md) 3-5 WU-17 표 "업적 18개(ACH-01~18)와 칭호 4개" | 칭호는 4개 | [`docs/콘텐츠_목록.md`](docs/콘텐츠_목록.md) 4장 표에서 칭호가 "예"인 업적은 6개(ACH-01·02·03·04·14·17)이고, [`docs/구현계획_출석업적.md`](docs/구현계획_출석업적.md) A4와 코드(`AchievementTable`)도 6개. 4개인 까닭은 문서에 없음. 어느 쪽이 맞는지 정하지 않고 기록만 함 (2026-12-10, feature/attendance) |
| MISMATCH-063 | [`docs/콘텐츠_목록.md`](docs/콘텐츠_목록.md) 4장 ACH-04 "연차 장인: 한 해 연차 15일 모두 사용"(환생석 3·칭호), [`docs/MVP_수치초안_인생전체.md`](docs/MVP_수치초안_인생전체.md) 3-5 연차 15일 | 연차를 쓰는 기능이 있어 업적이 켜짐 | [`docs/구현항목_뼈대이후.md`](docs/구현항목_뼈대이후.md)에 연차 사용을 만드는 작업 단위(WU)가 없어서 ACH-04는 화면에 "준비 중"으로만 있고 판정이 없음 (`AchievementTable`의 `TurnedOnBy` "확인 필요"). 켜는 WU를 정할지 오너에게 물을 거리 (`확인 필요`, 2026-12-10, feature/attendance) → 2026-12-14 결정 520: ACH-04는 "준비 중"으로 두고 연차 일수 규칙은 나중에 정함 → **해결** (2026-12-27, 결정 750): 한 번에 3일, 한 해 5번으로 만들고 업적을 켰어요 |
| MISMATCH-064 | `ScreenFitTests`의 기준(가장 작은 360×640 화면에 가장 긴 내용을 넣어도 넘치지 않아야 함), [`docs/구현계획_달력개편.md`](docs/구현계획_달력개편.md) HUD 시간 줄 글자 | 가장 긴 시간 글자와 가장 큰 돈이 360폭 칩 줄에 들어감 | 칭호 없이도 학교·취준에서 칩 줄이 넘침(기존 한계, 이번 작업이 만든 것이 아님): 예 "27세 · 취업 준비 1년차 · 여름방학"과 돈 ₩ 4,000,000, "23세 · 대학 1학년 · 여름방학"과 ₩ 999억 9,999만. 구현계획_출석업적 Task 5에서 찾음. 고치지 않았고 `ScreenFitTests.LongestTitleOnTimeLine`도 이 조합은 뺌 (`확인 필요`, 2026-12-10, feature/attendance) |
| MISMATCH-065 | [`docs/결정사항.md`](docs/결정사항.md) 결정 381 "마을 시간 줄 앞에 보임", [`docs/구현계획_출석업적.md`](docs/구현계획_출석업적.md) A14·목표·Task 6 Step 4의 "시간 칩 앞"(A14와 Task 5는 0.2.2에서 결정 427로 고침) | 단 칭호가 HUD 시간 칩 앞에 붙음 | 결정 427: 단 칭호는 칩 줄 바로 아래 칭호 줄에 보임(시간 칩 앞은 가장 작은 글자에서도 칩 줄이 넘침). 구현은 427대로 만듦. 결정 381 글자와 계획의 남은 "시간 칩 앞" 글자(목표, Task 6 Step 4)는 이번 작업 범위 밖이라 고치지 않고 기록만 함. 화면 명세 11-8에는 칭호 자리 글자가 없음. 어느 쪽을 정답으로 하지 않음 (2026-12-10, feature/attendance) |
| MISMATCH-066 | [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) P-21 "열림 (TBD-013)", 같은 문서 TBD-013 "Open", [`docs/직장_뼈대_설계.md`](docs/직장_뼈대_설계.md) 2장 "지금 컨트롤러도 판 중간 저장을 하지 않음" | 앱을 꺼 둔 동안의 규칙이 없고 판 중간 저장도 없음 | 결정 357(꺼 둔 동안 8시간까지 진행)과 382~384(모든 단계·날마다 저장, 꺼 둔 진행은 따로)로 정해졌고, 판 저장·이어 하기는 [`docs/구현계획_저장.md`](docs/구현계획_저장.md) Task 1~5b로 구현함(feature/life-save, 2026-12-10). 꺼 둔 동안 진행은 아직 구현 전([`docs/구현계획_오프라인.md`](docs/구현계획_오프라인.md)). 스토리보드·직장 뼈대 설계 글자는 이번 작업 범위 밖이라 고치지 않고 기록만 함. P-21·TBD-013은 결정 432로 WU-20 ②(오프라인)가 끝난 뒤 닫음 |
| MISMATCH-067 **(해결)** | [`CLAUDE.md`](CLAUDE.md) 7장 `prototype_code/` 동기화 (MISMATCH-041에 이어서) | `prototype_code/Scripts/DataModels/SaveData.cs`와 `Assets/_Project/Scripts/DataModels/SaveData.cs`가 같음 | 판 저장(결정 357·382·383·428·429)으로 `Assets` 쪽 `SaveData.cs`에 판 칸(`LifeData`의 `in_progress`·학교·입시·대학·취준·직장·사건·돈·마을·기간·흐름 칸 등)과 `LifeSaveData*.cs`가 더해졌고 `prototype_code/`는 그대로임 ([`docs/구현계획_저장.md`](docs/구현계획_저장.md) Global Constraints). 2026-12-10 이 맥에 .NET SDK가 없어 `dotnet test`를 돌리지 못함 (`확인 필요`) → 2026-12-14 해결: 결정 524로 `prototype_code/`를 지워 맞출 `SaveData.cs` 복사본이 없어짐 |
| MISMATCH-068 **(해결)** | [`docs/구현계획_어른메뉴.md`](docs/구현계획_어른메뉴.md) 메뉴 카드 버튼 목록, [`docs/화면_명세.md`](docs/화면_명세.md) 메뉴 화면 | 메뉴 카드에 [이 판 포기하기]가 없음 | 결정 433(판이 진행 중일 때 메뉴에 [이 판 포기하기], 확인 카드)과 444(마을 메뉴에만 둠)로 메뉴에 버튼이 더해짐(`e896048`, PR #26). 두 문서는 고치지 않음 (오너가 요청하면 고침, [`docs/구현항목_뼈대이후.md`](docs/구현항목_뼈대이후.md) 8-4) → 2026-12-11 해결: 어른 메뉴 계획에 M12(0.3.2), 화면 명세 11-9에 한 줄(0.12.1)을 더함 |
| MISMATCH-069 | [`docs/구현계획_오프라인.md`](docs/구현계획_오프라인.md) Task 4 Step 2 "멈춘 곳은 `ShowResumePoint`(+ 가족 팝업이면 그것) → `Worth`면 요약" | 멈춘 곳 화면(가족 팝업)을 먼저 띄우고 그다음에 요약 | 구현은 요약 팝업을 먼저 띄우고, 요약을 닫을 때 멈춘 곳 화면을 띄움(`265d3c6`). 요약이 가족·휴학 안내 팝업과 같은 `FamilyEventPopup`을 써서 한 번에 하나만 뜨기 때문. 계획 변경 이력 0.2.0에 같은 내용이 적혀 있음. 어느 쪽이 맞는지 정하지 않고 기록만 함 |
| MISMATCH-070 | [`docs/구현계획_오프라인.md`](docs/구현계획_오프라인.md) O5 "연말 결산 카드와 직장 멈춤 카드, 선택 칸, 입원 칸, 입시·대학·취업 단계 화면, 가족 사건 팝업, 기간이 끝난 뒤 화면" | 꺼 둔 진행이 멈추는 곳은 이 목록뿐 | 구현은 꺼 둔 동안 끝난 선택·입원 칸의 결과 화면 앞에서도 멈춤(`265d3c6`). 멈추지 않으면 결과 화면을 건너뛰어 그 칸의 제목·분류가 다음 칸에 새어 들어가기 때문. 계획 변경 이력 0.2.0에 "O5에 없음, 제안"으로 적혀 있음. 어느 쪽이 맞는지 정하지 않고 기록만 함 |
| MISMATCH-071 | [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) 어른 시기 설계 기준(SB-07~SB-11 공통) "사건을 알리는 세 단계"의 멈춤 팝업 차례 줄 (240행, ➕ 제안) | "멈춤 팝업이 겹치면 칸마다 하나씩, 입원 → 가족 → 직장 → 돈 순서" | 구현은 가족(칸 끝) → 직장·대학 단계 화면(칸 사이) → 입원(새 칸 시작) → 돈(칸 진행 중) 차례임. 입원(휴직) 안내가 다음 칸을 시작할 때 뜨고, 연말 결산은 앞 해의 마무리라 먼저 오기 때문 ([`docs/구현계획_알림대기열.md`](docs/구현계획_알림대기열.md) "이미 있는 것 / 남은 것" 표, 결정 451). 차례를 `JobFlowTests.YearEndBeforeLeavePopup`·`MoneyFlowTests.NewsWaitsForLeavePopup`이 박아 둠(feature/alert-queue, 2026-12-11). 스토리보드는 고치지 않음. 어느 쪽이 맞는지 정하지 않고 기록만 함 |
| MISMATCH-072 | [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) 같은 줄(240행) "칸마다 하나씩" | 멈춤 팝업은 칸마다 하나씩 보임 | 구현은 한 번에 하나씩 뜨되 앞 팝업을 닫으면 다음 팝업이 곧바로 이어 뜸. 같은 칸 사이에 결산 → 단톡방 → 이직 제안, 돈 소식 카드 줄이 이어지고 다음 칸으로 미루지 않음 (결정 452). 직장 단계 가족 팝업(청혼·출산)이 생기면 차례는 WU-10·11 계획에서 정함. 어느 쪽이 맞는지 정하지 않고 기록만 함 |
| MISMATCH-073 | [`docs/구현항목_뼈대이후.md`](docs/구현항목_뼈대이후.md) D-25와 결정 349 "결산 카드가 뜨면 남은 시간도 멈췄다가 다음 해에 이어짐" | 떠 있던 말풍선 사건은 다음 해에 이어짐 | 구현은 연말 결산 때 주식 소문 말풍선만 버림: `PrototypeGameController.Money.cs`의 `BeforeWorkSettle`이 `Cancel(StockRumor)`로 떠 있던 소문까지 취소함. 소문이 그 해 시장 계획에 딸려 있어서이고, 돈 메뉴 계획 변경 이력 0.1.4의 "못 뜬 주식 소문은 해가 바뀔 때 `WorkEvents.Cancel`로 버림(Task 6, 제안, SDD 판단)"을 따름 ([`docs/구현계획_돈메뉴.md`](docs/구현계획_돈메뉴.md)). 결정 454는 이 지금 코드를 그대로 두기로 한 것이라 WU-19에서 코드를 더하지 않았고, 기존 `MoneyFlowTests.YearEndDropsOldRumorAndSchedulesTheNewOne`이 그 동작을 박아 둠. 다른 사건은 `PlanYear`로 다음 해에 이어짐. 어느 쪽이 맞는지 정하지 않고 기록만 함 |
| MISMATCH-074 | [`docs/저장_데이터_설계.md`](docs/저장_데이터_설계.md) 4-3의 `loans[]`(종류 학자금·주택, 남은 원금, 금리, 월 상환액) | 대출은 한 목록 `loans[]`에 종류를 나눠 담음 | 계획은 주택·전세 대출을 `housing.home_loan` 안에 둠([`docs/구현계획_주거.md`](docs/구현계획_주거.md) H11): 학자금 `loans`가 이미 한 칸이라 형식을 바꾸지 않으려는 것. 구현(묶음 B, Task 8)은 둘 다 아니고 `HousingSaveData`의 평평한 칸에 담음: 대출은 `has_loan`·`loan_balance`·`loan_rate`·`loan_months_left`·`loan_monthly`·`loan_interest_only`, 집은 `house_price`·`bought_price`, 쪽지 등급은 `note_grades`(중첩 `home_loan` 객체 없음, 형식 번호는 그대로, 예전 세이브는 대출 없음·처음 집값으로 되살림). 설계 문서는 고치지 않음. 어느 쪽이 맞는지 정하지 않고 기록만 함 (feature/housing-a 2026-12-11, 구현 위치 갱신 feature/housing-b 2026-12-12) |
| MISMATCH-075 | [`docs/구현계획_주거.md`](docs/구현계획_주거.md) Task 3 `SetRecoveryBonus` "늘어나는 몫만 × (100 + percent) / 100(정수 나눗셈 버림)"과 결정 456 | 칸마다 늘어나는 몫에 그 퍼센트를 곱해 버림 | 구현은 덤을 한 해 4칸에 날수 비례로 나눠 줌(`HousingRules.RecoveryExtra`, 한 해 합 = 3 × 늘어난 몫 × 퍼센트 ÷ 100을 버린 값, 122·62·122·59일). 칸마다 버리면 늘어난 몫이 작을 때(체력 15의 5%는 0.75, 건강 3) 오피스텔 +5%가 0이 되어 결정 456의 퍼센트가 안 보이기 때문(커밋 `6227721`, 컨트롤러 판정). 계획 글자는 단순한 쪽, 코드는 결정의 퍼센트를 지키는 쪽이고 값은 초안임. 어느 쪽이 맞는지 정하지 않고 기록만 함 (feature/housing-a, 2026-12-11). 2026-12-12 오너가 코드 쪽(한 해 4칸에 나눠 주기)을 그대로 두기로 정함 → 결정 467 |
| MISMATCH-076 | [`docs/구현계획_가족.md`](docs/구현계획_가족.md) F14·Task 1·2의 시그니처 `RollSlot()`·`RollProposal(int age)`·`Marry(Career)`와 Task 5 Interfaces의 `ShowProposalCardIfDue()` | 가족 장부가 무작위를 들고 있고, 청혼 카드를 띄우는 함수 하나 | 구현은 무작위를 호출마다 넘김(`RollSlot(IRandom, bool atWork)`·`RollProposal(int, IRandom)`·`Marry(Career, IRandom)`, 기존 `RecordExam(score, random)`과 같은 방식). 컨트롤러는 `_familyRandom`을 따로 두고 테스트 판은 아무 일 없는 `ConstantRandom(0.99)`로 시작해서 기존 직장 흐름 테스트가 흔들리지 않음. 카드 띄우기는 `ShowFamilyCardIfDue()` 하나로 합침(연애 → 청혼 → 결혼 차례, 다른 팝업이 떠 있으면 기다림). 어느 쪽이 맞는지 정하지 않고 기록만 함 (feature/family-a, 2026-12-12) |
| MISMATCH-077 | [`docs/구현계획_가족.md`](docs/구현계획_가족.md) Task 5 Step 4 "씬 다시 만들기 없음 (카드는 `WorkCardPopup`을 써요)" | Main 씬을 고치지 않음 | 구현은 `WorkCardData.MaxButtons`를 6 → 7로 올리고(메뉴가 [옷장][상점][가족][업적][설정][포기][닫기] 7개) Main 씬을 `PrototypeSceneBuilder`로 다시 만듦(`9fa825a`). 씬에 직렬화된 카드 팝업의 버튼이 6개라 그대로 두면 7개 메뉴의 [닫기]가 사라지기 때문. 어느 쪽이 맞는지 정하지 않고 기록만 함 (feature/family-a, 2026-12-12) |
| MISMATCH-078 | [`docs/구현계획_가족.md`](docs/구현계획_가족.md) Task 4 `FamilySaveData`의 `notes`와 검사 "`spouse_deposit`이 보증금보다 큼 → `ArgumentException`", Task 2 "나갈 때는 내가 낸 몫(`Deposit − SpouseDeposit`)만 돌려받아요" | 쪽지 대기열을 저장하고, 배우자 몫은 `Deposit` 안에 들어 있음 | 구현은 `notes` 칸이 없음(장부에 쪽지 대기열이 없어 굴린 쪽지는 바로 쓰고 저장하지 않음). 대신 `honeymoon_due`(결정 476)가 있고 `office`는 연애 중일 때만 참인지 검사함. `Deposit`은 내 몫만이고 `SpouseDeposit`은 따로 남는 가계 자금이라 "보증금보다 큼" 검사는 없고 0 이상만 봄(내가 낼 보증금 = max(0, 단계 보증금 − 배우자 몫)). 어느 쪽이 맞는지 정하지 않고 기록만 함 (feature/family-a, 2026-12-12) |
| MISMATCH-079 | [`docs/구현계획_가족.md`](docs/구현계획_가족.md) F11 "결혼 3년 · 배우자 회사원"과 Task 2 R3 "새 `WorkSession`에 취미 깎기 맞추기", [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) SB-08-1 "사내 연애는 호감이 1.5배 빨리 오름" | [가족] 메뉴에 결혼 해수가 보임, 사내 연애는 호감도가 빨리 오름 | 구현은 장부가 결혼 해수를 세지 않아 "결혼 · 배우자 개발자"까지만 보임. 호감도는 만들지 않고 사내 연애면 청혼 확률이 ×1.5(결정 471). 퇴사한 취준 해에도 연애·이별·청혼을 굴리고(결정 475) 사내 연애는 퇴사 뒤에도 사내로 남음(결정 477). `WorkSession`을 만들 때 취미 깎기를 맞추는 코드는 넣지 않음(돈 세션이 없을 때만 새로 만들고, 재입사는 같은 세션을 다시 쓰며, 깎기 값은 직장 저장에 있음). 어느 쪽이 맞는지 정하지 않고 기록만 함 (feature/family-a, 2026-12-12) |
| MISMATCH-080 | [`docs/구현계획_가족.md`](docs/구현계획_가족.md) Task 6·7의 시그니처 `AddChild(string name, int slotsDone, IRandom random)`(성별을 그때 굴림), `FinanceSession.RollBirth()`, `FamilyNote TakeFamilyNote()`, 장부 `FamilyNote PassSlot(int, IRandom)`("한 칸에 쪽지는 하나") | 성별은 아기를 맞이할 때 굴림, 출산 굴림에 무작위가 없음, 쪽지는 하나 | 구현은 성별을 출산 굴림이 될 때 함께 굴려 `PendingSex`(저장 `birth_sex`)에 두고 `AddChild(name, slotsDone)`은 다시 굴리지 않음(이름 카드가 딸·아들을 먼저 보여야 해서). `RollBirth(IRandom)`은 무작위를 호출마다 넘김(MISMATCH-076과 같은 방식). 쪽지는 `PassSlot`·`FinanceSession.PassChildSlot(IRandom)`이 `(자녀, 쪽지)` 목록으로 돌려주고 `TakeFamilyNote()`는 없음(터울이 8·17·20세 칸과 겹치면 모두 보임). 휴직 카드 표시(`LeaveDue`)는 장부가 자동으로 끄지 않고 컨트롤러가 `SetLeaveDue`로 켜고 끔. 어느 쪽이 맞는지 정하지 않고 기록만 함 (feature/family-b, 2026-12-12) |
| MISMATCH-081 | [`docs/구현계획_가족.md`](docs/구현계획_가족.md) Task 7 본문(`LeaveReplacesSalary`·`LeaveYearReviewScaled`·`ResignDropsLeave` 줄)과 [`docs/결정사항.md`](docs/결정사항.md) 결정 472 "실적·직장 사건도 쌓이지 않아요" | 휴직 중 입원 칸·성과급·이직·직장 사건은 말하지 않음 | 구현은 결정 482~485를 따름: 입원 칸은 월급(휴직 달 수는 육아 칸에서만), 성과급은 늘리지 않은 실제 실적(네 칸 모두 육아면 0), 휴직 시작 때 번아웃 누적 0, 휴직 중 이직 불가(사직은 가능). 직장 사건은 육아 칸이 그날 날짜가 된 것만 버리고(입원 칸처럼) 휴직 전에 이미 줄 섰거나 날짜가 지난 사건은 휴직 뒤에 뜸. Task 7 본문은 고치지 않았고(F20·F21·F22와 변경 이력 0.5.0이 원본) 결정이 앞섬. 어느 쪽이 맞는지 정하지 않고 기록만 함 (feature/family-b, 2026-12-12) |
| MISMATCH-082 | [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) SB-08-2·SB-08-3 "아기 컷", "앨범 컷(8세 입학식, 17세 교복, 20세 독립 또는 대학)", [`docs/화면_명세.md`](docs/화면_명세.md) 11-6 SCR-18 "자녀 목록, 육아휴직 신청, 받는 지원금" | 컷 그림과 자녀·휴직 전용 화면 | 구현은 그림 없이 카드 제목과 글자로 대신함(제안): 아기 소식·이름 짓기·육아휴직 카드, 8세 "○○가 초등학교에 들어갔어요", 17세 "고등학생이 됐어요", 20세 "스무 살이 됐어요", 30세 결혼 "○○가 결혼했어요 · 손주 이벤트가 열렸어요"를 칸 끝 돈 칩으로 띄움. 자녀·부모급여·휴직은 [가족] 메뉴 줄로 보여 주고("첫째 하늘(딸) 3세", "부모급여 월 N원 (2026년 기준)", "육아휴직 남은 N칸") 전용 화면은 만들지 않음. 어느 쪽이 맞는지 정하지 않고 기록만 함 (feature/family-b, 2026-12-12) |
| MISMATCH-083 | [`docs/MVP_수치초안_인생전체.md`](docs/MVP_수치초안_인생전체.md) 6-1 "해마다 3칸"·[`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) SB-09-2 "3칸" | 달력은 한 해 4칸 (결정 387~404, `GameCalendar.SlotsPerYear = 4`) | 노후 보기의 칸 수가 학교·직장과 달라요. [`구현계획_엔딩대물림.md`](docs/구현계획_엔딩대물림.md) G7은 3칸(해마다 한 번씩)으로 계획했어요. **해결 (2026-12-13, 결정 495): 노후는 3칸** |
| MISMATCH-084 | [`docs/결정사항.md`](docs/결정사항.md) 결정 494·[`docs/콘텐츠_목록.md`](docs/콘텐츠_목록.md) ACH-18 "더 살아 보기" | `Assets/_Project/Scripts/Characters/Achievements.cs` ACH-18 글자 "노후 더 즐기기" (아직 켜지 않는 업적) | [`구현계획_엔딩대물림.md`](docs/구현계획_엔딩대물림.md) Task 5에서 코드 글자를 고쳐요 **글자는 해결 (2026-12-13, 결정 504, `e2c3833`):** 코드 글자는 "엔딩 조건을 채우고 끝내지 않기를 처음 고름"이고 [`docs/콘텐츠_목록.md`](docs/콘텐츠_목록.md) 4장에도 결정 504를 적었어요. **해결 (2026-12-13, `d5bb7c7`):** `Achievements.cs`의 ACH-18 `TurnedOnBy`를 null로 바꿔 업적 화면에서 "준비 중"이 아니에요 (테스트 `LockedRowsNameWu`에서도 뺌). |
| MISMATCH-085 | [`docs/화면_명세.md`](docs/화면_명세.md) 8장·11-1 "SCR-19, SCR-20은 Ending 씬" | [`docs/구현계획_엔딩대물림.md`](docs/구현계획_엔딩대물림.md) G17: 지금 구조대로 Main 씬에 둠 | 계획대로면 화면 명세의 씬 칸과 달라요. 씬을 나눌지, 명세를 고칠지는 `확인 필요`. **2026-12-14:** 묶음 B(feature/ending-b)를 G17대로 만들었어요. SCR-19는 Main 씬의 마무리 화면과 앨범 카드, SCR-20은 [다음 인생] 카드이고 Ending 씬은 없어요 |
| MISMATCH-086 | [`docs/화면_명세.md`](docs/화면_명세.md) 11-1(노후는 SCR-02·03·04의 1년 3칸 선택, 홈이 노후 상태, POP-15 소득 공백 팝업), 11-2 수용 기준(노후 HUD에 "은퇴"와 연금·소득 공백), 11-7(POP-12의 "이미 채운 엔딩은 잃지 않아요" 안내), [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) SB-09-1 "퇴임식 컷"·SB-09-2 "안내 팝업" | 노후 전용 화면 상태와 안내·컷 | 구현(feature/ending-a)은 마을 위의 노후 카드 하나(5년에 3칸)예요. HUD는 마지막 직장의 직급·회사 그대로이고 연금·소득 공백은 노후 카드에만 있어요. 소득 공백은 첫 카드의 한 줄, 엔딩 카드에 안내 문구 없음, 퇴임식 컷 없음. 어느 쪽을 고칠지는 `확인 필요` → 2026-12-14: 은퇴 HUD는 "N세 · 은퇴"와 집 이름(결정 522, 화면 명세 11-2 고침), 노후에 받은 업적 소식은 노후 카드에 붙음(결정 521). 나머지(노후 전용 화면 상태, 연금·소득 공백은 노후 카드에만, 안내 문구·퇴임식 컷)는 그대로 |
| MISMATCH-087 | [`docs/게임_흐름.md`](docs/게임_흐름.md) 3-2 "정산" 줄 | 버튼 "여기서 끝내기 / 노후 더 즐기기" | 결정 494와 구현은 [더 살아 보기]예요. 파이어족 카드는 버튼 3개(결정 439)이고, 100세까지 일하면 그 결산에서 은퇴해요(결정 507). 게임 흐름 문서는 이번에 고치지 않았어요 |
| MISMATCH-088 | [`docs/구현계획_엔딩대물림.md`](docs/구현계획_엔딩대물림.md) Task 3~5의 서명(`retirement` 칸의 `retired`·`last_pay`·`retire_age`, `RetirementSection`·`BeforeSlot` 인자, 테스트 폴더) | 계획 본문의 모양 | 구현이 다른 점은 같은 문서 "묶음 A 구현 결과"에 적었어요. 본문은 고치지 않았어요. **2026-12-14:** Task 6~8이 본문과 다른 점(`start_tier` 없음, `pending`을 비우는 때, 새 파일·테스트 폴더 등)은 "묶음 B 구현 결과"에 적었어요 |
| MISMATCH-089 **(일부 해결)** | [`docs/결정사항.md`](docs/결정사항.md) 결정 533·536, [`docs/구현계획_노후생활비.md`](docs/구현계획_노후생활비.md) L5·L12 "돈이 모자라면 생활비 대출 카드가 뜨고, 안 받으면 그 즉시 인생이 끝나요" | 모자란 돈은 대출 아니면 즉시 종료 | 묶음 A(feature/old-age-living-a, 결정 529·531)만 구현해서 월급날 생활비(은퇴 직전 월급의 70%)가 연금(30%)보다 커 은퇴한 판의 돈은 계속 줄고, 0 아래로(마이너스) 내려가도 대출 카드·즉시 종료가 없어요 (L5가 이 상태를 묶음 A의 의도로 적음). 대출·즉시 종료는 묶음 B(Task 4~8, 결정 533~537) 구현 전이고, 묶음 B를 넣으면 이 줄을 해결로 바꿔요. 현금이 0 아래인 동안 묶음 B 전까지 함께 생기는 일: (1) 노후의 건강 관리·손주 칸은 돈이 모자라면 조용히 빠지고(`RetirementSession.Buy`), (2) 은퇴 뒤에도 주택 대출 상환은 계속돼 못 내면 다달이 신용 −1이 되고 이자가 잔액에 붙고(`FinanceSession.Month.cs` `Payday`→`HousingLedger.RepayMonth`), (3) 예금·주식은 자동으로 현금이 되지 않아 자산이 있어도 현금은 마이너스로 보여요. **2026-12-16 묶음 B(feature/old-age-living-b, 결정 533~543) 뒤:** 대출 카드와 즉시 종료는 구현했어요(노후는 칸 앞, 직장은 월급날 상환이 모자랄 때, 마감까지 못 갚으면 빚으로 끝남). 그래서 위 (1)~(3) 중 아래가 바뀌었어요. 바뀐 것: 모자란 칸 앞에서 카드가 떠서 현금을 맞춰 주므로 현금이 크게 내려가기 어려워졌고, `FinanceSession.NetWorth`는 생활비 대출 잔액을 빼요(안 빼면 빌릴수록 유산·파이어 진행이 올라가서). 그대로인 것: (1) 건강 관리·손주 칸은 돈이 모자라면 조용히 빠져요(`Buy`), (2) 노후의 칸 앞 판정은 주택 상환·적금·신문·이자·주가를 어림에서 빼서 은퇴 뒤 주택 대출 상환을 못 내면 카드 없이 신용 −1이에요(직장 월급날은 카드가 떠요, 결정 536. **2026-12-18 후속 묶음 C-1 결정 547 뒤:** 어림에 주택·전세 상환이 들어가 카드가 떠요, MISMATCH-097. 적금·신문은 낼 수 있을 때만 빼고 이자·주가는 여전히 안 봐요), (3) 예금·주식이 있어도 카드가 떠요(자동으로 현금이 되지 않음). 그리고 현금이 0 아래로 남는 길이 남아 있어요: 마감 달에 못 갚아 빚으로 끝난 판은 그 돈 그대로 끝나고(MISMATCH-092), 칸 앞 판정은 어림이라 마감 달이 낀 칸(결정 543)과 반복 상한(1000번)에 걸린 경우만 남아요(코드를 읽은 것이고 플레이로는 안 봤어요, `확인 필요`). **2026-12-18 후속 묶음 C-2(결정 548~550·553) 뒤:** 위 (3)은 길이 생겼어요. [돈 관리] [집] 탭에서 생활비 대출을 먼저 갚을 수 있고(MISMATCH-096), 사직한 취준 해에도 대출이 열려 있으면 [돈 관리]에서 예금 빼기·주식 팔기·갚기로 현금을 만들어 마감 전에 갚을 수 있어요(MISMATCH-099). 그래도 예금·주식이 자동으로 현금이 되지는 않아서 카드가 뜰 수 있고, 취준 해에 적금 해지·집 팔기는 꺼져 있어요(결정 550) |
| MISMATCH-090 | [`docs/화면_명세.md`](docs/화면_명세.md) 11-7 노후 카드 줄(고치기 전: 머리 두 줄), [`docs/구현항목_뼈대이후.md`](docs/구현항목_뼈대이후.md) 8-4 "드물게 알림 줄이 360×640에서 디자인 약 8px 넘칠 수 있어요 (노후 카드: 도장 + 업적 4줄 ...)" | 노후 카드 머리 두 줄, 넘침은 도장 + 업적 4줄에서 약 8px | 화면 명세는 2026-12-16에 머리 세 줄(생활비 줄 추가, 결정 532)로 고쳤어요. 코드는 머리가 한 줄 늘어서 안내 줄을 한 줄로 줄이고 도장 + 업적 3줄까지 360×640에 들어가는 시험(`OldAgeCardFitsWithNews`)을 통과시켰어요. 업적 4줄에서 약 8px 넘치는 알려진 한계는 그대로고 그것을 재는 시험은 없어요. 8px이 머리 한 줄이 는 뒤에도 같은지는 `확인 필요`, 실기기 확인 안 함 |
| MISMATCH-091 | [`docs/결정사항.md`](docs/결정사항.md) 결정 365(돈 칩은 "₩ 24억 9,000만"처럼 줄여요, 양수만 정함), [`docs/화면_명세.md`](docs/화면_명세.md) 위쪽 돈 칩 | 큰 돈도 한 줄에 들어감 | 음수는 억 단위로 줄이지 않아서(`UiText.Money`) 은퇴한 판의 현금이 -10억(10자리) 이하면 가장 작은 화면(360×640)의 돈 칩 줄이 넘쳐요. 측정(받은 칸 대비 글자 너비): ₩ -9,999,999,999 › 는 308px에 310px, ₩ -99,999,999,999 › 는 320px에 331px, 시간 글자 "60세 · 테크리드 · 하반기"도 383px에 칸 370~380px (2~13px 잘림). ₩ -999,999,999 › 까지는 들어가요. 묶음 B(결정 533~536)로 돈이 모자라면 대출·즉시 종료가 생기면 현금이 이만큼 내려가지 않아 사라질 수 있어요. 결정 538(오너 선택 2026-12-16)로 묶음 A에서는 고치지 않고 기록만 하고, 묶음 B 뒤 다시 확인해요. 시험 `HudFitsBigNegativeMoneyWithMoneyMark`(-9_999_999_999)와 `HudFitsHugeNegativeMoneyWithMoneyMark`(-99_999_999_999)는 실패해서 커밋하지 않았어요. **2026-12-16 묶음 B 뒤 읽어 본 것:** `UiText.Money`는 음수를 줄이지 않는 그대로예요(코드 안 바꿈, 표시 형식은 결정 538대로 오너가 정해요). 대출 카드와 빚 종료가 생겨 현금이 -10억까지 내려가는 판은 줄었을 것으로 보이지만, 마감 달에 빚으로 끝난 판과 마이너스를 허용하는 칸(MISMATCH-092)이 남아서 완전히 사라졌는지는 `확인 필요`예요(그 시험은 다시 만들지도 돌리지도 않았고 직접 플레이도 안 했어요) |
| MISMATCH-092 **(해결)** | [`docs/결정사항.md`](docs/결정사항.md) 결정 535·536, [`docs/구현계획_노후생활비.md`](docs/구현계획_노후생활비.md) L10·L13 "모자라면 카드(노후는 칸 앞, 직장은 월급날 상환 앞)" | 모자라면 늘 카드가 떠요 | 구현은 생활비 대출 **마감 달**에 카드를 안 띄워요(받은 돈이 그날 같이 갚혀 마감을 늦추는 길이라서). 직장은 결정 541(오너 선택): 마감 달에 가진 돈이 "마지막 납입"보다 많고 "주택 상환 + 그 납입"보다 적으면 카드 없이 예전처럼 주택 상환 못 낸 달 신용 −1(`PaydayShort`는 마감 달에 0). **2026-12-18 후속 묶음 C-1(feature/old-age-living-c, 결정 545) 뒤:** 마감 달(남은 1달)에는 생활비 대출 마지막 납입을 주택·전세 상환보다 먼저 내요(`FinanceSession.Month.cs` `PayLoans`, 그 밖의 달은 주택·전세 상환이 먼저). 그래서 돈이 마지막 납입 L 이상이면 생활비 대출은 갚아지고 주택·전세 상환 H를 못 내면(돈이 H 이상 H+L 미만이어도) 신용 −1로 인생은 계속돼요(`PaydayShort`는 마감 달에 0). L보다 적으면 전처럼 빚으로 끝나요. 시험 `DeadlineMonthGapPaysLivingLoanFirst`, `DeadlineMonthShortOfLivingStillEnds`, 노후는 `RetiredDeadlineMonthGapGoesOn`. 고치기 전에는 주택 상환이 먼저라 "돈이 H 이상, H+L 미만"이면 빚으로 끝났어요(결정 541의 질문에 없던 반쪽). 마감 달에 카드가 없는 것은 오너가 확인한 대로예요(결정 543·546). 노후는 결정 543: 대출이 열려 있고 남은 달이 그 칸의 월급날 수(4·2·4·2) 이하면(마감 달 월급날이 그 칸에 끼면, 2~4달 남았어도) `Offer()`가 카드 없음(null)만 돌려주고 아무것도 안 바꿔요. 칸 앞에서 끝내지 않고, 인생은 그 칸의 실제 월급날에 기존 `PayLivingLoan` 경로(`Miss` → `Defaulted` → `EndByDebt`)로 끝나요(직장과 같게, 돈·복권이 그 달을 구하면 안 끝나요). 노후도 직장과 같은 월급날 차례로 끝나요(마감 달에는 생활비 대출이 먼저, 결정 545). 마감 달 월급날이 끼는 칸에서는 돈이 충분해도 카드가 없어요(받을 필요 없음). 마감 뒤에 모자란 달은 다음 칸 앞에서 새 60달 카드로 다시 봐요 |
| MISMATCH-093 **(코드 해결, 스토리보드 한 줄 남음)** | [`docs/결정사항.md`](docs/결정사항.md) 결정 158·533, [`docs/화면_명세.md`](docs/화면_명세.md) 11-7 "은퇴 뒤 두 번째 0은 조기 종료가 아니라 마무리 화면" | 노후의 끝은 조기 종료가 아니에요 | **2026-12-18 후속 묶음 C-1(결정 551) 뒤:** `Settlement`가 `!input.SecondZero`도 봐서 두 번째 0으로 끝난 판도 환생석 두 배가 없어요(시험 `RetiredSecondZeroDoesNotDouble`). 두 번째 0은 여전히 `IsEarlyEnded`를 세우지 않고, 마무리 화면과 엔딩 칸은 결정 158 그대로예요. 이제 조기 종료·빚 종료·두 번째 0 모두 두 배가 없어요. **고치기 전:** 구현은 노후에서 두 번째 0으로 끝나는 판에 `IsEarlyEnded`를 세우지 않아서(`CheckRetiredZeros`) 가장 낮은 집에서 시작했으면 환생석 두 배를 받았어요(`Settlement`의 `StartTier == PoorStartTier && !EarlyEnded`). 반면 생활비 대출 빚 종료는 `EndByDebt()`로 `IsEarlyEnded`를 세워서(결정 533, 기존 조기 종료 흐름을 다시 씀) 두 배가 없어요. 두 끝이 달랐어요(오너가 결정 551로 두 배 없음을 골랐어요). 문서 쪽에 남은 낡은 줄(고치지 않음): [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) 보상 줄(502행)은 "조기 종료가 아닌 엔딩이면 2배"로만 적혀 두 번째 0 제외가 안 보여요. 기획서 13-4는 "좋은 엔딩"이라고만 적어 다르지 않아요 |
| MISMATCH-094 **(해결)** | [`docs/구현항목_뼈대이후.md`](docs/구현항목_뼈대이후.md) 8-3 WU-07 묶음 B 확인 줄(25일 돈 칩 글자 "+₩월급 · 대출 −₩상환액"), [`docs/구현계획_주거.md`](docs/구현계획_주거.md) H5, 결정 462 | 월급날에 낸 대출 상환이 돈 칩 글자와 꺼 둔 동안 요약에 보여요 | **2026-12-18 후속 묶음 C-2(feature/old-age-living-c2, 결정 544, `ff9d355`) 뒤:** `FinanceSession.PaydayLivingRepaid`(방금 낸 생활비 대출 납입, 못 냈으면 0)를 더하고, 월급 글자 맨 뒤에 " · 생활비 대출 −₩N"을 따로 붙여요(`UiText.PayFloat`의 `livingRepaid`, 주택 상환 글자 뒤·부모급여 글자 앞). 사직한 취준 해 월급날은 "생활비 대출 −₩N"만 떠요(`UiText.LivingFloat`). 꺼 둔 동안 요약은 주택 대출 줄 뒤에 "생활비 대출 상환 N원 · 남은 생활비 대출 N원" 줄을 따로 써요(`OfflinePresenter.LivingLine`). 시험 `PayFloatShowsLivingRepaid`, `JobSeekingFloatShowsLivingRepaid`, `OfflineSummaryShowsLivingLine`, `HudFitsSalaryAndBothRepayments`(360×640). 글자는 제안이고 직접 플레이로는 안 봤어요. **고치기 전:** `FinanceSession.PaydayRepaid`는 주택·전세 상환만 담아서 월급 돈 칩 글자("+₩월급 · 대출 −₩상환액")와 꺼 둔 동안 "대출 상환 N원 · 남은 대출 N원" 줄에 생활비 대출 납입이 안 보여요. 돈은 실제로 줄어요. 생활비 대출 납입 줄을 더할지는 `확인 필요`(오너 몫) |
| MISMATCH-095 **(밸런스 메모, 결정 552)** | [`docs/구현계획_노후생활비.md`](docs/구현계획_노후생활비.md) L7(노후 대출 금액), "확인하지 못하는 것"의 밸런스 | 받은 돈으로 앞으로 60달 생활비 부족분을 메워요 | 금액(L7)에 대출의 월 납입이 들어 있지 않아서 받은 뒤에도 달마다 (생활비 − 연금)에 월 납입이 더 나가요. 연금 월 약 67만 원 < 생활비 월 약 157만 원이라(확인 판 월급 2,236,300원) 돈이 다시 모자라 칸 앞마다 카드가 또 뜨고 결국 마감에 빚으로 끝나는 판이 많을 거예요. 수치(70%·5년·60달·금리)는 모두 초안이고 이번에 안 바꿨어요. **더 분명히 적으면:** 노후의 첫 대출 금액은 앞으로 60번 월급날의 (생활비 − 연금) 합에서 가진 돈을 뺀 값이라, 받은 뒤에도 그 대출의 월 납입만큼 달마다 더 모자라요. 그래서 예금·주식을 정리하거나 복권에 당첨하지 않으면 마감 달에 남은 빚 전부를 못 내 빚으로 끝나는 것이 거의 정해져 있어요(받은 돈이 마감 전에 다시 모자라 더 받아도 마감은 그대로라서요). 한 판을 돌려 본 것이 아니라 코드와 어림 계산이라 `확인 필요`예요. 수치는 초안이고 직접 플레이 뒤 조정해요. **2026-12-18 후속 묶음 C-1(결정 552) 뒤:** `tools/prototype_sim/living_loan_calc.py`(`python3 -I living_loan_calc.py params_life_draft_v6.json`)로 달 단위 어림 계산을 해서 `확인 필요`였던 부분을 어림으로 채웠어요(60세까지 연 4.5%로 모으고 그 뒤는 수익 없는 현금, 복권·이자·주가·주택 대출 없음, 게임과 몇 달 다를 수 있음). 대표 경로 9개(60세 16.0억~30.9억)는 안 모자라요. C급 대졸은 60세 현금이 약 15억 아래면 100세 전에 바닥나고, 0원 64세·1억 66세·3억 69세·5억 75세·10억 90세에 빚으로 끝나며 14억은 97세에 빌려 100세까지 가고 15억은 안 모자라요(빌린 뒤 5년 안에 빚 종료, 기한 10년이면 5년 늦춰질 뿐). 오너가 수치와 규칙을 그대로 두기로 했어요(결정 552). 표는 [`docs/MVP_수치초안_인생전체.md`](docs/MVP_수치초안_인생전체.md) 8장 "노후 생활비 대출 경계". 직접 플레이 뒤 D-20 나머지와 함께 다시 봐서 이 줄은 열어 둬요 |
| MISMATCH-096 **(해결)** | [`docs/구현계획_노후생활비.md`](docs/구현계획_노후생활비.md) Task 5 `DefaultEndsAtDeadline`("빚을 [돈 관리]로 먼저 갚으면 안 끝나요")·"확인하지 못하는 것" | 플레이어가 [돈 관리]에서 대출을 먼저 갚을 수 있어요 | **2026-12-18 후속 묶음 C-2(결정 553, `3cf3e4b`) 뒤:** [돈] 메뉴 [집] 탭의 대출 줄 뒤에 "생활비 대출 남은 N원 · 월 N원"과 [100만] [1,000만] [전부]가 있어요(`MoneyPresenter.House.cs` `AddLivingRow`, `MoneyActions.PayLiving`, 컨트롤러 `OnMoneyPayLiving` → `PayOffLivingLoan`). 버튼은 그 금액과 남은 빚 중 작은 만큼을 갚고, 가진 돈이 그만큼 안 되면 꺼져요. 노후 카드의 [돈 관리]도 같은 메뉴라 같은 줄이에요. 시험 `LivingLoanRowShowsWhenOpen`, `NoRowWithoutLoan`, `PayButtonsDisabledWhenShort`, `PayAllClosesLoan`, `HouseTabFitsWithLivingRow`(전세+청년월세+생활비 대출 8줄, 360×640). 컨트롤러 단독 시험은 없고 직접 플레이도 안 했어요. **고치기 전:** 구현은 `FinanceSession.PayOffLivingLoan` 메서드(시험이 불러요)만 있고 [돈] 메뉴에는 대출을 먼저 갚는 줄이 없어요(결정 542, 다음 묶음 후보). 지금 플레이어는 [돈 관리]에서 주식·집을 정리해 현금을 만들 수는 있지만 대출만 먼저 갚을 길은 없어요 |
| MISMATCH-097 **(해결)** | [`docs/구현계획_노후생활비.md`](docs/구현계획_노후생활비.md) L10(노후 칸 앞 판정), L13(직장은 주택·전세 상환까지 셈) | 노후와 직장이 같은 규칙으로 모자람을 봐요 | **2026-12-18 후속 묶음 C-1(결정 547) 뒤:** `SlotLow`가 게임의 월급날 차례(연금 − 생활비 → 주택·전세 상환 → 생활비 대출 납입)를 복사 장부로 흉내 내고(`RetirementSession.Loan.cs`), 적금(만기 전)·신문은 낼 수 있을 때만 빼서 다음 월급날의 여유만 줄여요. 그래서 위 상태(돈이 H 이상 H+L 미만)에서 칸 앞에 카드가 떠요(시험 `HomeLoanRepaymentTriggersOffer`, `JeonseInterestCounts`). 적금·신문만으로는 카드가 안 뜨고(`NewspaperAndSavingAloneNeverAsk`), 낸 신문값은 다음 월급날의 여유를 줄여요(`PaidNewspaperFeeMakesNextPaydayShort`: 신문값을 빼야 둘째 월급날에 모자라서 카드가 떠요). 남은 오차(코드를 읽은 것, 직접 플레이는 안 함, `확인 필요`): 이자·주가·복권·적금 만기 지급은 어림에 안 들어가고, 마감 달 차례(결정 545)는 마감 달이 그 칸에 끼면 카드가 없어서 흉내 내지 않아요. **고치기 전:** 노후 칸 앞 어림 `SlotLow`는 주택·전세 상환을 빼고 계산했어요(`RetirementSession.Loan.cs` 머리 주석, 직장 `PaydayShort`는 주택 상환을 넣어요). 그래서 주택·전세 대출과 생활비 대출이 둘 다 있고 돈이 주택 상환 H 이상, H+생활비 대출 납입 L 미만인 월급날에는 `Payday()`가 주택 상환을 먼저 내고 남은 돈으로 생활비 대출 납입을 못 내 카드 없이 `Miss`예요(이자만 붙고 남은 달은 줄어요). 시험 `PaydayRepaysHomeLoanBeforeLivingLoan`이 이 상태를 만들지만 묻기는 건너뛰어요(`Resume`). 오너가 어림에 주택 상환을 넣기로 했어요(결정 547) |
| MISMATCH-098 **(해결)** | [`docs/구현계획_노후생활비.md`](docs/구현계획_노후생활비.md) L8·L10 | 합친 대출로 그 칸을 낼 수 있어요 | **2026-12-18 후속 묶음 C-1(결정 547) 뒤:** 카드 금액이 `max(60달 합계 − 가진 돈, 칸 부족분)`에서 시작해, 그 금액을 빌린 복사 장부로 칸을 다시 어림해 아직 0 아래면 모자란 만큼 더해요(`Cover`, 상한 1000번). 카드의 기간·금리·월 납입도 그 복사 장부에서 읽어서 받은 뒤 장부와 같아요(`Quote`는 없어짐). 시험 `OfferMatchesBorrow`는 카드의 기간·금리·월 납입이 `BorrowLiving` 뒤 장부와 같은 것을 보고, 받은 칸에 `Miss`가 없는 것은 `AcceptedOfferCoversTheSlot`, `ShortRemainingMonthsStillCovers`, `OfferCoversSlotWhenOnlyLoanDueIsShort`의 `AcceptAndPass` 확인이 봐요(그 밖에 `OfferCoversSlotWhenOnlyLoanDueIsShort`의 금액 단언은 "그 값 이상 + 못 낸 달 없음"으로 바꿨어요). **고치기 전:** 노후 카드 금액의 칸 부족분(`-low`)은 합치기 전 장부의 납입(`ledger.Due`)으로 쌓아서, 받아서 합친 뒤 올라간 월 납입은 그 칸 첫 월급날에 안 들어 있어요. 부족분이 금액을 정하는 경우(60달 합계보다 칸 부족분이 클 때) 받은 칸에서 한 번 `Miss`할 수 있었어요 (그때는 시험으로 보지 않았어요) |
| MISMATCH-099 **(해결)** | [`docs/결정사항.md`](docs/결정사항.md) 결정 534 "기한은 받은 날부터 5년 고정" | 5년(60번 월급날)이 지나면 마감 | **2026-12-18 후속 묶음 C-2(결정 548~550, `1c91531`·`5a239e6`) 뒤:** 사직한 취준 해(`JobSeekingYear` = 사직 + 은퇴 전)에도 달력 월급날(25일)마다 생활비 대출 납입만 나가요(`FinanceSession.PassLivingLoanPayday`, 주택·전세 상환·적금·신문은 전처럼 멈춤). 카드는 없고, 모자라면 이자만 붙고 남은 달이 줄며(`Miss`), 마감을 넘기면 빚으로 끝나 마무리 화면이에요(`TownOpen(jobSeeking)`). 앱을 끈 동안도 같은 날 같은 돈이 나가요(`PassJobSeekingDayOffline`). 재입사 뒤 월급날에는 두 번 내지 않아요(시험 `RejoinPaysOncePerPayday`). 병역 기간은 취준 해에 시작할 수 없어요(`ConfirmHire`가 병역을 마쳤는지 보고 재입사는 병역 버튼이 있는 진로 고르기를 건너뛰어요. 코드를 읽은 것이고 시험은 없어요). 돈 칩과 [돈 관리]는 그 해에 생활비 대출이 열려 있을 때만 열려요: 예금 빼기·기업 고르기·주식 팔기·생활비 대출 갚기만 켜지고 나머지는 꺼져요(결정 549·550, `MoneyOpen`, `MoneyPresenter.Restricted`). 남은 한계: 적금 해지와 집 팔기도 현금이 되지만 결정 550에 없어 꺼져 있어서, 거기 돈이 묶인 판은 그 해에 못 갚을 수 있어요. 직접 플레이로는 안 봤어요. **고치기 전:** 직장에서 사직하거나 취준 해에는 `Employed`가 없어서 `OnWorkDay`가 돌지 않고 `WorkSession.PassDay`도 0이라 돈 세션의 월급날이 안 와요. 그동안 생활비 대출의 남은 달·이자가 줄지도 늘지도 않아 마감이 그만큼 멈춰요(코드를 읽은 것). 무급 휴직은 코드에서 그런 상태를 못 찾았어요(육아휴직은 휴직 급여가 나와요). 멈춰도 되는지는 `확인 필요`(오너 몫) |
| MISMATCH-100 **(해결)** | [`docs/화면_명세.md`](docs/화면_명세.md) 11-7 생활비 대출 카드(직장) "남은 N달", L13 | 카드의 기간은 남은 달이에요 | **2026-12-18 후속 묶음 C-2(결정 544, `ff9d355`) 뒤:** 카드의 남은 달이 1이면 `EndingPresenter.LoanCard`가 "대출 N원 · 다음 월급날에 M원을 모두 갚아요 · 연 x%"로 적어요(시험 `LoanCardLastMonthText`. 가장 작은 화면(360×640)에서 이 글자가 들어가는지는 `LoanCardFitsSmallestScreen`이 남은 달 1을 안 재서 `확인 필요`). 남은 달이 2 이상이면 전처럼 "남은 N달 · 연 x% · 월 N원"이에요. 글자는 제안이고 직접 보지는 않았어요. **고치기 전:** 직장에서 남은 달이 2인 월급날에 뜨는 카드는 `PaydayOffer`가 이번 달 납입을 먼저 낸 장부(`Pay()` 뒤 남은 달 1)에 합쳐 계산해서 "남은 1달 · 월 N원"에 월 납입이 남은 빚 전부 꼴로 보일 수 있어요(받은 뒤 다음 월급날이 마감 달이고 그날 전부를 내요). 코드를 읽은 것이고 글자를 직접 보지는 않았어요, `확인 필요` |
| MISMATCH-101 **(해결)** | [`docs/구현계획_노후생활비.md`](docs/구현계획_노후생활비.md) L11 "카드가 뜬 채 껐다 켜면 노후 카드로 돌아가 새 묶음(5년)으로 보내요" | 새 묶음 | **2026-12-18 후속 묶음 C-2(결정 544, `243414a`) 뒤:** 묶음 끝 나이를 `life.day_flow.bundle_end`에 저장해요(형식 번호 그대로, 예전 세이브는 0, [`docs/저장_데이터_설계.md`](docs/저장_데이터_설계.md) 4-3). 대출 카드가 뜬 채 껐다 켜면 노후 카드의 버튼이 "N년 보내기"(N = 저장한 끝 − 나이)이고, 누르면 첫 칸 앞부터 다시 물어 대출 카드가 다시 떠요(`RetirementSession.Pass(picks, endAge)`). 받으면 저장한 끝 나이에서 멈추고(시험 `CardOpenReloadKeepsBundleEnd`, 그 시험은 저장 값을 손으로 나이 + 2로 고쳐 묶음 도중에 멈춘 판을 흉내 내요), 되살릴 때 `0` 또는 은퇴 중이면서 `나이 < 끝 <= min(나이 + 5, 100)`이 아니면 다른 깨진 세이브처럼 판을 버려요(`CorruptBundleEndRejected`, 칸이 없는 예전 세이브는 `OldSaveHasNoBundleEnd`). 고른 세 칸은 저장하지 않아 기본값이에요. 꺼 둔 동안 빚 종료로 끝난 판이 요약 뒤 마무리 화면으로 가는 것은 `OfflineDebtEndShowsFinalScreen`이 보고, 이 시험은 고치기 전 코드로도 통과했어요. **고치기 전:** 묶음 끝 나이(`_bundleEnd`)를 저장하지 않아서(`PrototypeGameController.Ending.cs`), 카드가 뜬 채 껐다 켜면 묶음의 끝이 원래 끝이 아니라 그때 나이 + 5(100세까지)로 바뀌어요. 계획 L11이 말한 대로이지만 같은 5년 묶음이 아니라는 점을 적어 둬요 |
| MISMATCH-102 | [`docs/구현계획_노후생활비정리.md`](docs/구현계획_노후생활비정리.md) F1, [`docs/화면_명세.md`](docs/화면_명세.md) 11-7 월급 글자 순서, 결정 544 | 월급 글자(월급 · 주택 상환 · 생활비 대출 · 부모급여)가 가장 작은 화면(360×640)에 들어가요 | **2026-12-19 정리 구현(결정 557):** 네 가지가 한꺼번에 뜨는 글자(`PrototypeGameController.Work.cs` `PayFloatText`)는 한 줄 알약이 왼쪽으로 약 200~270 넘쳐요(시험으로 잼. 프레임 왼쪽 −540.5 기준 −742~−810, 현실적인 값 월급 300만·주택 187만·생활비 30만·부모급여 100만도 −780). 생활비 대출이나 부모급여 중 하나만 빼면 들어가요. 직장 단계에서 자녀가 있고 생활비 대출과 주택 대출이 동시에 있을 때만 나와요. 오너가 이번에는 화면을 고치지 않고 기록만 하기로 했어요(결정 557). 빨갛게 남는 시험은 커밋하지 않았고 시험 코드는 `docs/구현계획_노후생활비정리.md` "구현 결과"에 있어요. 실제로 자주 나오는 조합인지는 직접 플레이로 보고, 필요하면 마디 이름을 줄이거나 두 줄로 나눠요(`확인 필요`). **해결(2026-12-19, 결정 558):** 오너가 두 줄로 나누기를 골라, 월급 말고 세 마디가 더 있으면 생활비 대출부터 둘째 줄로 내려요(`UiText.PayDayFloat`, 360×640 맞춤 시험 `HudFitsSalaryRepaymentsAndParentBenefit`). 직접 플레이로 본 모양은 아직 못 봤어요 |
| MISMATCH-103 **(해결)** | [`docs/구현계획_팀부서장비.md`](docs/구현계획_팀부서장비.md) T8, [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) SB-07-6, [`docs/화면_명세.md`](docs/화면_명세.md) 11-11 (SCR-26), 결정 566 | [팀] 버튼의 자리 | **2026-12-19 계획 단계:** 스토리보드는 [돈] [가족] [팀] 줄로 그렸지만 [메뉴] 카드 버튼 칸(`WorkCardData.MaxButtons`)이 이미 8개라 [팀]을 더하면 9개가 돼요. 결정 566으로 회사 카드(시간 칩)에 [팀]을 두기로 했고 **2026-12-19 묶음 A에서 구현했어요**(`feature/work-team-a`, PR 예정, 직접 확인 안 함). 화면 명세 11-11은 바꿨고, 스토리보드 SB-07-6 그림은 그대로 둬요(원본 문서) | 해결 (묶음 A 구현함, 직접 확인 안 함) |
| MISMATCH-104 | [`docs/구현설계_고객게시판.md`](docs/구현설계_고객게시판.md) 16장, [`docs/결정사항.md`](docs/결정사항.md) 결정 610(임시) | 수능 놀이의 점수식 | 설계 16장은 수학을 "맞힌 수", 영어를 "맞힌 짝과 시간"으로 적었어요. 코드(`Assets/_Project/Scripts/Life/SuneungGames.cs`)와 결정 610은 네 영역 모두 (맞힘 − 틀림) ÷ 목표 × 100이라 수학도 틀리면 깎고 영어는 시간을 안 봐요. 설계서의 표는 안 고쳤어요 (2026-12-23) |
| MISMATCH-105 | [`docs/결정사항.md`](docs/결정사항.md) 결정 521·623(임시), `EndingPresenter.cs` | 노후 카드의 출석 도장 줄 | 결정 521은 노후 카드와 정산 화면에 소식을 붙이기로 했어요. 결정 623으로 세 줄부터는 첫 줄과 "소식 N개 더"로 접는데, 접힌 업적은 [업적]에서 볼 수 있지만 **접힌 출석 도장 줄은 다시 볼 곳이 없어요.** 안내 글은 "[메뉴]의 [업적]에서 봐요"예요. 어떻게 할지는 오너가 정해요 (2026-12-23) |
| MISMATCH-106 | `Assets/_Project/Data/QuizBank/v1/`, `data/quiz_bank/v1/`·`v2/`, [`docs/quiz_bank/README.md`](docs/quiz_bank/README.md) | 게임이 읽는 문제 은행의 폴더 이름 | 폴더 이름은 `v1`인데 시험·면접 파일 6개의 내용은 `data/quiz_bank/v2/`와 같고, 수능 파일 4개는 `data/quiz_bank/v1/`과 같아요(파일을 견줌). quiz_bank README에 설명이 있지만 이름만 보면 v1로 읽혀요. 폴더 이름은 안 바꿨어요 (2026-12-23) |
| MISMATCH-107 | 아래 문서들과 결정 580·591(임시) | 야근 거절의 워라밸, 놓친 서버 장애의 벌점 | 결정 591은 직접 거절하면 워라밸 **+2**, 결정 580은 놓친 장애에 **벌점이 없어요**. 아래 줄에는 예전 값이 남아 있어요. **워라밸 +1:** [`docs/MVP_수치초안_인생전체.md`](docs/MVP_수치초안_인생전체.md) 188·192줄, [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) 279줄, [`docs/선택_데이터_문제_모음.md`](docs/선택_데이터_문제_모음.md) 287·291줄, [`docs/구현항목_뼈대이후.md`](docs/구현항목_뼈대이후.md) 44줄, [`docs/구현계획_직장말풍선.md`](docs/구현계획_직장말풍선.md) 39·157·162줄. **장애 놓침 실적 −5·멘탈 −5:** 수치 초안 인생 전체 228줄, 스토리보드 281줄, 뼈대 이후 46줄, 직장 말풍선 39·157줄. 90차 결정이 임시라 원본은 안 고쳤어요 (2026-12-23) |
| MISMATCH-108 | [`docs/MVP_수치초안_고교_취업.md`](docs/MVP_수치초안_고교_취업.md) 76·190·218줄, [`docs/구현계획_라이벌장면.md`](docs/구현계획_라이벌장면.md) 32줄, MISMATCH-038 | 수능 등급 컷 | 결정 613(임시)으로 코드의 컷이 일반 S 61.5·A 52.5·B 44·C 35.5·D 27, 예체능 S 46.5·A 41·B 35.5·C 30·D 24.5로 바뀌었어요. **2026-12-24: 결정 665로 코드의 컷이 일반 S 63.5·A 54·B 45, 예체능 S 45.5·A 40.5·B 35·C 29.5·D 24.5가 됐고 `수능_대학_입학_설계.md` 4-2에 반영했어요.** 수치 초안에는 초·중을 거친 기준 컷(79.5 등)이, 라이벌 계획에는 앞의 컷(S 48.5, B 25.5)이 남아 있고, **MISMATCH-038에 적은 코드 값(48.5 등)도 이제 예전 값이에요.** [`docs/수능_대학_입학_설계.md`](docs/수능_대학_입학_설계.md) 4-2는 새 값이에요 (2026-12-23) |
| MISMATCH-109 | 이 문서 1·3·5·6장 | 프로필의 현황이 2026-11~12월 초에 멈춤 | 2026-12-23에 1장 첫 줄과 4장 표만 지금 상태로 고쳤어요. 1장의 나머지(진행 단계 "로드맵 1단계 코딩 전", "화면(UI)은 아직 없어요", Edit Mode 35개, Python 스크립트 7개), 3장 폴더 그림(`결정사항.md` "결정 1~330", 새 도구와 `quiz_bank/v2` 없음), 5장(결정 1~217), 6장("게임 모듈 구현 코드 없음")은 조사한 때의 기록이라 남겨 뒀어요. 한 번 전체를 다시 조사할지는 오너가 정해요 |
| MISMATCH-110 | `tools/prototype_sim/sim_high.py --game`, [`docs/MVP_수치초안_고교_취업.md`](docs/MVP_수치초안_고교_취업.md) 8-5, `ChoiceSystem.cs` | 시뮬레이터가 게임의 뽑기를 다 흉내 내지 않음 | C#에는 외고 [학교] 동아리(결정 666), 고3 "수능 공부" 카드(언어 2·수리과학 2·멘탈 −4), 학교 사건이 있는데 `--game`에는 없어요. 그래서 8-5의 외고 S 30%는 666의 목표(10%)와 달라요. 작업 때 커밋하지 않은 계산으로는 [독서]를 늘 예약하면 외고 S가 21%였어요 (오너에게 물을 것) (2026-12-24) |
| MISMATCH-111 | [`docs/구현설계_고객게시판.md`](docs/구현설계_고객게시판.md) 19장 "만들 차례", [`docs/화면_명세.md`](docs/화면_명세.md) 11-8 | 결제 상품의 범위와 결제 전 안내 | 문서의 표에는 환생석·코인 묶음, 게임 머니 묶음, 광고 제거, 뽑기, 연령 확인·결제 비밀번호 안내가 있는데, 구현은 결정 649에 따라 유료 옷 2벌의 화면과 지급 규칙만 있어요. 두 문서에 구현 상태를 덧붙였고 원래 표는 남겼어요 (2026-12-24) |
| MISMATCH-112 | [`docs/결정사항.md`](docs/결정사항.md) 결정 630 | "아직 구현 전이에요" | 구현됐어요(새 게임의 이름 고르기 카드에서 연애 상대 성별을 고름, `ab6a6bf`). 결정 표는 안 고쳤어요 (2026-12-24) |
| MISMATCH-113 | [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) 310줄, [`docs/구현항목_뼈대이후.md`](docs/구현항목_뼈대이후.md) 65줄, [`docs/구현계획_승진시험.md`](docs/구현계획_승진시험.md) 52·232줄 | 특급승진 조건 | 예전 값(90점, 대졸 30·전문대 20·고졸 15%)이에요. 지금은 결정 661(78점 이상 확정)이고 [`docs/MVP_수치초안_인생전체.md`](docs/MVP_수치초안_인생전체.md) 3장은 고쳤어요. 나머지는 그때의 기록이라 남겼어요 (2026-12-24) |
| MISMATCH-114 | [`docs/결정사항.md`](docs/결정사항.md) 결정 672·673, `ShopSession.cs` | 자영업의 은퇴와 은퇴 뒤 가게 빚 | **해결** (2026-12-24). 92·93차 결정대로 구현했어요: 60세와 가게 넘기기를 없애고, 은퇴 뒤 남은 빚은 [가게 빚 갚기]로 갚아요. Claude Code가 시뮬레이터에서 60세 뒤 장사와 [가게 빚 갚기]를 봤어요 |
| MISMATCH-115 | [`docs/결정사항.md`](docs/결정사항.md) 결정 357, `OfflineRun` | 꺼 둔 진행의 한 번 상한 | 결정은 8시간 상한인데, 코드를 읽어 셈하면 해의 선택 칸·연말 결산·1년 기간 끝에서 멈춰 한 번에 게임 속 1년을 못 넘어요 (실행 안 함, [`docs/게임_흐름.md`](docs/게임_흐름.md) 5-1 G-05) | **해결** (2026-12-24): 지금 동작이 의도예요 (결정 691) |
| MISMATCH-116 | [`docs/결정사항.md`](docs/결정사항.md) 결정 94·255, `Assets/_Project/Scripts/` | 고교 자퇴·검정고시 | **해결** (2026-12-26): 구현함 (브랜치 `feature/dropout-ged-a`, PR #63 머지), 화면 확인은 2026-12-26 Claude Code가 시뮬레이터에서 했어요 (결정 692·710~721). 기록할 때는 "MVP에 넣음"인데 코드에 없었어요 |
| MISMATCH-117 | [`docs/저장_데이터_설계.md`](docs/저장_데이터_설계.md) 2·6장 | 저장 시점과 서버 시간 | 문서의 "다음 해로"·60초마다 저장·서버 시간 절차가 지금 코드와 달라요 ([`docs/게임_흐름.md`](docs/게임_흐름.md) 5-1 G-10) | **해결** (2026-12-27): 저장_데이터_설계 2장을 지금 저장 시점으로, 6장은 지금 동작을 먼저 적고 서버 절차는 제안으로 남겼어요 |
| MISMATCH-118 | [`docs/생애_스토리보드.md`](docs/생애_스토리보드.md) P-05·P-21·TBD-013 | 겨울방학과 꺼 둔 진행 | 문서는 열린 항목인데 코드에는 둘 다 있어요 ([`docs/게임_흐름.md`](docs/게임_흐름.md) 5-1 G-11) | **해결** (2026-12-27): P-05·P-21·TBD-013을 코드에 맞춰 닫았어요 |
| MISMATCH-119 | [`docs/결정사항.md`](docs/결정사항.md) 결정 506, `PrototypeGameController.Shop.cs` | 가게 결산에서 [입대하기]를 누른 해의 엔딩 카드 | 결정 506은 한 해 마지막 칸에서 채운 엔딩을 결산 뒤에 띄워요. [입대하기]를 누르면 그 카드는 전역 뒤에 떠요. 매우 드물어요 (Task 리뷰에서 코드로 봄, 2026-12-24) | **해결** (2026-12-25): 지금대로 두기로 했어요 (결정 709) |
| MISMATCH-120 | `AdmissionPresenter.TrackPick`, 결정 720, [`docs/구현계획_고교자퇴.md`](docs/구현계획_고교자퇴.md) R10 | 자퇴생이 [한 해 더] 뒤 합격하면 진로 성향 고르기가 "고3 겨울"로 나와요 (나이는 20세 이상) | **해결** (2026-12-26): "고3 겨울" 그대로 두기로 했어요 (결정 723) |
| MISMATCH-121 | `SchoolLifeSession.TownStage`, 결정 718·719, 게시판 83-2 | 검정고시에 붙은 자퇴생의 진짜 재수 해에도 마을이 "자퇴"·"도서관"이고 알바가 보여요 (일반 판의 재수 해는 "재수" 표시) | **해결** (2026-12-26): 진짜 재수 해는 일반 재수처럼 "재수"·"재수 학원"이고 알바가 없어요. [한 해 더]로 보낸 해는 "자퇴" 그대로예요 (결정 724) |
| MISMATCH-122 | [`docs/구현계획_고교자퇴.md`](docs/구현계획_고교자퇴.md) R8, 결정 721, `PrototypePresenter.ApplyDropout`, 컨트롤러 `MarkHired`·`MarkEnding` | 자퇴한 판의 마무리 화면 "○○ 자퇴"와 "고교 시절 끝!"은 첫 취업을 했거나 은퇴·[여기서 끝내기]로 끝나면 다른 제목으로 덮어써요 | **해결** (2026-12-26): 학교 줄 "○○ 자퇴"를 제목 아랫줄에도 넣어서 취업·은퇴·[여기서 끝내기] 제목 밑에 남아요. 머리글 "고교 시절 끝!"과 제목은 졸업한 판처럼 덮어써요 (그대로 두기로 했어요, 결정 726). 조기 종료·빚 종료 화면은 졸업한 판처럼 학교 줄이 없어요 |
| MISMATCH-123 | `ProjectSettings/EditorBuildSettings.asset` | 빌드에 넣는 씬 | 게임은 `Main.unity`만 쓰는데 `Assets/Scenes/SampleScene.unity`도 켜져 있어요. Main이 첫째라 시작 화면은 그대로예요. 빼려면 프로젝트 설정을 바꿔야 해서 고치지 않았어요 (2026-12-27) **오너가 정함** |
| MISMATCH-124 | `UI/Presentation/WorkPresenter.cs`, `WorkSession.Balance.cs` `FinishDeadline`, 결정 580 | 업무함의 벌점 안내 | 안내는 "늦게 해도 돼요. 보상만 절반이고 벌점은 없어요"인데, 업무함에서 연 마감에 실패하면 실적 −5, 평판 −3이에요. 코드 주석은 "실패 벌점은 그대로"(E-02)라고 적혀 있어 규칙은 의도이고 안내 글이 부족한 것으로 보여요 (실행 안 함, 2026-12-27) **해결** (2026-12-27, 결정 747): 업무함에서 연 마감은 실패해도 벌점이 없어요. 말풍선에서 바로 한 마감은 그대로예요 |
| MISMATCH-125 | [`docs/게임_흐름.md`](docs/게임_흐름.md) 문서 정보, [`docs/구현항목_뼈대이후.md`](docs/구현항목_뼈대이후.md) 9장, 이 문서 6장 | 낡은 표기 | 게임 흐름의 문서 정보는 0.9.0인데 변경 이력은 0.9.1이에요. 구현항목 9장의 "다음 번호 710"은 지난 값이고 결정은 727까지 있어요. 이 문서 6장의 "게임 모듈 구현 코드 없음"은 조사한 때의 기록이에요 (MISMATCH-109) **문서를 고칠 때** |
| MISMATCH-126 | [`docs/개발_가이드.md`](docs/개발_가이드.md) 8장 | Edit Mode 테스트 수 | 2026-11-30의 "35개"가 남아 있었어요. 2026-12-26 전체 실행은 3775개예요 **해결** (2026-12-27): 개수를 [`docs/테스트_계획서.md`](docs/테스트_계획서.md) 3-3 링크로 바꿨어요 (결정 732) |
| MISMATCH-127 | `Packages/manifest.json`의 `com.coplaydev.unity-mcp` (결정 216) | 개발 도구와 출시 앱 | 개발 도구인데 `MCPForUnity.Runtime` 어셈블리에 플랫폼 제한이 없어 출시 앱에도 들어갈 수 있어요. 실제 빌드로는 확인하지 않았어요. 출시 전에 빼는 것을 권해요 (제안, [`docs/빌드_배포_절차.md`](docs/빌드_배포_절차.md) 3-2) **오너가 정할 것** |
| MISMATCH-128 | 기획서 14장, 명세서 13장의 고지 문구 | 게임 안의 글자 | "게임 속 제도는 실제와 다를 수 있습니다" 문구를 게임 코드에서 찾지 못했어요. "(2026년 기준)"은 아기, 육아휴직, 부모급여에만 있어요 (기능 목록 AC-11) **해결** (2026-12-27, 결정 733): 안내 문구를 시작 화면, 설정, 집·예금·적금, 등록금, 아기 소식, 육아휴직에 넣었어요. 다른 제도의 기준일 표시는 없어요 |
| MISMATCH-129 | [`docs/기술설계_로드맵2단계.md`](docs/기술설계_로드맵2단계.md)의 나이 시계와 방치 수입 | `Scripts/Idle/` | `AgeClock`과 `IdleEngine`을 폴더 밖에서 쓰는 코드가 없어요. 지금 시간은 `TownLoop`과 `OfflineRun`이 맡아요. 지울지, 서버 시간을 붙일 때 쓸지는 정하지 않았어요 **오너가 정할 것** |
| MISMATCH-130 | 결정 225, [`docs/화면_명세.md`](docs/화면_명세.md) SCR-11 홈 버튼 | 매일 장치의 자리 | 문서는 홈의 버튼 줄이고 구현은 핸드폰 첫 화면의 [오늘의 업무 지시]예요. 홈은 씬에 저장되어 있어 Unity 없이 바꾸지 못했어요 (2026-12-27) **해결** (2026-12-27, 결정 757): 핸드폰에 둬요 |
| MISMATCH-131 | [`docs/MVP_수치초안_인생전체.md`](docs/MVP_수치초안_인생전체.md) 3-5 연차 | 연차의 실적 | 문서는 "하루 쓰면 그날 실적 0"인데 구현은 3일에 실적 −5예요. 하루하루의 실적이 따로 없어서 여행 칸의 값을 썼어요 (제안, 2026-12-27) **해결** (2026-12-27, 결정 758): 한 번에 실적 −5로 해요 |

---

## 8. 바꾸지 않은 것

- 기존 문서 7개의 이름과 위치 (내용은 2026-11-29에 9장처럼 고침)
- `tools/prototype_sim/sim.py`, `params_draft_v1.json`, `params_draft_v2.json` (새 파일만 더함)
- 기획서의 실제 제도 수치와 출처
- Unity 코드·씬·Prefab·에셋·설정: 오너가 올린 그대로 둠
- `Packages/`: 결정 216에 따라 MCP for Unity의 `#main`만 커밋 해시로 고치고 나머지는 그대로 둠

## 9. 이번 작업으로 바뀐 파일

| 파일 | 구분 |
|---|---|
| `CLAUDE.md`, `AGENTS.md`, `PLAN.md`, `DESIGN.md`, `PROJECT_PROFILE.md` | 새 파일 |
| `docs/INDEX.md`, `docs/WORKFLOW.md`, `docs/ROLES_AND_RESPONSIBILITIES.md`, `docs/리스크_관리.md`, `docs/templates/DOCUMENT_TEMPLATE.md`, `docs/개발_가이드.md`(2026-11-28 추가) | 새 파일 |
| `README.md` | 문서 표에 행 추가, "문서 관리" 절 추가 (기존 행은 그대로 둠) |
| `.gitignore` | 새 파일 (2026-11-28). Unity가 만드는 폴더·빌드 결과물·서명 키 제외. 프로젝트 위치가 정해지지 않아 경로를 고정하지 않음 |
| `docs/결정사항.md` | 4장 끝에 "로드맵 0단계 전에 정할 것 (Unity 프로젝트)" 표 추가 (2026-11-28). 결정 번호는 추가하지 않음 |

### 2026-11-29 (9차 결정과 개발 착수 문서)

| 파일 | 구분 |
|---|---|
| `docs/결정사항.md` | 9차 결정 72~86 추가, MISMATCH-006·007 수정 |
| `docs/인생방치_기획서_v3.md` | 결정 1~86 가운데 기획서와 관계있는 결정 반영 (머리말, 2, 4-1, 4-2, 5-2, 5-5, 5-7, 6-2, 6-7, 6-10, 7, 8, 12, 13-4, 13-5, 15, 18, 19장). 실제 제도 수치·출처는 그대로 |
| `docs/인생방치_개발명세서.md` | 머리말, 1장(화면·UI), 2·3장(편집기), 4장, 6-4(데이터 폴더·JSON) |
| `docs/기능_정리_필수_추가개선.md` | 머리말, 1장 수치, 1-7 데이터 폴더, 4장 안내 |
| `docs/맥_개발환경_구성.md` | 머리말, 3장 클론, 7장 Smart Merge 절차 |
| `docs/프로토타입_명세.md` | 머리말, 3장 링크, 10-2 칸 추가, 10-3·10-4 추가 |
| `docs/개발_가이드.md` | 9차 결정 반영, 4-7 추가, 13장 TBD 닫음, 출처 추가 |
| `docs/리스크_관리.md` | R-10 근거 추가, R-13 "처음 기획서 18장" 문구 |
| `docs/게임_흐름.md`, `docs/UI_UX_설계.md`, `docs/화면_명세.md`, `docs/기술설계_로드맵1단계.md`, `docs/MVP_수치초안_고교_취업.md` | 새 파일 |
| `tools/prototype_sim/sim_high.py`, `params_high_draft_v1.json`, `tools/data_export/*.py`, `data/prototype/*.json`, `.editorconfig` | 새 파일 |
| `documentation-starter/` | 삭제 (결정 84) |
| `README.md`, `CLAUDE.md`, `PLAN.md`, `DESIGN.md`, `docs/INDEX.md`, `docs/WORKFLOW.md`, `.gitignore`, 이 문서 | 현황에 맞춰 고침 |

### 2026-11-29 (10차 결정, 오너 확인 질문)

| 파일 | 구분 |
|---|---|
| `docs/결정사항.md` | 10차 결정 87~107 추가 |
| 기존 문서 7개 | 머리말에 "상태: Approved (결정 103)". 기획서 5-2·5-3·5-4·5-7·18장, 명세서 1장·5-1-1, 기능 정리 1-8에 10차 결정 반영 |
| `docs/MVP_수치초안_고교_취업.md`, `tools/prototype_sim/sim_high.py`, `params_high_draft_v2.json` | v2 (결정 87~94, 98). `sim_high.py`는 v1 파일로 돌리면 v1 결과가 그대로 나옴 |
| `docs/게임_흐름.md`, `docs/UI_UX_설계.md`, `docs/화면_명세.md`, `docs/기술설계_로드맵1단계.md`, `docs/개발_가이드.md` | 결정 91~102 반영, TBD 닫음, `NthLife.DataModels`(결정 100) |
| `docs/리스크_관리.md` | 확률·영향 초안(제안, 결정 106), R-13 대응(결정 107) |
| 관리 문서 | 상태 Approved (결정 104) |
| `docs/세션_답변_정리와_할_일.md` | 다른 세션이 `main`에 직접 추가한 작업 기록(커밋 `408b64c`). 작업 브랜치에 `main`을 병합하며 등록하고, 2장 할 일에 진행 상태를 표시함 |

### 2026-11-29 (11차 결정, 남은 항목 확인 질문)

| 파일 | 구분 |
|---|---|
| `docs/결정사항.md` | 11차 결정 108~116 추가 |
| `docs/MVP_수치초안_고교_취업.md`, `tools/prototype_sim/sim_high.py`, `params_high_draft_v3.json` | v3 (결정 108~111). v1·v2 파일로 돌리면 예전 결과가 그대로 나옴 |
| `data/prototype/schools.json`, `tools/data_export/convert_prototype.py`, `docs/프로토타입_명세.md` | 과학고 문구 (결정 112, MISMATCH-013 해결) |
| `docs/인생방치_기획서_v3.md`, `docs/인생방치_개발명세서.md` | 5-2·5-4·5-7, 5-1-1에 결정 110~112 반영 |
| `docs/화면_명세.md`, `docs/리스크_관리.md` | 결정 113~115 (카드 숫자, 리스크 확정, 프로토타입 문구) |
| `docs/세션_답변_정리와_할_일.md`, 관리 문서 | 진행 상태와 v3 명령 |

### 2026-11-29 (12차 결정, 계획 문서 점검 뒤)

| 파일 | 구분 |
|---|---|
| `docs/결정사항.md` | 12차 결정 117~120, 로드맵 0단계 진행(오너 보고) |
| `docs/MVP_수치초안_인생전체.md`, `tools/prototype_sim/life_calc.py`, `params_life_draft_v1.json` | 새 문서·스크립트 (결정 116, 120) |
| `docs/콘텐츠_목록.md`, `docs/저장_데이터_설계.md` | 새 문서 (모두 제안) |
| `docs/인생방치_개발명세서.md` | 12-1 예상 기간 (결정 118, 119) |
| `docs/MVP_수치초안_고교_취업.md` | 결정 117 반영, 9장 #7·#10 연결 (수치 변화 없음) |
| `docs/기술설계_로드맵1단계.md`, 이 문서 | 0단계 진행, MISMATCH-014 해결, MISMATCH-015·016 추가 |
| `docs/INDEX.md`, `README.md`, `CLAUDE.md`, `docs/세션_답변_정리와_할_일.md` | 새 문서 등록, 실행 명령 |

### 2026-11-29 (13차 결정, 새 문서 3개의 남은 항목 질문)

| 파일 | 구분 |
|---|---|
| `docs/결정사항.md` | 13차 결정 121~139, 2장에 MVP 범위 확대 표 |
| `docs/MVP_수치초안_인생전체.md`, `tools/prototype_sim/life_calc.py`, `params_life_draft_v2.json` | v2 (v1 파일과 결과는 그대로) |
| `docs/콘텐츠_목록.md`, `docs/저장_데이터_설계.md` | 0.2.0 (결정 134~139) |
| `docs/인생방치_개발명세서.md`, `docs/기능_정리_필수_추가개선.md` | 5-1-1·12장, 결정 번호 표시 |
| 이 문서, 관리 문서 | MISMATCH-015·016 해결, MISMATCH-017 추가, 등록 |

### 2026-11-29 (14차 결정, 로또·적금·대출·주식 확인 질문)

| 파일 | 구분 |
|---|---|
| `docs/결정사항.md` | 14차 결정 140~143 |
| `docs/MVP_수치초안_인생전체.md`, `docs/콘텐츠_목록.md`, `docs/저장_데이터_설계.md` | 0.3.0 (복권 5-2, 주식 이벤트 5-1, 문구, 세이브 필드) |
| `docs/인생방치_개발명세서.md`, `docs/기능_정리_필수_추가개선.md`, `docs/리스크_관리.md` | 5-1-1·12-1·13장, 결정 번호, R-04 |
| 이 문서, 관리 문서 | MISMATCH-017 보완, MISMATCH-018 추가, 등록 |

### 2026-11-29 (15차 결정, 정해야 할 것 질문)

| 파일 | 구분 |
|---|---|
| `docs/결정사항.md` | 15차 결정 144~155, 결정 26·123·132에 바뀐 점 표시 |
| `docs/MVP_수치초안_인생전체.md`, `tools/prototype_sim/life_calc.py`, `params_life_draft_v3.json` | v3 (v1·v2 파일과 결과는 그대로) |
| `docs/콘텐츠_목록.md`, `docs/저장_데이터_설계.md` | 0.4.0 (엔딩 7개, 노후 업적·필드) |
| `docs/인생방치_기획서_v3.md` | 13~15차 결정 반영 (결정 154, 바꿀 부분만) |
| `docs/인생방치_개발명세서.md`, `docs/기능_정리_필수_추가개선.md`, `docs/게임_흐름.md`, `docs/리스크_관리.md` | 5-1-1·12-1, 결정 번호, 100세 정산, R-04 상/상 |
| 이 문서, 관리 문서 | MISMATCH-017·018 해결, 등록 |

### 2026-11-29 (16차 결정, 다음 정할 항목 질문)

| 파일 | 구분 |
|---|---|
| `docs/결정사항.md` | 16차 결정 156~166 |
| `docs/MVP_수치초안_인생전체.md`, `docs/MVP_수치초안_고교_취업.md`, `docs/콘텐츠_목록.md`, `docs/저장_데이터_설계.md` | 결정 156~163 반영 (수치 파일·계산 결과는 그대로) |
| `docs/인생방치_개발명세서.md`, `docs/게임_흐름.md`, `docs/기능_정리_필수_추가개선.md` | 5-1-1, 정산·노후 줄 |
| 이 문서, 관리 문서 | MISMATCH-019 추가, 등록 |

### 2026-11-29 (MVP 화면 명세, 결정 166)

| 파일 | 구분 |
|---|---|
| `docs/화면_명세.md` | 11장 MVP 화면 추가 (0.4.0) |
| `docs/UI_UX_설계.md`, `docs/INDEX.md`, `README.md`, `docs/세션_답변_정리와_할_일.md` | MVP 화면 목록 안내, 등록 |

### 2026-11-29 (17차 결정, 남은 항목 질문)

| 파일 | 구분 |
|---|---|
| `docs/결정사항.md` | 17차 결정 167~176, 상표 검색이 막힌 것 기록 |
| `docs/인생방치_기획서_v3.md` | 16차 결정 반영 (결정 168, MISMATCH-019 해결) |
| `docs/MVP_수치초안_인생전체.md`, `docs/화면_명세.md` | 결정 167·169·170 |
| `docs/콘텐츠_목록.md`, `tools/content_gen/`, `data/mvp_draft/` | 문제 은행 180문항·면접 질문 30개 (결정 171) |
| 관리 문서 | 등록, CLAUDE.md 7장 스크립트 6개 |

### 2026-11-29 (프로토타입 C# 코드, 결정 174~176)

| 파일 | 구분 |
|---|---|
| `prototype_code/` | 새 C# 코드와 테스트, README (.NET 8에서 테스트 35개 통과, Unity에서는 아직 안 돌림) |
| `docs/기술설계_로드맵1단계.md` 9장, 관리 문서 | 진행 기록, 등록, CLAUDE.md 7장 |

### 2026-11-29 (오너가 정할 것 정리)

| 파일 | 구분 |
|---|---|
| 이 문서 | MISMATCH-020(PLAN.md 6단계), MISMATCH-021(새 내용 문서 개수) 기록 |
| `docs/결정사항.md`, 관리 문서 | 18차 결정 177~180(직장 방치 생산), 4장 "직장 방치 생산 세부", 결정 범위 1~180 |
| 명세서 5-1·5-1-1, `docs/화면_명세.md`(0.5.0, SCR-26), `docs/저장_데이터_설계.md`(0.5.0, `team`), `docs/게임_흐름.md`(0.2.2), `docs/MVP_수치초안_인생전체.md`(0.5.2), `docs/기능_정리_필수_추가개선.md`(1-8, 3장) | 18차 결정 177~180 반영 |

### 2026-11-29 (19차 결정, 남은 문서)

| 파일 | 구분 |
|---|---|
| `docs/결정사항.md` | 19차 결정 181~192, 4장(상표, 문제 은행, 6+6 출처) |
| `docs/프로토타입_결과.md` | 새 문서 (PROTOTYPE_RESULT 양식) |
| `PLAN.md`, `AGENTS.md`, `docs/WORKFLOW.md`, 이 문서 7-2 | 결정 181·182 (MISMATCH-020·021 해결) |
| `docs/인생방치_기획서_v3.md`, `CLAUDE.md` | 결정 184 (기획서 6-1·6-6·18·19장) |
| `docs/MVP_수치초안_인생전체.md`(0.5.3), 명세서 12-1, `docs/INDEX.md` 4-8 | 결정 192(제도 수치 웹 검색), 191(시작일), 188(USER_GUIDE) |
| `docs/INDEX.md`, `README.md`, `docs/세션_답변_정리와_할_일.md` | 등록, 질문 목록(2-8) |

### 2026-11-30 (20차 결정)

| 파일 | 구분 |
|---|---|
| `docs/결정사항.md` | 20차 결정 193~198, 4장(정년, 앱 이름, 6+6) |
| `docs/MVP_수치초안_인생전체.md`(0.5.4), `docs/리스크_관리.md`(0.2.4), `docs/콘텐츠_목록.md`(0.6.0) | 웹 검색 결과(2차 자료), 회사 이름, 문제 은행 v2, 대표 계산 예 |
| `tools/content_gen/make_question_bank.py`, `data/mvp_draft/exam_questions.json` | 문제 은행 v2 (결정 194) |
| `tools/prototype_sim/life_calc.py`, `params_life_draft_v4.json` | 대표 60세 뒤 계산 예 (결정 195, v1~v3 결과는 그대로) |
| `CLAUDE.md`, `docs/INDEX.md`, `docs/세션_답변_정리와_할_일.md` | 실행 명령·설명, 등록, 할 일 |

### 2026-11-30 (21차 결정)

| 파일 | 구분 |
|---|---|
| `docs/결정사항.md` | 21차 결정 199~205, 4장 앱 이름 상표 닫음 |
| `docs/기술설계_로드맵1단계.md` | 이름 변경 (이전 `docs/프로토타입_기술설계.md`, 결정 204). 저장소 안의 링크와 이름을 모두 고침 |
| `docs/기술설계_로드맵2단계.md` | 새 문서 (결정 205) |
| `docs/콘텐츠_목록.md`(0.6.1), `docs/리스크_관리.md`(0.2.5) | S사 큰별그룹(결정 200), R-02(결정 201) |
| `CLAUDE.md`, `README.md`, `docs/INDEX.md`, `docs/세션_답변_정리와_할_일.md` | 등록, 할 일 |

### 2026-11-30 (22·23차 결정, Unity 프로젝트)

| 파일 | 구분 |
|---|---|
| `Assets/`, `Packages/`, `ProjectSettings/` | 오너가 올린 Unity 프로젝트 (커밋 `4f04c47`, `64a56f2`, `fe32ad7`) |
| `NthLife/` | 사본 삭제 (결정 214) |
| `docs/결정사항.md` | 22차 206~210, 23차 211~215 |
| CLAUDE.md, README, `.gitignore`, 명세서 4장, 개발 가이드, 1단계 설계, 맥 문서 10장, 프로토타입 명세, `prototype_code/README.md`, INDEX, 세션 할 일, 이 문서 | `NthLife/…` 경로를 저장소 루트 기준으로 (결정 211) |

### 2026-11-30 (24차 결정, MCP 패키지를 더한 푸시)

| 파일 | 구분 |
|---|---|
| `Packages/manifest.json`, `Packages/packages-lock.json` | 오너가 MCP for Unity 패키지를 더함 (커밋 `1807b6d`). Claude Code가 `#main`을 `#81542a7e86292b5c4c21b1782c5af23b567f45ce`로 고정함 (결정 216) |
| `.gitignore` | 오너가 `.vscode/`를 더함 (커밋 `949b9e9`) |
| `docs/결정사항.md` | 24차 216~217, 4장 "로드맵 0단계 전에 정할 것" 메모 |
| INDEX, 개발 가이드 1장, 세션 할 일, 이 문서 | 결정 범위, MCP for Unity 행, MISMATCH-022 메모 |

### 2026-11-30 (25차 결정, Built-in 2D 다시 만들기)

| 파일 | 구분 |
|---|---|
| `Assets/`, `Packages/`, `ProjectSettings/` | Built-in 2D 템플릿 프로젝트로 바꿈. MCP for Unity 줄을 다시 넣고 세로 고정·`com.sw.nthlife` 설정 (결정 219) |
| `Assets/_Project/Scripts/`, `Assets/_Project/Tests/EditMode/`, `Assets/_Project/Data/Prototype/` | `prototype_code/`에서 복사, JSON 내보냄. `.meta`는 Unity 배치 실행으로 만듦 |
| `docs/결정사항.md` | 25차 218~219, 4장 "로드맵 0단계 전에 정할 것" 메모 |
| CLAUDE.md, INDEX, 개발 가이드 8장, 세션 할 일, `prototype_code/README.md`, 이 문서 | 결정 범위, MISMATCH-022 해결, Unity 테스트 결과 |

### 2026-12-01 (28차 결정, 면접·시험 등급)

| 파일 | 내용 |
|---|---|
| `docs/면접_시험_등급_설계.md`, `docs/quiz_bank/` | 새 설계 문서(오너 승인), 문제 은행 v1 508문항 |
| `docs/결정사항.md` | 28차 결정 246~269 |
| `tools/content_gen/build_quiz_bank.py`, `data/quiz_bank/v1/` | 새 변환 스크립트와 JSON |
| `tools/prototype_sim/sim_high.py`, `life_calc.py`, `params_high_draft_v4.json`, `params_life_draft_v5.json` | 새 규칙과 수치 파일 (옛 파일 출력은 그대로) |
| MVP 수치 초안 2개, 콘텐츠 목록, 화면 명세, 명세서 5-1-1, 저장 데이터 설계, 화면 시안 기록, INDEX, README, 이 문서 | 결정 반영 |
| `tools/figma_screens/code.js` | 화면 10개 추가, 4개 개정 (Figma 실행은 확인 필요) |

### 2026-12-05 (38차 결정, 쿼터뷰 도트 그림)

| 파일 | 내용 |
|---|---|
| `Assets/_Project/Scripts/UI/Pixel/` (새 폴더 11개 파일), `Editor/PixelPreview.cs` | 도트 캔버스·캐릭터·장면·상자 그림 코드, 미리보기 메뉴 |
| `Scripts/UI/Kit/CharacterRig.cs`, `CharacterPose.cs`, `TownMap.cs`, `UiFactory.cs`, `UiTheme.cs`, `Editor/PrototypeSceneBuilder.cs` | 도트 방식으로 교체, 정수 확대, 깊이 정렬, 도트 상자·팔레트 |
| `Assets/_Project/Art/UI/PixelPanel.png`, `Scenes/Main.unity` | 새 상자 그림 에셋, 씬 다시 만듦 |
| `Tests/EditModeUI/PixelArtTests.cs`(새 16개), `CharacterViewTests.cs`, `TownMapTests.cs` | 도트 방식에 맞게 고침, 결정 307 걸음 테스트 1개 추가. Unity Edit Mode 223개 통과 |
| `docs/결정사항.md`, `docs/아트_가이드.md`, 이 문서 | 38차 결정 305·306, 아트 가이드 7-8, MISMATCH-033 |

### 2026-12-05 (결정 308, 장소 예약·하루 시계·취침)

| 파일 | 내용 |
|---|---|
| `Scripts/Life/GameClock.cs`(새), `Life/TownLoop.cs` | 하루 시계, 장소 예약(`Queued`, `SlotLocked`), `GoToBed`, `ClockMinutes` |
| `Scripts/UI/PrototypeGameController.cs`, `Kit/TownMap.cs`, `Presentation/UiText.cs` | 예약 처리, 취침 흐름, 시계·밤 그림자, 예약 장소 표시, 용돈 글자 |
| `Tests/EditMode/TownLoopTests.cs`, `GameClockTests.cs`(새) | 예약·시계 테스트, 옛 "이동하면 타이머 초기화" 테스트 교체. Unity Edit Mode 238개 통과. 결정 309(`TimeOfDay.cs`, 잠 건너뛰기 버튼, 테스트 11개 추가)로 249개 통과 |
| `docs/결정사항.md`, `docs/마을_방치_화면_설계.md`, 이 문서 | 결정 308, 4장 이동 규칙, MISMATCH-034 |

### 2026-12-05 (결정 310·311, 하단 버튼 6개와 놀러가기, 캐릭터 얼굴)

| 파일 | 내용 |
|---|---|
| `Scripts/Life/Places.cs`, `Outings.cs`(새), `ChoiceSystem.cs`, `SchoolLifeSession.cs`, `TownLoop.cs` | `Place` 6개, 선택지 배정, 거리 건물 번호(`StopOf`), 놀러가기 초안 8개, `CanDoAt`(돈이 모자라면 `Tap`이 false) |
| `Scripts/UI/Pixel/PixelScenes.Outings.cs`(새), `PixelScenes.Street.cs`, `PixelScenes.cs` | 놀이동산 입구 건물, 놀이공원·오락실·영화관·카페 장면 그림, 거리 건물을 잘라 만든 버튼 그림 `StopIcon` |
| `Scripts/UI/Kit/TownMap.cs`, `PrototypeGameController.cs`, `Presentation/UiText.cs`, `Editor/PixelPreview.cs` | 버튼 6개·무료/유료/돈 부족 표시, 안내 줄(`SetHint`), 놀러가기 장면(`SetVenue`), 회사·자물쇠 제거. **씬에 직렬화된 필드가 늘어서 메뉴 "프로토타입 화면 만들기 (Main 씬)"으로 씬을 다시 만들어야 함** |
| `Scripts/UI/Pixel/PixelFigure.Head.cs` | 큰 눈(3×4, 하이라이트 둘), 볼터치, 삐죽 앞머리, 정수리 머리 한 가닥, 머리 윤기 |
| `Tests/EditMode/PlacesTests.cs`(새), `TownLoopTests.cs`, `Tests/EditModeUI/TownMapTests.cs` | 선택지 배정·놀러가기 초안·돈 부족 테스트, 회사 테스트 교체. Unity Edit Mode 269개 통과 |
| `docs/결정사항.md`, `docs/마을_방치_화면_설계.md`, 이 문서 | 결정 310·311, 장소 표·화면 그림, MISMATCH-035 |

---

## 10. 조사 기록

| 조사일 | 범위 | 조사자 | 결과 |
|---|---|---|---|
| 2026-11-28 | 저장소 전체 (`main`, `85f6a2f`) | Claude Code | Unity 프로젝트 없음. 기존 문서 6개 전체와 시뮬레이터를 읽고 실행해 수치 초안과 일치함을 확인. 불일치 8건 기록 |
| 2026-11-28 | `tools/prototype_sim/` 수치 파일 형식 | Claude Code | 프로토타입 명세 10장과 형식이 다름을 확인해 MISMATCH-009 추가 |
| 2026-11-28 | 병합 `c5abed9`로 들어온 변경 (`docs/맥_개발환경_구성.md`, `README.md`, `sim.py` 주석) | Claude Code | MISMATCH-001·002 해결 확인, 새 문서 전체를 읽고 MISMATCH-010·011 추가. 병합 뒤 시뮬레이터 결과가 수치 초안 8장과 같음을 확인 |
| 2026-11-29 | 저장소 전체 (`1790946`에서 시작, 작업 뒤 상태로 3장 갱신) | Claude Code | 문서 18개 전체를 다시 읽음. Unity 파일 없음 다시 확인. `sim.py` 결과 변화 없음. MISMATCH-003~012 해결 |

## 11. 변경 이력

| 버전 | 날짜 | 변경자 역할 | 내용 |
|---|---|---|---|
| 0.1.0 | 2026-11-28 | Claude Code | 최초 조사 결과 작성 |
| 0.1.1 | 2026-11-28 | Claude Code | MISMATCH-009 (시뮬레이터 수치 파일 형식) 추가 |
| 0.1.2 | 2026-11-28 | Claude Code | 병합 `c5abed9` 반영: 맥 개발 환경 문서 등록, MISMATCH-001·002 해결 표시, MISMATCH-010·011 추가, `documentation-starter/` 커밋 상태 갱신 |
| 0.1.3 | 2026-11-28 | Claude Code | Unity Hub에서 폴더를 열지 못한 일을 OPEN-001에 기록, OPEN-001·002를 결정사항.md 4장 새 표와 연결, `.gitignore` 추가를 9장에 기록 |
| 0.1.4 | 2026-11-28 | Claude Code | 8차 결정 68~71 반영: 2장 기본 정보에 프로젝트 위치·렌더링·Git LFS 행 추가, OPEN-001·002에 결정 결과 기록 |
| 0.1.5 | 2026-11-28 | Claude Code | 9장에 `docs/개발_가이드.md` 추가 |
| 0.1.6 | 2026-11-28 | Claude Code | MISMATCH-012 (명세서 4장과 6-4의 데이터 폴더 차이) 추가, 4장 데이터 행 수정 |
| 0.2.0 | 2026-11-29 | Claude Code | 9차 결정 반영: 1~6장 현황, OPEN-001·002·005 해결, MISMATCH-003~012 해결 표시, 8·9·10장 갱신 |
| 0.2.1 | 2026-11-29 | Claude Code | 10차 결정 반영: OPEN-003·004 해결, 5장 상태, 3장 v2 수치 파일, 9장 |
| 0.2.2 | 2026-11-29 | Claude Code | MISMATCH-013 (과학고 결과 문구의 의대) 추가 |
| 0.2.3 | 2026-11-29 | Claude Code | `main` 병합으로 들어온 `세션_답변_정리와_할_일.md` 등록 (3장, 9장) |
| 0.2.4 | 2026-11-29 | Claude Code | 11차 결정 반영: MISMATCH-013 해결, 3장 v3 수치 파일, 9장 |
| 0.2.5 | 2026-11-29 | Claude Code | MISMATCH-014 (결정 109 보기 설명과 v3 영역 비중) 추가 |
| 0.2.6 | 2026-11-29 | Claude Code | 12차 결정 반영: 0단계 진행(오너 보고), MISMATCH-014 해결, MISMATCH-015·016 추가, 3장 새 문서·스크립트, 9장 |
| 0.2.7 | 2026-11-29 | Claude Code | 13차 결정 반영: MISMATCH-015·016 해결, MISMATCH-017 추가, 3장 v2 수치 파일, 9장 |
| 0.2.8 | 2026-11-29 | Claude Code | 14차 결정 반영: MISMATCH-017 보완, MISMATCH-018 추가, 9장 |
| 0.2.9 | 2026-11-29 | Claude Code | 15차 결정 반영: MISMATCH-017·018 해결(결정 154), 3장 v3 수치 파일, 9장 |
| 0.3.0 | 2026-11-29 | Claude Code | 16차 결정 반영: MISMATCH-019 추가, 9장 |
| 0.3.1 | 2026-11-29 | Claude Code | 9장에 MVP 화면 명세 작업 추가 |
| 0.3.2 | 2026-11-29 | Claude Code | 17차 결정 반영: MISMATCH-019 해결, 3장 트리(content_gen, mvp_draft), 9장 |
| 0.3.3 | 2026-11-29 | Claude Code | `prototype_code/` 추가 (3장 트리, 9장) |
| 0.3.4 | 2026-11-29 | Claude Code | MISMATCH-020·021 기록 (7-2, 9장), 18차 결정 범위 (5장, 9장) |
| 0.3.5 | 2026-11-29 | Claude Code | 18차 결정 반영 파일 기록 (9장) |
| 0.3.6 | 2026-11-29 | Claude Code | 19차 결정: MISMATCH-020·021 해결, `프로토타입_결과.md` (1장, 3장 트리, 5장, 7-2, 9장) |
| 0.3.7 | 2026-11-30 | Claude Code | 20차 결정 반영 파일 기록 (5장, 9장), 3장 트리(`params_life_draft_v4.json`) |
| 0.3.8 | 2026-11-30 | Claude Code | 21차 결정: 기술 설계 문서 이름 변경(결정 204), 로드맵 2단계 문서(1장, 3장 트리, 5장, 9장) |
| 0.3.9 | 2026-11-30 | Claude Code | 22차 결정: 0단계 진행 상황(1장), 결정 범위(5장) |
| 0.4.0 | 2026-11-30 | Claude Code | 23차 결정: Unity 프로젝트를 저장소 루트에 둠(1장, 2장 표, 3장 트리), MISMATCH-022, OPEN-001·002 갱신, 9장 |
| 0.4.1 | 2026-11-30 | Claude Code | 24차 결정: MCP for Unity 고정(2장 표, 8장), 두 번째 푸시 뒤에도 URP(1장, MISMATCH-022), 9장 |
| 0.4.2 | 2026-11-30 | Claude Code | 25차 결정: Built-in 2D 다시 만듦(1장, 2장 표, 3장 트리), 4장 Unity 구성, MISMATCH-022 해결, 9장 |
| 0.4.3 | 2026-12-01 | Claude Code | 26차 결정: 결정 범위 1~223(3장 트리), MISMATCH-023 기록(7-2) |
| 0.4.4 | 2026-12-01 | Claude Code | 27차 결정: 결정 범위 1~245(3장 트리), MISMATCH-024 기록(7-2) |
| 0.4.5 | 2026-12-01 | Claude Code | 28차 결정: 1장 개수, 3장 트리(결정 1~269, 문제 은행, 새 스크립트·수치 파일), MISMATCH-025~027 (7-2), 9장 |
| 0.4.6 | 2026-12-01 | Claude Code | 29차 결정: 결정 범위 1~270 (3장 트리) |
| 0.4.7 | 2026-12-01 | Claude Code | 30차 결정: 결정 범위 1~273 (3장 트리) |
| 0.4.8 | 2026-12-01 | Claude Code | 결정 274: 결정 범위 1~274 (3장 트리) |
| 0.4.9 | 2026-12-01 | Claude Code | 31차 결정: 결정 범위 1~276 (3장 트리) |
| 0.4.10 | 2026-12-01 | Claude Code | 결정 277·278: 결정 범위 1~278 (3장 트리) |
| 0.4.12 | 2026-12-02 | Claude Code | MISMATCH-026 해결: CLAUDE.md 7장 갱신 |
| 0.4.11 | 2026-12-02 | Claude Code | 34차 결정 291~294: Git LFS 사용 (2장), 결정 범위 1~294 |
| 0.4.13 | 2026-12-02 | Claude Code | MISMATCH-028 기록 (7-2, 스프라이트 파이프라인 인수인계 vs 결정 277·283) |
| 0.4.14 | 2026-12-04 | Claude Code | 36차 결정 297~301: 결정 범위 1~301 (3장 트리), MISMATCH-029~031 기록 (7-2) |
| 0.4.15 | 2026-12-05 | Claude Code | 37차 결정 302·303: 캐릭터 3D, 결정 범위 1~303, MISMATCH-032 기록 (7-2) |
| 0.4.16 | 2026-12-05 | Claude Code | 결정 304: 3D 캐릭터를 동물의 숲 느낌으로, 결정 범위 1~304 |
| 0.4.17 | 2026-12-05 | Claude Code | 38차 결정 305·306: 쿼터뷰 도트 그림, 결정 범위 1~306, MISMATCH-033 기록 (7-2), 9장 변경 파일 |
| 0.4.18 | 2026-12-05 | Claude Code | 결정 307: 마을 화면 확대·걸음 보완, 결정 범위 1~307 |
| 0.4.19 | 2026-12-05 | Claude Code | 결정 308: 장소 예약·하루 시계·취침·용돈 표시, 결정 범위 1~308, MISMATCH-034 기록 (7-2) |
| 0.4.20 | 2026-12-05 | Claude Code | 결정 309: 잠 건너뛰기, 시간대별 장면 빛깔, 결정 범위 1~309 |
| 0.4.21 | 2026-12-05 | Claude Code | 결정 310·311: 하단 버튼 6개(집 쉬기·집 공부·학교·학원·밖 놀기·놀러가기), 돈 부족 표시, 다음 항목 안내 줄, 놀러가기 장소 4곳과 초안 선택지, 캐릭터 얼굴 다듬기, 결정 범위 1~311, MISMATCH-035 |
| 0.4.22 | 2026-12-05 | Claude Code | `생애_스토리보드.md` 등록, MISMATCH-036 기록 (7-2) |
| 0.4.23 | 2026-12-05 | Claude Code | 결정 312·313: 여름방학에 학교 쉼, 하루 시계 07~19시, 칸 15초·쉬는 시간 3초, 결정 범위 1~313 |
| 0.4.24 | 2026-12-05 | Claude Code | 결정 314: 초·중 제거·고1 시작·학교 직접 고르기(C안), 스토리보드 0.3.0, MISMATCH-037, 결정 범위 1~314 |
| 0.4.25 | 2026-12-05 | Claude Code | 결정 315: 고1 시작을 데이터(`data/prototype_high/`, `convert_high.py`)·세션·화면에 반영, 입학률 통계 테스트 삭제, MISMATCH-035·037 갱신, 결정 범위 1~315 |
| 0.4.26 | 2026-12-05 | Claude Code | 결정 316: 학교별 입학금(시작 돈에서 한 번)·능력치 상승률, 영재고 신설, 시작 보너스 +20 삭제, 결정 범위 1~316 |
| 0.4.27 | 2026-12-05 | Claude Code | 결정 317: 수능·대학 입학 구현(진로 성향·수능 자동 계산·대학 지원·재수·입학 결과), 등급 컷 재조정, 결정 범위 1~317, MISMATCH-038 |
| 0.4.28 | 2026-12-05 | Claude Code | 결정 318~322: 병역 필수(입사 전), 휴학·어학·워홀·유학 선택, 알바 대학생 한정, 학자금 연 1회 상환, 가족 이벤트 대학 입학부터 (문서만, 구현은 아직) |
| 0.4.29 | 2026-12-05 | Claude Code | `docs/대학_4년_설계.md` 신설(Draft), 결정 323~326(대학 중 가족은 연애·이별까지, 휴학 2번, 장소 버튼 재사용, 대학 알바 100만 원), 결정 범위 1~326 |
| 0.4.30 | 2026-12-05 | Claude Code | 결정 327: 대학 4년 구현(휴학·등록금·학자금 장부·병역·연애·이별, 화면 SCR-32~34·POP-19), 설계 0.2.0, 결정 범위 1~327, MISMATCH-039~041 기록 (7-2) |
| 0.4.31 | 2026-12-05 | Claude Code | `docs/취업_설계.md` 신설(Draft), 결정 328(취업 준비 해, 면접 스터디·정장·인턴·코딩 테스트 연습, 진로별 연습), 결정 범위 1~328 |
| 0.4.32 | 2026-12-05 | Claude Code | 결정 329: 하루 흐름(달력 날짜가 매일 올라감, 날마다 쌓기, 말풍선 이벤트 눌러서 +1, 건너뛰기 삭제와 1x/2x/4x 배속, 한 해짜리 기간도 하루씩), 마을_방치_화면_설계의 결정 308·309·312·313 시계·칸 길이 부분에 취소선, 결정 범위 1~329 |
| 0.4.33 | 2026-12-06 | Claude Code | 결정 330: 취업 구현(진로·취준 해·지원 시즌·코딩 테스트·면접·입사, 병역은 해 시작에서만 하루씩, 졸업 버튼 병역 전 허용), `취업_설계.md` 0.2.0, 화면 명세 0.12.0, 결정 범위 1~330, MISMATCH-041 이어 적기와 MISMATCH-042·043 기록 (7-2), OPEN-007 (7-1) |
| 0.4.34 | 2026-12-07 | Claude Code | 스토리보드 기반 사용자 테스트(tester-004)에서 찾은 문서·구현 불일치 MISMATCH-044~047 기록 (7-2) |
| 0.4.35 | 2026-12-07 | Claude Code | 어른 시기 스토리보드(결정 332)와 화면 명세의 차이 MISMATCH-048 기록 (7-2) |
| 0.4.36 | 2026-12-08 | Claude Code | 직장 뼈대 구현(feature/work-skeleton): MISMATCH-041에 직장 코드 미동기화 이어 적기, 고졸 [공부]와 진로 능력치 차이 MISMATCH-049, 돈 `int` 최댓값 MISMATCH-050 기록 (7-2) |
| 0.4.37 | 2026-12-08 | Claude Code | 직장 말풍선 구현(feature/work-events): MISMATCH-041에 직장 말풍선 코드 미동기화 이어 적기 (7-2) |
| 0.4.38 | 2026-12-09 | Claude Code | 달력 개편(feature/calendar-4slots, 결정 385·387~404): MISMATCH-041에 달력 개편 코드 미동기화 이어 적기, `sim.py`·`verify_prototype.py`·`data/prototype/`의 3칸 MISMATCH-051, 한 판 플레이 시간 MISMATCH-052 기록 (7-2) |
| 0.4.39 | 2026-12-09 | Claude Code | 달력 개편 최종 리뷰: MISMATCH-052에 쉬는 시간 포함 약 2시간 31분을 더함, MISMATCH-041에 결정 405·406 코드 미동기화 이어 적기 (7-2) |
| 0.4.40 | 2026-12-09 | Claude Code | 직장 후속 구현(feature/work-followups, 결정 355·356·360): MISMATCH-049·050 코드 반영함 표시, MISMATCH-041에 직장 후속 코드 미동기화와 WU-02 테스트 안내 이어 적기 (7-2) |
| 0.4.41 | 2026-12-09 | Claude Code | 승진 시험 구현(feature/promotion, WU-02): MISMATCH-041의 WU-02 테스트 안내를 바꿈 표시로 고치고 승진 시험 코드 미동기화 이어 적기, 콘텐츠 목록 3-1 "1문항 20초"와 결정 344 MISMATCH-053 기록 (7-2) |
| 0.4.42 | 2026-12-09 | Claude Code | 개발자 특화 구현(feature/developer, WU-04): MISMATCH-041에 개발자 특화 코드 미동기화 이어 적기 (7-2) |
| 0.4.43 | 2026-12-09 | Claude Code | 이직·사직·휴직 구현(feature/job-change, WU-03): MISMATCH-041에 이직·휴직 코드 미동기화 이어 적기, 스토리보드 SB-07-4 사직 경고 "한 회사에서 60세까지"와 결정 345가 다른 점 MISMATCH-054 기록 (7-2) |
| 0.4.44 | 2026-12-10 | Claude Code | 주말 출근 구현(feature/weekend-work, WU-05 묶음 A): MISMATCH-041에 주말 출근 코드 미동기화 이어 적기, 토·일 판정 "서버 시간"과 결정 358 "기기 날짜"가 다른 점 MISMATCH-055, 커피 "그날만" 읽기 MISMATCH-056 기록 (7-2) |
| 0.4.45 | 2026-12-10 | Claude Code | 주말 출근 브랜치 전체 리뷰 반영: MISMATCH-055 근거에 화면 명세 11-9 수용 기준 "서버 날짜" 더함, 스토리보드 SB-07-6 "[팀] 안, 현실 토·일에만 보임"과 결정 375·419 "회사 카드에 매일 보임"이 다른 점 MISMATCH-057 기록 (7-2) |
| 0.4.46 | 2026-12-10 | Claude Code | [돈] 메뉴 구현(feature/money-menu, WU-06·08·09): MISMATCH-041에 돈 메뉴 코드 미동기화 이어 적기, 인생 초안 5장 "주가 연 평균 +6%"와 "−30~+40% 균등"(평균 +5%)이 다른 점 MISMATCH-058 기록 (7-2) |
| 0.4.47 | 2026-12-10 | Claude Code | [돈] 메뉴 최종 리뷰 반영: 신문 힌트 글자 "내년"과 코드가 보여 주는 올해 힌트(폭락 해에도 나옴)가 다른 점 MISMATCH-059 기록 (7-2) |
| 0.4.48 | 2026-12-10 | Claude Code | 어른 메뉴 구현(feature/adult-menu, WU-18): MISMATCH-041에 어른 메뉴 코드 미동기화 이어 적기, 저장 설계 7장 "JsonUtility 없는 필드 확인 필요"가 `MissingFieldsDefault` 통과로 확인된 점 MISMATCH-060 기록 (7-2) |
| 0.4.49 | 2026-12-10 | Claude Code | 어른 메뉴 최종 리뷰 반영(결정 425·426): 직장 말풍선 계획 E3·저장 설계 4-2 settings 목록이 코드(놓친 야근 설정 저장)와 다른 점, 저장 설계 7장 "읽기 실패 → 백업"과 결정 425(읽지 못하면 백업·새 시작 없이 저장 막음)가 다른 점 MISMATCH-061 기록 (7-2) |
| 0.4.50 | 2026-12-10 | Claude Code | 출석·업적·칭호 구현(feature/attendance, WU-17): MISMATCH-041에 출석·업적 코드 미동기화 이어 적기, 칭호 4개(구현항목)와 6개(콘텐츠 목록) MISMATCH-062, ACH-04 연차 장인을 켜는 WU 없음 MISMATCH-063, 학교·취준 HUD 칩 줄이 칭호 없이도 넘치는 기존 한계 MISMATCH-064, 칭호 자리가 화면 명세·계획 글자(시간 칩 앞)와 결정 427(칩 줄 아래)로 다른 점 MISMATCH-065 기록 (7-2) |
| 0.4.51 | 2026-12-10 | Claude Code | 판 저장 Task 5b(feature/life-save, WU-20 ①): 스토리보드 P-21·TBD-013(열림)·직장 뼈대 설계 2장과 결정 357·382~384·판 저장 구현이 다른 점 MISMATCH-066, `prototype_code` `SaveData.cs` 미동기화와 `dotnet` 없음 MISMATCH-067 |
| 0.4.52 | 2026-12-10 | Claude Code | MISMATCH-066에 결정 432(P-21·TBD-013은 WU-20 ② 뒤 닫음)를 적음 |
| 0.4.53 | 2026-12-11 | Claude Code | 결정 433·444의 [이 판 포기하기]가 어른 메뉴 계획·화면 명세에 없는 점 MISMATCH-068 |
| 0.4.54 | 2026-12-11 | Claude Code | MISMATCH-068 해결(어른 메뉴 계획 M12, 화면 명세 11-9에 [이 판 포기하기]), 오프라인 구현이 계획과 다른 두 점 MISMATCH-069(요약과 멈춘 곳 화면 순서)·070(결과 화면 앞 멈춤) 기록 (7-2) |
| 0.4.55 | 2026-12-11 | Claude Code | 알림 대기열 구현(feature/alert-queue, WU-19): 스토리보드 SB-07 멈춤 팝업 차례 줄과 구현 차례가 다른 점 MISMATCH-071, "칸마다 하나씩"의 읽기 MISMATCH-072, 결정 349의 "다음 해에 이어짐"과 소문 예외 MISMATCH-073 기록 (7-2) |
| 0.4.56 | 2026-12-11 | Claude Code | WU-19 최종 리뷰 반영: MISMATCH-071·072의 스토리보드 인용을 "어른 시기 설계 기준 '사건을 알리는 세 단계'(240행)"로 바로잡음 (7-2) |
| 0.4.57 | 2026-12-11 | Claude Code | 주거 묶음 A 구현(feature/housing-a, WU-07): MISMATCH-041에 주거 코드 미동기화 이어 적기, 저장 설계 `loans[]`와 `housing.home_loan` MISMATCH-074, 쉬기 회복 덤의 계획 글자와 코드 MISMATCH-075 기록 (7-2) |
| 0.4.58 | 2026-12-12 | Claude Code | 주거 묶음 B 구현(feature/housing-b, WU-07): MISMATCH-074를 구현 위치(`HousingSaveData`의 평평한 대출 칸)로 갱신, MISMATCH-041에 주거 묶음 B 코드 미동기화 이어 적기 (7-2) |
| 0.4.59 | 2026-12-12 | Claude Code | WU-07 구현 뒤 오너 확인 68차 결정 465~468 반영: MISMATCH-075에 결정 467(쉬기 덤을 한 해 4칸에 나눠 주는 코드 쪽 유지) 이어 적기 (7-2) |
| 0.4.60 | 2026-12-12 | Claude Code | WU-10 묶음 A 구현(feature/family-a, 결정 475~477): MISMATCH-041에 가족 코드 미동기화 이어 적기, 계획과 구현이 다른 점 MISMATCH-076~079 기록 (7-2) |
| 0.4.61 | 2026-12-12 | Claude Code | WU-11·12 묶음 B 구현(feature/family-b, 결정 482~485): MISMATCH-041에 가족 묶음 B 코드 미동기화 이어 적기, 계획·스토리보드·화면 명세와 구현이 다른 점 MISMATCH-080~082 기록 (7-2) |
| 0.4.62 | 2026-12-13 | Claude Code | WU-13~16 계획(72차 결정 487~495) 뒤 7-2에 MISMATCH-083(노후 3칸과 달력 4칸)·084(ACH-18 글자)·085(SCR-19·20의 씬) 추가 |
| 0.4.63 | 2026-12-13 | Claude Code | WU-13·14 묶음 A 구현(feature/ending-a, 73차 결정 496~507): 7-2 MISMATCH-041·084에 이어 적기(콘텐츠 목록 ACH-18 0.7.2 반영), 화면 명세·게임 흐름·구현 계획과 구현이 다른 점 MISMATCH-086~088 기록 |
| 0.4.64 | 2026-12-13 | Claude Code | WU-13·14 묶음 A 최종 리뷰 반영(결정 508, `d5bb7c7`): 7-2 MISMATCH-084 해결 |
| 0.4.65 | 2026-12-14 | Claude Code | WU-15·16 묶음 B 구현(feature/ending-b, 74차 결정 509·510): 7-2 MISMATCH-041·085·088에 이어 적기 |
| 0.4.66 | 2026-12-14 | Claude Code | D-20 시뮬레이션: `life_calc.py` v6, `params_life_draft_v6.json` (3장 트리, 결정 512·513) |
| 0.4.67 | 2026-12-14 | Claude Code | `prototype_code/`를 지움 (결정 524): 3장 트리에서 뺌, 7-2 MISMATCH-031·034·041·067 해결, 035에 이어 적기 |
| 0.4.68 | 2026-12-14 | Claude Code | 77차 결정 519~524 반영: 7-2 MISMATCH-063·086에 이어 적기 |
| 0.4.69 | 2026-12-16 | Claude Code | 노후 생활비 묶음 A 구현(feature/old-age-living-a, 결정 529·531·532): 7-2에 MISMATCH-089(생활비로 돈이 마이너스가 되고 대출·즉시 종료는 묶음 B)·090(노후 카드 머리 한 줄 늘어남, 8px 한계) 기록 |
| 0.4.70 | 2026-12-16 | Claude Code | 80차 결정 538 반영: 7-2에 MISMATCH-091(은퇴한 판의 큰 마이너스 돈 칩이 가장 작은 화면에서 2~13px 잘림, 묶음 B 뒤 다시 확인) 기록 |
| 0.4.71 | 2026-12-16 | Claude Code | 노후 생활비 묶음 B 구현(feature/old-age-living-b, 결정 539~543): 7-2 MISMATCH-089(일부 해결)·091에 묶음 B 뒤 상태를 이어 적고, MISMATCH-092(마감 달 카드 없음과 마이너스 허용)·093(노후 두 번째 0은 조기 종료가 아니라 환생석 두 배)·094(월급 글자에 생활비 대출 납입이 안 보임)·095(대출 금액에 월 납입이 안 들어 있는 밸런스)·096([돈 관리]에 먼저 갚기 줄 없음) 기록 |
| 0.4.72 | 2026-12-16 | Claude Code | 노후 마감 달이 실제 월급날에 끝나는 코드(`c702900`)에 맞춰 7-2 MISMATCH-089·092를 고침(결정 543). 결정 541 틈은 시험으로 고정됨 |
| 0.4.73 | 2026-12-16 | Claude Code | 묶음 B 최종 리뷰 지적 반영(결정 535·541·543): 7-2 MISMATCH-095를 더 분명히 쓰고 MISMATCH-097(노후 어림이 주택 상환을 뺌)~101(합친 대출 납입, 사직·취준 해의 멈춤, 직장 카드 기간 글자, 묶음 끝 나이) 기록 |
| 0.4.74 | 2026-12-18 | Claude Code | 노후 생활비 후속 묶음 C-1 구현(feature/old-age-living-c, 결정 545·547·551·552): 7-2 MISMATCH-092·093·097·098 해결, 095는 밸런스 메모(결정 552 수치)로, 089의 노후 어림 줄에 결정 547 뒤 상태를 이어 적음. 3장 트리에 `living_loan_calc.py` |
| 0.4.75 | 2026-12-18 | Claude Code | 노후 생활비 후속 묶음 C-2 구현(feature/old-age-living-c2, 결정 544·548~550·553): 7-2 MISMATCH-094·096·099·100·101 해결, 089에 C-2 뒤 상태를 이어 적음(095는 그대로 열어 둠). 직접 플레이는 안 함 |
| 0.4.76 | 2026-12-19 | Claude Code | PR #48(C-1)·#49(C-2) 머지(`main` `711ac4d`, 2026-12-18) 반영. 7-2 MISMATCH-092~101의 해결 표시는 0.4.74·0.4.75에서 이미 고쳐 둠. 아직 열린 것: 089(일부)·093(스토리보드 한 줄)·095(밸런스 메모). 직접 플레이는 안 함 |
| 0.4.77 | 2026-12-19 | Claude Code | 노후 생활비 정리 구현(feature/old-age-living-cleanup, 결정 555~557): 7-2에 MISMATCH-102(월급 글자 넷이 360×640을 넘음, 화면은 안 고침) 기록. 직접 플레이는 안 함 |
| 0.4.78 | 2026-12-19 | Claude Code | 월급 글자 넷 두 줄 나누기 구현(feature/old-age-pay-float-two-lines, 결정 558): 7-2 MISMATCH-102를 해결로 표시. 직접 플레이는 안 함 |
| 0.4.79 | 2026-12-19 | Claude Code | PR #52 머지 반영(`main` `aa13122`): MISMATCH-102 해결을 머지 상태로. 직접 플레이는 안 함 |
| 0.4.80 | 2026-12-19 | Claude Code | WU-05 나머지(팀·부서·장비) 계획 작성(결정 561~568): 7-2에 MISMATCH-103([팀] 버튼 자리). 코드는 안 바꿈 |
| 0.4.81 | 2026-12-19 | Claude Code | WU-05 팀·부서·장비 묶음 A 구현(결정 569·570, 87차): 7-2 MISMATCH-103 해결 표시(구현함, 직접 확인 안 함) |
| 0.4.82 | 2026-12-19 | Claude Code | WU-05 묶음 A 최종 리뷰 반영(결정 571): 7-2 MISMATCH-103 ID 칸에 (해결) 표시, 문구는 PR 예정으로 |
| 0.4.83 | 2026-12-19 | Claude Code | WU-05 묶음 B 구현(결정 572·577, feature/work-team-b, 푸시·PR 전, 직접 확인 안 함)과 미뤄 둔 정리 3건 계획(결정 573~576). 문서와 구현이 다른 곳은 새로 안 생김 |
| 0.4.84 | 2026-12-20 | Claude Code | WU-05 묶음 B PR #57 머지 반영(`de766c5`). 문서와 구현이 다른 곳은 새로 안 생김 |
| 0.4.85 | 2026-12-20 | Claude Code | 미뤄 둔 정리 3건 구현(feature/deferred-cleanup, 푸시·PR 전, 직접 확인 안 함, 결정 578·579). 화면 명세에는 상단 칩·상태 줄의 줄바꿈·글자 크기 규칙이 없어 문서와 구현이 다른 곳은 새로 안 생김(7-2 변경 없음). 머리 표 버전을 맞춤 |
| 0.4.86 | 2026-12-20 | Claude Code | PR #58(미뤄 둔 정리 3건) 머지 반영(`3475c6e`). 문서와 구현이 다른 곳은 새로 안 생김 |
| 0.4.87 | 2026-12-23 | Claude Code | 고객 게시판 86개 구현을 합친 뒤(PR 전) 7-2에 MISMATCH-104~109(수능 점수식, 접힌 출석 도장 줄, 문제 은행 폴더 이름, 예전 워라밸·장애 값, 예전 등급 컷, 프로필의 낡은 현황)를 더하고, 1장 첫 줄과 4장 표를 지금 상태로 고침 |
| 0.4.88 | 2026-12-24 | Claude Code | 고객 게시판 둘째 묶음과 91차 결정 반영: 3장 트리와 6장 표에 새 시뮬레이터 파일, 1장 첫 줄을 지금 상태로, 7-2에 MISMATCH-110~113(시뮬레이터와 게임, 결제 범위, 결정 630 줄, 특급승진 예전 값)를 더하고 108에 지금 컷을 적음 |
| 0.4.89 | 2026-12-24 | Claude Code | 92차 결정 672·673(자영업, 구현 전)을 7-2 MISMATCH-114에 적음 |
| 0.4.90 | 2026-12-24 | Claude Code | 92·93차 구현 반영: 1장 "지금" 줄, 7-2 MISMATCH-114 해결 |
| 0.4.91 | 2026-12-24 | Claude Code | 전체 로직 로드맵에서 찾은 불일치를 7-2에 적음 (MISMATCH-115~118) |
| 0.4.92 | 2026-12-24 | Claude Code | PR #61 머지와 자영업 후속 반영: 1장 "지금" 줄, 3장 트리에 `params_life_draft_v9.json`, 7-2 MISMATCH-114(화면에서 일부 확인)·115(결정 691)·116(결정 692)·119(추가) |
| 0.4.93 | 2026-12-25 | Claude Code | 1장 "지금" 줄의 전체 테스트 수와 결정 범위, 7-2 MISMATCH-119 해결 (결정 709) |
| 0.4.94 | 2026-12-25 | Claude Code | 1장 "지금" 줄: PR #62 머지, 게시판 됨 113 · 일부 10 (결정 715), 고교 자퇴·검정고시 계획 승인 (결정 710~714·716·717) |
| 0.4.95 | 2026-12-26 | Claude Code | 7-2 MISMATCH-052를 1배속 한 해 300초(결정 722)로 다시 계산 |
| 0.4.96 | 2026-12-26 | Claude Code | 1장 "지금" 줄의 고교 자퇴 상태, 7-2 MISMATCH-116 해결, MISMATCH-120~122 추가 |
| 0.4.97 | 2026-12-26 | Claude Code | 7-2 MISMATCH-120·121 해결, 122에 결정 726 (98차 결정 723~726) |
| 0.4.98 | 2026-12-27 | Claude Code | 7-2 MISMATCH-123~125 추가, 매뉴얼·목록 문서 5개 등록 (99차 결정 727) |
| 0.4.99 | 2026-12-27 | Claude Code | 7-2 MISMATCH-046 해결 (재수 최대 2번, 100차 결정 728~731) |
| 0.4.100 | 2026-12-27 | Claude Code | 7-2 MISMATCH-126 해결, 127~129 추가, 단계별 문서 13개 등록 (101차 결정 732) |
| 0.4.101 | 2026-12-27 | Claude Code | 7-2 MISMATCH-128 해결, 2장 앱 이름 (102차 결정 733~738) |
| 0.4.102 | 2026-12-27 | Claude Code | 7-2 MISMATCH-063·124 해결, 130·131 추가, 2장 앱 이름 (103차 결정 739~756) |
| 0.4.103 | 2026-12-27 | Claude Code | 7-2 MISMATCH-130·131 해결 (104차 결정 757~759) |
| 0.4.104 | 2026-12-27 | Claude Code | 7-2 MISMATCH-117·118 해결 (게시판 후속 작업) |
