# 블라인드 플레이테스트 시스템

> 작성 기준일: 2026-12-06 / 상태: Draft
> 기준 문서: 블라인드 플레이테스트 시스템 구축 요청서, [`PLAYTEST_RULES.md`](PLAYTEST_RULES.md), `.claude/skills/playtest-report/SKILL.md`
> 게임을 처음 접하는 사용자의 시선으로 게임을 평가하고, 제작 의도 비교는 **그 평가를 고정한 뒤에** 따로 한다.

## 1. 구성

```
production/qa/playtests/
├── README.md                      이 문서 (순서와 명령어)
├── PLAYTEST_RULES.md              모든 테스트의 기본 규칙 (먼저 읽는다)
├── protocol/
│   ├── participant-guide.md       참가자에게 주는 안내문 (게임 정보 없음)
│   ├── moderator-guide.md         관찰자 수칙, 행동 기록 절차
│   ├── interview-questions.md     플레이 후 인터뷰 질문 (12개 영역)
│   └── observation-guide.md       플레이 중 기록할 10가지, 사실·발언·추론 구분
├── templates/
│   ├── tester-raw-template.md     참가자별 원본 기록 틀
│   └── playtest-report-template.md  개별 보고서 틀 (+ 통합 보고서 부록)
├── raw/                           참가자 원본 기록 (tester-NNN.md)
├── evidence/screenshots/          캡처 (tester-NNN_mmss_설명.png)
├── evidence/videos/               영상 (tester-NNN_세션.mp4)
└── reports/
    ├── individual/                개별 보고서 (Part A 1단계 + Part B 2단계)
    └── consolidated/              통합 보고서
```

이 시스템은 문서와 폴더뿐이다. Unity 씬·프리팹·스크립트·에셋과 `/playtest-report` 스킬은 건드리지 않는다.

## 2. 사전 확인

| 확인 | 내용 |
|---|---|
| 스킬 | 프로젝트 `.claude/skills/playtest-report/SKILL.md`(`skills-lock.json`의 출처: Donchitos/Claude-Code-Game-Studios). 전역에는 `~/.claude/skills/playtest-report`가 심볼릭 링크로 있다 |
| 스킬 사용법 | `/playtest-report new` (빈 틀 출력) / `/playtest-report analyze [경로]` (원본 기록을 보고서로) |
| 리뷰 모드 | **`--review solo` 권장.** 스킬이 읽는 `.claude/docs/director-gates*`와 `config-resolution.md`가 이 저장소에 없다. `solo`면 디렉터 검토(CD-PLAYTEST)를 건너뛰어 그 파일이 필요 없다 |
| 빌드 | 테스트할 빌드를 먼저 정하고 커밋 해시를 기록한다. 이 시스템은 빌드를 만들지 않는다 |

## 3. 진행 순서

### 0단계. 준비
1. [`PLAYTEST_RULES.md`](PLAYTEST_RULES.md)와 [`moderator-guide.md`](protocol/moderator-guide.md)를 읽는다.
2. 빌드 버전, 기기, OS를 확인한다.
3. 참가자별 raw 파일을 만든다. `raw/tester-001~003.md`는 이미 **빈 파일**로 있다. 내용이 있으면 덮어쓰지 않는 안전한 복사:

```bash
cd "/Users/swjeong/Desktop/000. project/Nth-Life/production/qa/playtests"
N=001
F="raw/tester-$N.md"
if [ -s "$F" ]; then echo "이미 내용이 있어 건너뜀: $F"; else cp templates/tester-raw-template.md "$F" && sed -i '' "s/tester-NNN/tester-$N/g" "$F"; fi
```

(`sed -i ''`는 macOS 형식이다.)

### 1단계. 세션 진행 (참가자)
1. 참가자에게 [`participant-guide.md`](protocol/participant-guide.md)**만** 준다. 게임 이름·장르·목적·조작법은 말하지 않는다.
2. 동의를 확인하고 녹화를 시작한다.
3. 기기를 건네고 자유 체험을 시작한다. 관찰자는 [`observation-guide.md`](protocol/observation-guide.md)대로 `raw/tester-NNN.md` 3장에 기록한다.
4. 끝나면 [`interview-questions.md`](protocol/interview-questions.md)로 인터뷰하고 6·7장에 원문을 적는다.
5. 캡처와 영상을 `evidence/`에 저장한다. 이름은 raw에 적은 이름과 같게 한다.
6. 세션 후 확인 목록([`moderator-guide.md`](protocol/moderator-guide.md) 6장)을 점검한다.

### 2단계. 1단계 분석 — 사용자 경험 독립 평가 (Part A)

**새 Claude Code 세션**에서 실행한다 (`/clear` 또는 새 `claude`). 아래 두 줄을 한 번에 붙여 넣는다.

