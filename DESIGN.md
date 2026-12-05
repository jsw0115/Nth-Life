# 디자인 문서 기준

## 문서 정보

| 항목 | 내용 |
|---|---|
| 문서 ID | DOC-ROOT-DESIGN |
| 작성 책임 역할 | Claude Code (초안) |
| 검토·승인 역할 | 프로젝트 오너 (게임 디렉터 역할 겸임) |
| 상태 | Approved (결정 104) |
| 버전 | 0.2.0 |
| 작성일 | 2026-11-28 |

## 1. 목적

이 문서는 게임 규칙을 담지 않아요. **어떤 내용을 어느 문서에서 관리하는지**, 문서끼리 내용이 다를 때 **무엇을 먼저 보는지**를 정해요. 게임 규칙의 원본은 2장의 문서예요.

---

## 2. 기준 문서와 우선순위

> 아래 순서는 기존 문서가 실제로 고쳐져 온 방식을 정리한 거예요 (근거 칸). 프로젝트 오너가 승인하기 전까지는 제안이에요.

| 순서 | 문서 | 맡는 내용 | 근거 |
|---|---|---|---|
| 1 | [`docs/결정사항.md`](docs/결정사항.md) | 가장 최근 결정. 다른 문서와 다르면 결정이 앞섬 | 결정사항 2장 "결정에 따라 MVP 범위가 처음 기획서 18장보다 넓어졌어요", 명세서 머리말 "반영한 결정" |
| 2 | [`docs/인생방치_기획서_v3.md`](docs/인생방치_기획서_v3.md) | 게임 디자인 원본 (개요, 스토리, 시스템, 인생 단계, 경제, 수익화, 정책, 설계 원칙) | 명세서·기능 정리·결정사항·프로토타입 명세가 머리말에 기획서를 기준 문서로 적음 |
| 3 | [`docs/인생방치_개발명세서.md`](docs/인생방치_개발명세서.md) | 기술 원본. MVP 범위는 5-1-1에 결정을 반영해 정리 | 명세서 머리말 "기준 문서: 인생방치_기획서_v3.md" |
| 4 | [`docs/프로토타입_명세.md`](docs/프로토타입_명세.md), [`docs/프로토타입_수치초안.md`](docs/프로토타입_수치초안.md) | 로드맵 1단계(초1~중3 + 고교 입시)에 한한 상세 규칙과 수치 초안 | 두 문서 머리말 |
| 5 | [`docs/기능_정리_필수_추가개선.md`](docs/기능_정리_필수_추가개선.md) | 기능 분류. 1장은 결정 이전 기준이라 일부 수치가 다름 | `PROJECT_PROFILE.md` MISMATCH-004 |

- 문서끼리 다르면 위 순서로 먼저 판단하되, 작성 기준일과 결정 번호도 함께 확인해요.
- 다른 점을 찾으면 바로 고치지 말고 [`PROJECT_PROFILE.md`](PROJECT_PROFILE.md) 7-2에 기록한 뒤 프로젝트 오너가 정해요.
- 아직 실제 구현(Unity 코드)이 없어서, 구현과 문서를 비교하는 단계는 없어요. 구현이 생기면 구현과 문서가 다른 경우도 같은 방식으로 기록해요.

---

## 3. 디자인 영역별 원본 문서

같은 내용을 여러 문서에 복사하지 않아요. 다른 문서는 아래 원본의 장·절 번호로 참조해요.

- 기획서 v3는 처음 커밋 뒤로 고친 적이 없다가, 2026-11-29에 결정 1~86 가운데 기획서와 관계있는 결정을 반영했어요 (결정 72, `PROJECT_PROFILE.md` MISMATCH-008 해결). 그 뒤의 새 결정은 결정사항.md가 앞서고, 기획서에 다시 반영할지는 프로젝트 오너가 정해요.