```
/playtest-report analyze production/qa/playtests/raw/tester-001.md --review solo
[1단계] production/qa/playtests/PLAYTEST_RULES.md 8장 1단계 규칙을 따른다. 읽는 파일은 이 raw 파일, evidence/ 안의 해당 증거, PLAYTEST_RULES.md, templates/playtest-report-template.md뿐이다. GDD·기획서·CLAUDE.md·docs/ 설계 문서는 읽지 않고 스킬 Phase 2B의 "설계 문서 교차 확인"은 이번 실행에서 생략한다. 보고서 틀의 Part A만 채우고 Part B는 비워 둔다. 모든 문장에 raw 근거를 붙인다. 저장은 production/qa/playtests/reports/individual/playtest-YYYY-MM-DD-tester-001.md 로 한다.
```

- 스킬이 "May I write this playtest report to `production/qa/playtests/playtest-[date]-[tester].md`?"라고 물으면 위의 `reports/individual/` 경로로 쓰겠다고 답한다 (스킬 기본 경로는 쓰지 않는다).
- Phase 3의 "Run `/propagate-design-change`…", "`/balance-check`…", "`/bug-report`…"는 **제안 문구**다. 이 저장소에는 해당 스킬이 설치돼 있지 않다 (확인 필요). 실행하지 않아도 된다.
- 결과가 프로젝트 파일을 바꾸려 하면 허용하지 않는다.

### 3단계. 1단계 확인과 고정
1. 오너가 Part A를 읽는다. raw에 없는 내용, 의도를 추정한 문장, 발언을 줄이거나 긍정으로 바꾼 곳이 있으면 고치게 한다.
2. 보고서 머리 `0. 문서 상태`에서 `1단계(Part A) 상태`를 `FROZEN YYYY-MM-DD`로 바꾼다.
3. 고정 뒤 Part A는 고치지 않는다. (권장: 이때 오너가 직접 `git commit`. Claude는 요청받지 않으면 커밋하지 않는다.)

### 4단계. 2단계 분석 — 제작 의도 비교 (Part B)
Part A가 `FROZEN`일 때만 한다. 같은 보고서 파일을 대상으로 한다.

```
/playtest-report analyze production/qa/playtests/reports/individual/playtest-YYYY-MM-DD-tester-001.md --review solo
[2단계] PLAYTEST_RULES.md 8장 2단계 규칙을 따른다. Part A는 FROZEN이므로 수정하지 않는다. 이제 docs/INDEX.md로 관련 기획 문서를 찾아 필요한 장만 읽고 Part B(B-0~B-5)만 채운다. 불일치는 B-2에 별도로 적고 Part A의 평가를 바꾸지 않는다. 같은 파일에 Part B를 추가해 저장한다.
```

### 5단계. 통합 보고서 (참가자가 여러 명일 때)
스킬에는 통합 기능이 없으므로 보통 요청으로 한다.

```
production/qa/playtests/reports/individual/ 의 보고서들로 통합 보고서를 만들어 줘. templates/playtest-report-template.md 부록(C-0~C-6) 형식을 쓰고 reports/consolidated/consolidated-YYYY-MM-DD.md 에 저장해. Part A끼리 모은 C-1~C-3과 Part B끼리 모은 C-4를 섞지 마. 모든 Part A가 FROZEN이 아니면 C-4는 쓰지 마. P0·P1은 1명만 겪었어도 넣어. 평균과 퍼센트는 쓰지 마.
```

### 6단계. 후속 조치
보고서의 Action Routing은 **제안**이다. 수정, 버그 등록, 밸런스 점검은 오너가 결정하고 따로 요청한다.

## 4. Claude Code 명령어 모음

| 하고 싶은 일 | 입력 |
|---|---|
| 스킬의 빈 틀 보기 | `/playtest-report new` (이 시스템의 틀은 `templates/`를 쓴다) |
| 1단계 분석 | `/playtest-report analyze production/qa/playtests/raw/tester-001.md --review solo` + 3장 2단계의 1단계 지시문 |
| 2단계 비교 | `/playtest-report analyze production/qa/playtests/reports/individual/<보고서>.md --review solo` + 3장 4단계의 2단계 지시문 |
| 통합 | 3장 5단계의 요청문 |
| 새 세션 시작 | `/clear` |

`--review`의 값: `solo`(권장, 디렉터 검토 없음), `lean`(기본값, 이 스킬에서는 CD-PLAYTEST를 건너뜀), `full`(디렉터 검토 포함, 이 저장소에 디렉터 규칙 파일이 없어 쓰지 않는다).

## 5. 기록 이름 규칙

| 대상 | 이름 |
|---|---|
| 원본 기록 | `raw/tester-NNN.md` |
| 개별 보고서 | `reports/individual/playtest-YYYY-MM-DD-tester-NNN.md` |
| 통합 보고서 | `reports/consolidated/consolidated-YYYY-MM-DD.md` |
| 캡처 | `evidence/screenshots/tester-NNN_mmss_설명.png` |
| 영상 | `evidence/videos/tester-NNN_세션.mp4` |
| 문제 ID | 개별 `T001-UX-01`, 통합 `UX-01` |

## 6. 알려진 한계와 충돌 (오너 확인 필요)

| # | 내용 | 영향 | 처리 |
|---|---|---|---|
| 1 | 스킬 Phase 2B가 설계 문서와의 교차 확인을 지시한다 | 1단계 블라인드 원칙과 충돌 | 1단계 지시문에서 생략을 명시한다. 규칙 문서 11장이 스킬보다 앞선다 |
| 2 | Claude Code가 프로젝트 `CLAUDE.md`와 메모리를 자동으로 읽는다. 이 저장소의 `CLAUDE.md`에는 게임 설명이 있다 | 1단계 분석자가 제작자 지식을 이미 가졌을 수 있음 | 완전히 막는 방법은 확인하지 못했다. 규칙 4-3의 완화책(새 세션, raw 근거 필수, 독립성 선언, 오너 확인)을 쓴다. 자동 로드를 끄는 Claude Code 설정이 있는지는 확인 필요 |
| 3 | 스킬 Phase 4의 기본 저장 경로와 이 시스템의 `reports/individual/`이 다르다 | 파일이 엉뚱한 곳에 생길 수 있음 | 저장 질문에 경로를 지정해 답한다 |
| 4 | 스킬이 참조하는 `.claude/docs/director-gates*`, `config-resolution.md`와 후속 스킬(`/propagate-design-change` 등)이 없다 | `full` 모드 사용 불가, 라우팅 문구는 안내일 뿐 | `--review solo` 사용 |
| 5 | `docs/플레이테스트_보고서_틀.md`(오너 직접 플레이용)가 이미 있고, 그 TBD-001은 기록을 `docs/플레이테스트_기록/`에 두고 TBD-002는 "외부 테스터 계획 없음"이다 | 기록 위치·계획이 이번 시스템과 다름 | 문서를 고치지 않았다. 두 틀은 용도가 다르다 (이 시스템은 처음 보는 참가자용). 정리는 오너가 정한다 |
| 6 | 프로젝트 `CLAUDE.md` 6장은 새 문서를 `docs/INDEX.md`와 `README.md`에 등록하라고 하지만 요청 범위(테스트 환경 구축)와 기존 문서 수정 금지에 따라 등록하지 않았다 | `docs/INDEX.md`에 이 시스템이 안 보임 | 오너가 등록을 요청하면 한다 |
| 7 | `raw/tester-001~003.md`, `reports/consolidated-report.md`가 빈 파일로 이미 있다 | 없음 | 그대로 두었다. `consolidated-report.md`는 쓰지 않고 `reports/consolidated/`를 쓴다. 필요 없으면 오너가 지운다 |
| 8 | 세션 길이, 멈춤 판정(10초), 빈도 구간 같은 숫자는 근거 없는 초안이다 | | 첫 테스트 뒤 오너가 조정한다 (제안) |

## 7. 사람 참가자 테스트용 문서 (2026-12-07 추가)

사람이 참가하는 테스트는 아래 문서를 쓴다. 1~5장의 폴더 설명·복사 명령과 다르면 이 장이 앞선다.

| 순서 | 파일 | 쓰는 때 |
|---|---|---|
| 1 | [`protocol/playtest-guide.md`](protocol/playtest-guide.md) | 준비부터 종료까지 (진행자) |
| 2 | [`raw/tester-template.md`](raw/tester-template.md) | `raw/tester-101.md`처럼 복사해 기록 |
| 3 | [`protocol/observation-guide.md`](protocol/observation-guide.md) | 플레이 중 |
| 4 | [`protocol/interview-questions.md`](protocol/interview-questions.md) | 플레이 직후 |
| 5 | [`reports/consolidated-report-template.md`](reports/consolidated-report-template.md) | 여러 명의 결과 통합 (`reports/consolidated/`에 저장). `templates/` 부록 C 대신 쓴다 |

- 개별 보고서는 계속 [`templates/playtest-report-template.md`](templates/playtest-report-template.md)를 쓴다.
- AI 테스트용 문서: `protocol/moderator-guide.md`, `virtual-tester-profiles.md`, `observation-guide-ai.md`, `interview-questions-ai.md` (뒤의 두 개는 2026-12-07에 이름을 바꿨다).
- 남은 문제 (확인 필요): `protocol/participant-guide.md` 아래쪽에 AI용 글이 이어 붙어 있고, 그 글이 가리키는 관찰·인터뷰 파일 이름은 이제 `-ai`가 붙는다.