| 영역 (문서 체계 역할) | 원본 | 함께 보는 문서 |
|---|---|---|
| 게임 정체성 (GAME_CONCEPT) | 기획서 1장 | 기획서 2장 앱 이름, 결정 17 |
| 전체 경험과 규칙 (GDD) | 기획서 전체 | MVP 범위: 결정사항.md, 명세서 5-1-1 |
| 시스템 규칙 (SYSTEM_DESIGN) | 기획서 4~11장 | 명세서 5장 모듈 목록 |
| 진행 흐름 (GAME_FLOW) | 기획서 3장 막별 줄거리 (흐름을 한 장에 모은 것: [`docs/게임_흐름.md`](docs/게임_흐름.md)) | 명세서 5-1 LifeStage, 프로토타입 명세 3장 |
| 화면 원칙·화면 구성 (UI_UX_DESIGN, SCREEN_SPECIFICATION) | [`docs/UI_UX_설계.md`](docs/UI_UX_설계.md), [`docs/화면_명세.md`](docs/화면_명세.md) (프로토타입 범위, 11장은 MVP 화면) | 결정 73, 74, 프로토타입 명세 3장 |
| 아트 (ART_GUIDE, 캐릭터) | [`docs/아트_가이드.md`](docs/아트_가이드.md) (한국어 원본). 영문 요약은 이 문서 8장 | 결정 275~278, 297~307, [`docs/UI_UX_설계.md`](docs/UI_UX_설계.md) |
| 콘텐츠 (CONTENT_DESIGN) | 기획서 7장 엔딩, 12장 선택 항목, 13장 아이템·상품 | 프로토타입 명세 6장 선택지 후보 |
| 수치 (GAME_BALANCE) | 초1~중3: 프로토타입 수치 초안 / 고교~취업: [`docs/MVP_수치초안_고교_취업.md`](docs/MVP_수치초안_고교_취업.md) / 그 밖: 기획서의 예시 수치 | `tools/prototype_sim/`, `data/prototype/`, 결정 34 |
| 세계관·인물 (WORLD_LORE) | 기획서 3장 | - |
| 실제 제도 수치 | 기획서 8장 (기준일), 20장 (출처) | 명세서 6-3 정책 수치 예시 |
| 설계 원칙 | 기획서 17장 | - |
| 수익화·이용자 보호 | 기획서 13장 | 명세서 8장, 13장 점검표 |
| 맵·스테이지 (LEVEL_DESIGN) | 해당 없음 ([`docs/INDEX.md`](docs/INDEX.md) 4-2) | - |

- 문서 체계 43개 전체의 판단과 위치는 [`docs/INDEX.md`](docs/INDEX.md) 4장에서 봐요.

---

## 4. 문서를 쓰는 방식

기존 문서에서 쓰던 방식을 그대로 이어 가요 (`PROJECT_PROFILE.md` 5장).

- 문서 머리에 **작성 기준일**과 **기준 문서**를 적어요. (기존 문서는 "결정일", "대상"처럼 표기가 조금씩 달라요. 기존 표기는 그대로 두고, 새 문서는 이 두 이름을 써요.)
- 규칙·기능 표에는 **근거 칸**을 두고 기획서 장·절 번호, "결정 N", "명세서 N"을 적어요.
- 기준 문서에 없는 내용을 채울 때는 **"제안"**으로 표시해요.
- 수치는 **초안**으로 표시하고, 프로토타입을 해 본 뒤 확정해요 (결정 34). 기획서의 수치 중 "예시"라고 적힌 것은 확정값이 아니에요.
- 실제 제도 수치에는 **기준일과 출처**를 붙여요 (기획서 17장 "현실 정보는 정확하게").
- 결정이 생기면 결정사항.md에 먼저 적고, 명세서·프로토타입 문서에 반영해요 ([`docs/WORKFLOW.md`](docs/WORKFLOW.md)). 기획서 v3는 2026-11-29에 한 번 결정을 반영했고, 그 뒤로는 오너가 요청할 때 반영해요 (3장).

---

## 5. 검토할 때 보는 것

- 기획서 1장 핵심 재미(선택, 방치 성장, 수집, 현실 공감)와 맞는가?
- 기획서 17장 설계 원칙(정정당당, 결제 없이도 끝까지, 환금 경로 없음, 정치 중립 등)을 어기지 않는가?
- 정상 흐름뿐 아니라 실패·예외 흐름(게이지 0, 돈 부족, 서버 시간 못 받음 등)이 정해져 있는가?
- 결정사항.md의 최신 결정과 맞는가?
- 1인 개발로 만들 수 있는 범위인가? (결정 49)

## 6. 승인

이 문서는 문서 관리 기준이에요. 게임 규칙 자체는 프로젝트 오너가 결정사항.md에 결정으로 남겨서 확정해요.

## 7. 변경 이력

| 버전 | 날짜 | 변경자 역할 | 내용 |
|---|---|---|---|
| 0.1.0 | 2026-11-28 | Claude Code | 최초 작성. 기존 문서 기준 우선순위와 영역별 원본 정리 |
| 0.1.1 | 2026-11-29 | Claude Code | 기획서 결정 반영(결정 72) 내용으로 3·4장 문장 수정, 3장 표에 새 문서(게임 흐름, UI/UX 설계, 화면 명세, MVP 수치 초안) 추가 |
| 0.2.0 | 2026-12-05 | Claude Code | 오너 요청으로 아트 가이드 영문 요약을 8장에 추가, 3장 표에 아트 가이드 행 추가 |

---

## 8. Art Guide (English summary)

> - Basis date: 2026-12-05
> - Source of truth: [`docs/아트_가이드.md`](docs/아트_가이드.md) v0.6.1 (Korean). This chapter is an English summary requested by the project owner. If the two differ, the Korean document and [`docs/결정사항.md`](docs/결정사항.md) win; fix this chapter afterwards.
> - Only the art direction (decision 275) and the generation tool (decision 276) are settled. **Every other value is a draft** proposed by Claude Code and will be revised after real-device checks.
> - Scope: characters and the screen skin. Backgrounds, icons, and NPCs beyond the town passers-by are not covered yet.

### 8-1. How the art direction changed

| Date | Decisions | Direction | Status |
|---|---|---|---|
| 2026-12-01 | 275, 277, 278 | Clay-sticker semi-chibi illustration, made with Figma AI (`gemini-3.1-flash-image`). No white outline, round and young face | Record only |
| 2026-12-04 | 297~301 | Part-assembled 2D vector characters with outfits, wardrobe, and coins | Record only (the PNG parts stay in the repo, unused) |
| 2026-12-05 | 302~304 | Code-built 3D toon characters ("Animal Crossing" feel) | Code remains, the game does not use it |
| 2026-12-05 | 305~307 | **Code-drawn quarter-view pixel art** | **Current** |

### 8-2. Current method: quarter-view pixel art (decisions 305~307)

| Item | Value (draft) |
|---|---|
| Drawing | Points are painted by code, not imported as files. Shapes fill around the point center so nothing blurs. The outline is a 1-point line darkened from the neighboring color (`PixelCanvas.cs`) |
| Character size | 32×44 points. Front and back images only; the left side is a horizontal flip |
| Walk cycle | 3 frames (stand, left foot, right foot). Two steps advance 20 points; the frame follows the distance moved. About 48 points per second, snapped to whole points (decision 307) |
| Eyes | Open, half, closed |
| Props and arms | Arm poses for studying, drawing, and playing. Props: bag, laptop, book |
| Projection | Quarter view, 2:1. One tile is 16 points wide and 8 points tall. Top face uses the base color, left face ×0.82, right face ×0.64 (`PixelIso.cs`) |
| Scenes | One 160×160 point image per scene. Rooms (home, school, academy, office) are 8×8-tile isometric rooms with 40-point walls; the playground is a fenced lawn; the street is a diagonal road with 5 stops spaced 26 points apart |
| Scaling | Integer multiples only, `k = floor(fit ratio)` (minimum 1), Point filter. The center 128×112 points of rooms and streets are fitted to the slot; empty margins use the scene background color. People on lower tiles are drawn in front (depth sort) |

### 8-3. Colors

| Role | Value | Notes |
|---|---|---|
| Screen background | `#F8EEDB` | Pixel UI skin (`UiTheme.cs`) |
| Text | `#3A2B2B` | |
| Primary | `#D4553A` | |
| Card | `#FFFDF6` | |
| Panel border | `#5A4038` | 9×9-point panel, 3-point stair-step corners (`PixelPanel.cs`) |
| Panel shadow | RGBA (0.35, 0.25, 0.22, 0.38) | Hard shadow, no blur |
| Illustration outline | `#3B2F2A` | From the earlier illustration direction (8-1); not confirmed for pixel art |
| Identity accent | teal `#1F7A70`, one small prop | From the earlier illustration direction; not confirmed for pixel art |

### 8-4. Life stages and body proportions

| Stage key | Who | Legs | Torso | Head |
|---|---|---|---|---|
| `elementary` | Elementary school | 0.62 | 0.82 | 1.0 |
| `middle` | Middle school | 0.78 | 0.90 | 0.95 |
| `high` | High school | 0.88 | 0.95 | 0.90 |
| `university`, `worker` | University, early career | 1.0 | 1.0 | 0.86 |
| `senior` | Senior | 0.94 | 0.98 | 0.86 (white hair, senior hairstyle) |

- Not in the first scope: baby, mid-level manager, executive, job-seeker, and military-service images.
- Identity traits from the illustration era (a hook-shaped curl on the bangs called "회차 가마", dark-brown hair that turns white or gray in old age, eye corners slightly down for men and slightly up for women) are **unconfirmed for the pixel figures**.

### 8-5. Default outfits (decision 298)

| Stage / track | Outfit | Distinguishing item |
|---|---|---|
| Elementary | Play clothes (male and female versions, with skirt) | School bag |
| Middle, general high school | School uniform (male and female versions, with skirt) | Shirt, tie, jacket |
| Science / foreign-language / arts / meister high school | School-specific uniform or work wear | Book / none / beret / badge |
| University: engineering / humanities / natural science / fine arts | Hoodie / knit / lab coat / work apron | Laptop / book / none / beret |
| University medicine, worker doctor | Doctor's coat | Stethoscope. Medicine is outside the MVP (decision 91), so only the keys `university:medicine` and `worker:doctor` exist |
| Worker developer (default) / office worker | Hoodie and jeans / suit | Glasses, laptop, ID card / tie, ID card |
| Senior | Cardigan | - |

### 8-6. Appearance and wardrobe

| Item | Rule (draft) | Basis |
|---|---|---|
| Random look per life | 5 skin tones, 5 hair colors, 8 hairstyles. Glasses appear with 20% probability (`Appearance.GlassesChance`). Some outfits allow choosing the top color | Decisions 298, 299 |
| Outfit data | 30 outfits in `Assets/_Project/Data/Outfits/outfits.json` | Decision 298 |
| Coin outfits | Mint hoodie and coral knit 80, painter's apron 150, developer set 200, neat suit and researcher coat 250, doctor's coat 300 | Decision 299 |
| Paid product slots | White suit and campus look exist only as `product` ids, shown as "payment coming (roadmap stage 5)" | Decision 299 |
| Coins | 10 per year, 50 at an ending (`LifeCoins`) | Decision 300 |
| Locked stages | A character wears the default outfit of the current stage (an elementary child wears play clothes, not a doctor's coat) | Decision 299 |
| Town passers-by | Stage, track, and look are chosen from a seed built from the scene and order, so the same scene shows the same people | Korean guide 7-3 |

### 8-7. Prohibited content

Text, logos, real school or company marks, and minors drinking or smoking (analysis document 2-1, [`docs/character-redesign-analysis.md`](docs/character-redesign-analysis.md)).

### 8-8. Files and tools

| Item | Location |
|---|---|
| Pixel drawing code | `Assets/_Project/Scripts/UI/Pixel/` (`PixelCanvas.cs`, `PixelFigure*.cs`, `PixelLook.cs`, `PixelPose.cs`, `PixelIso.cs`, `PixelScenes*.cs`) |
| Character rig and town map | `Scripts/UI/Kit/CharacterRig.cs`, `TownMap.cs` |
| Panel skin | `PixelPanel.cs`, `UiTheme.cs`, `UiFactory.cs`, `Assets/_Project/Art/UI/PixelPanel.png` |
| Previews | Unity menu `NthLife/도트 캐릭터 미리보기 내보내기` and `도트 장면 미리보기 내보내기` (output goes to `Temp/`, not committed) |
| Older illustration assets | `Assets/_Project/Art/Characters/`, `Art/CharacterAnim/`, `tools/char_art/prompts.json`, `tools/character_parts/parts.json` (kept, not used by the game) |
| Git LFS | In use for art assets (decision 291) |

### 8-9. Not confirmed yet

- Real-device check (portrait 1080×1920, expected scale about 3×).
- A pixel font for Korean text.
- The flat room image on the start-screen banner (`SceneArt.Room`) is still the old style.
- Commercial terms of the image generation model (TBD-001, to be checked before release, decision 292).
- Range of facial expressions beyond blinking and a tired face (TBD-003).
