# 캐릭터 스프라이트·애니메이션 파이프라인 현황

> - 작성 기준일: 2026-12-02
> - 기준 문서: [`START_HERE_CLAUDE.md`](./START_HERE_CLAUDE.md)(이하 "인수인계", Stage A~G), [`아트_가이드.md`](./아트_가이드.md), [`마을_방치_화면_설계.md`](./마을_방치_화면_설계.md) 6장, [`결정사항.md`](./결정사항.md)
> - 파일 이름은 오너 지정(영문). 이 문서는 실제로 실행한 명령과 결과만 적어요. 실행하지 않은 것은 "미완료"로 적어요.
> - **2026-12-04 결정 297로 게임 캐릭터는 부품 조립식 벡터로 바뀌었어요** ([`아트_가이드.md`](./아트_가이드.md) 7장). 이 문서의 AI 프레임 파이프라인은 게임에 연결하지 않고 기록으로 남겨요 (PROJECT_PROFILE MISMATCH-029).

## 1. 한눈에

| 영역 | 상태 | 요약 |
|---|---|---|
| 설치 (ComfyUI, Python, torch/MPS) | **완료** | 이미 설치·실행 중. 다시 설치하지 않음. 스프라이트 도구용 Pillow venv만 새로 만듦 |
| 이미지 생성 (ComfyUI) | **부분 완료** | text-to-image는 실사풍 (3-2), img2img는 자세가 안 바뀜 (3-3), OpenPose는 다른 아이가 됨 (3-5). **선화 ControlNet + 편집한 입력은 같은 아이·새 자세를 냄** (3-6). 다리만 다시 그리면 얼굴이 원본과 똑같음 (3-7). 붉어진 다리 색은 색 맞추기로 고침 (3-8). 투명 처리 후 원본 + 생성 2장으로 Unity 걷기 클립까지 만듦 (3-9, 오너 검수 전) |
| 프레임 정리·Sprite Sheet (Python) | **완료 (시험 프레임)** | 검사·시트·JSON 생성, 단위 테스트 3개 통과. 입력은 실제 캐릭터를 변형한 시험 프레임 |
| Figma Remote MCP | **부분 완료** | 연결·인증 확인 (Starter, View 좌석). 쓰기 작업은 하지 않음 |
| Unity AnimationClip·Controller·Prefab | **완료 (시험 프레임)** | 배치 CLI 종료 코드 0, 결과물 확인, 다시 실행 시 비파괴, 덮어쓰기 시 백업·GUID 유지 확인. 열린 Editor에서 덮어쓰기 메뉴로 `walk_gen` 추가 (3-9) |
| Play 모드 육안 확인, 실기기 | **미완료** | Editor를 열어 재생해 보지 않음. 실기기 테스트 안 함 |

## 2. Stage A — 환경 진단 (2026-12-02 실행)

| 항목 | 결과 |
|---|---|
| 기기 | MacBook Pro, Apple M5 Pro, `arm64`, **통합 메모리 24GB** (인수인계는 16GB로 적음. 저메모리 원칙은 그대로 따름) |
| macOS | 27.2.1 (26B131) |
| Claude Code | 2.1.334 (`~/.local/bin/claude`) |
| Python | `python3.11` 3.11.18, `python3` 3.15.2 (Homebrew). 둘 다 Pillow 없음 |
| Homebrew / Node | `/opt/homebrew` / v26.13.1 |
| ComfyUI | `~/AI/ComfyUI` (커밋 `501d2bcd0`, 버전 0.47.0). 이미 실행 중 (`main.py --listen 127.0.0.1 --port 8188`, 재기동 안 함) |
| ComfyUI venv | `~/AI/ComfyUI/.venv` (Python 3.11.18). 실행 중인 프로세스가 이 venv의 torch를 읽음 (lsof로 확인) |
| torch / MPS | torch 2.15.0, `mps.is_built()` True, `mps.is_available()` True. `/system_stats` 장치 `mps` |
| `/object_info` | 노드 1102개. 기본 text-to-image 노드 6종 모두 있음 |
| 모델 | `models/checkpoints`, `loras`, `vae`, `controlnet` 모두 비어 있음 (자리표시 파일만) |
| 커스텀 노드 | 없음 (기본 예제 파일만) |
| Unity Editor | `/Applications/Unity/Hub/Editor/6000.6.11f1` 하나. 진단 때 Editor는 꺼져 있었음 |
| Unity 프로젝트 | 저장소 루트. `ProjectVersion.txt` = 6000.6.11f1 (34837772f4f8). `com.unity.feature.2d` 2.0.2, `com.unity.modules.animation` |
| MCP | `figma` (https://mcp.figma.com/mcp) Connected, `UnityMCP` Connected |
| 인수인계 패키지 | `docs/`의 문서 3개만 있음. **`examples/`, `scripts/`, `CURRENT_STATE.md`는 디스크 어디에도 없음** (`mdfind`로 확인). 그래서 패키지 스크립트와 비교할 대상이 없음 |

- Python 도구용 venv: `~/AI/sprite-tools-venv` (Python 3.11.18, Pillow 13.0.0)를 새로 만들었어요. ComfyUI venv와 섞지 않아요 (인수인계 Stage A).

## 3. Stage B — ComfyUI 워크플로

| 항목 | 결과 |
|---|---|
| API 워크플로 | [`tools/character-pipeline/workflows/character_base_api.json`](../tools/character-pipeline/workflows/character_base_api.json). UI 내보내기 대신 API 형식(노드 ID → `class_type`, `inputs`)으로 직접 작성 |
| 노드 ID | 3 KSampler(`seed`), 4 CheckpointLoaderSimple(`ckpt_name`), 5 EmptyLatentImage(512×512, batch 1), 6 Positive CLIPTextEncode(`text`), 7 Negative CLIPTextEncode(`text`), 8 VAEDecode, 9 SaveImage(`filename_prefix`). 설정: [`comfy_config.json`](../tools/character-pipeline/comfy_config.json) |
| 클라이언트 | [`comfy_generate.py`](../tools/character-pipeline/comfy_generate.py). `/prompt` → `/history/{id}` → `/view`, 결과는 `art_source/character_pipeline/generated/<캐릭터>/<동작>/frame_NNNN.png` (빈 번호에 저장, 덮어쓰지 않음) |
| `/prompt` | 400 `value_not_in_list` — **노드 4 `ckpt_name`만 오류**(모델 없음). 나머지 노드는 API 형식 검증을 통과 |
| `/history/{id}` | 200 `{}` (없는 ID) |
| `/view` | 404 (없는 파일) |
| 512×512 시험 이미지 | **완료** — 3-2 |

### 3-1. 모델 후보와 라이선스 (내려받지 않음)

| 후보 | 크기 | 라이선스 | 비고 |
|---|---|---|---|
| Stable Diffusion 1.5 (`v1-5-pruned-emaonly`, fp16 safetensors) | 약 2GB (fp16), 약 4GB (fp32) | CreativeML OpenRAIL-M: 상업 이용 가능, 사용 제한 조항 있음 — **원문 확인 필요** | 인수인계의 저메모리 기준(SD 1.5급). 원래 저장소(runwayml)는 내려갔고 지금은 다른 계정의 사본이 배포돼요 — 받을 곳은 오너가 고름 |

- **2026-12-02 오너 선택 "SD 1.5", 다운로드 승인.** `v1-5-pruned-emaonly.safetensors` (4,265,146,304 bytes)를 `huggingface.co/stable-diffusion-v1-5/stable-diffusion-v1-5`(gated 아님, 라이선스 표기 `creativeml-openrail-m`)에서 받아 `~/AI/ComfyUI/models/checkpoints/`에 둠. SHA-256 `6ce0161689b3853acaa03779ec93eafe75a02f4ced659bee03f50797806fa2fa` 일치 확인. fp16 파일은 이 저장소에 없어서 fp32 emaonly를 받음. 라이선스 원문의 사용 제한 조항은 오너가 읽어야 해요.
- 기본 SD 1.5는 지금 캐릭터의 "클레이 스티커" 그림체(결정 275)와 다르게 그려요. 같은 얼굴을 유지하려면 기존 그림을 넣는 img2img나 IP-Adapter·LoRA가 필요하고, 각각 메모리와 라이선스를 다시 확인해야 해요 (제안).
- 지금 캐릭터 원화의 생성 도구는 Figma AI이고(결정 277), 그 이용 조건은 출시 전에 확인하기로 했어요 (결정 292, 아트 가이드 TBD-001).

### 3-2. 첫 시험 생성 (2026-12-02)

| 항목 | 결과 |
|---|---|
| 설정 | 512×512, batch 1, 1장, seed 1, steps 20, euler/normal, cfg 7 |
| 프롬프트 | 아트 가이드 2장의 남자 초등학생 특징 + "thick dark brown outline, cel shading, sticker illustration, solid magenta background". 부정: text, logo, watermark, blurry, extra limbs, extra fingers, multiple characters, cropped, realistic photo |
| 실행 | `comfy_generate.py` 종료 코드 0, 약 14초. 여유 RAM 5.8GB → 6.8GB (메모리 부족 없음) |
| 결과 | `art_source/character_pipeline/generated/male_elementary/walk_sd15/frame_0001.png` (512×512 RGB). ComfyUI 사본: `~/AI/ComfyUI/output/nthlife/male_elementary_walk_00001_.png` |
| 그림 평가 | **못 씀.** 벽돌 벽 앞 실사풍 뒷모습. 치비·외곽선·자홍색 배경·얼굴 모두 안 지킴 |
| 프레임 검사 | `build_spritesheet.py` 종료 코드 1 ("RGBA가 아니에요", "빈 프레임") — 검사가 막아 줌 |

- 처음에는 시험 프레임이 있는 `generated/male_elementary/walk/`에 `frame_0007.png`로 저장돼 섞였어요. 같은 날 만든 파일이라 `walk_sd15/`로 옮겼어요. 다음부터는 `--animation`에 시험 이름(예: `walk_sd15`)을 따로 줘요.
- 다음 방법(제안): 기존 `male_elementary.png`를 넣는 img2img(LoadImage → VAEEncode, denoise 0.4~0.6)로 얼굴·옷을 유지하는지 시험. 추가 노드·모델이 없어 메모리 부담이 거의 같아요. → 3-3에서 시험함.

### 3-3. img2img 시험 (2026-12-02, 오너 요청 "img2img 시험")

| 항목 | 내용 |
|---|---|
| 워크플로 | [`workflows/character_img2img_api.json`](../tools/character-pipeline/workflows/character_img2img_api.json): 3 KSampler(`denoise`), 4 Checkpoint, 6·7 CLIPTextEncode, 8 VAEDecode, 9 SaveImage, **10 LoadImage(`image`)**, **11 VAEEncode**. 노드 ID는 `comfy_config.json`의 `init_image` |
| 클라이언트 | `comfy_generate.py --init-image <PNG> --denoise <값>`: 투명 PNG를 자홍색 `#FF00FF` 위에 얹어 `/upload/image`(하위 폴더 `nthlife`, 덮어쓰기 없음)로 올림. 이 경로만 Pillow가 필요해 `~/AI/sprite-tools-venv/bin/python`으로 실행 |
| 입력 | `Assets/_Project/Art/Characters/male_elementary.png` (512×768). 원본은 읽기만 함 |
| 설정 | 512×768, batch 1, 한 장씩 차례로, seed 1, steps 20, 프롬프트·부정 프롬프트는 3-2와 같음 |
| 실행 | denoise 0.35 / 0.5 / 0.65 모두 종료 코드 0, 각 10~12초. 끝난 뒤 여유 RAM 8.7GB |
| 결과 | `art_source/character_pipeline/generated/male_elementary/walk_i2i_d35`·`d50`·`d65/frame_0001.png` (512×768 RGB) |

| denoise | 같은 인물로 보임 | 관찰 |
|---|---|---|
| 0.35 | **가장 가까움** | 그림체·외곽선·회차 가마·청록 가방 유지. 볼 홍조가 빠지고 눈이 작아져 표정이 덜 웃음, 양말이 청록으로 바뀜 |
| 0.5 | 비슷함 | 가마 유지. 가방이 갈색+남색 끈으로, 소매에 청록이 생김. 얼굴이 조금 나이 들어 보임 |
| 0.65 | 다른 사람에 가까움 | 가마가 빨간 리본처럼 바뀜, 손에 컵, 운동화 색이 바뀜 |

- **자세는 세 장 모두 입력과 같아요.** img2img는 원본 자세를 따라가서, 혼자서는 걷기 2번째 자세 같은 새 동작을 만들지 못해요. 새 자세가 필요하면 자세를 바꾼 입력(손으로 고친 그림 등)을 넣거나 ControlNet 1개(OpenPose·lineart)를 써야 해요. ControlNet은 인수인계 2장의 "기본 금지(여러 개 동시)"가 아니라 1개지만, 모델 내려받기와 메모리 영향 확인이 먼저 필요해요 (제안).
- 배경은 정확한 `#FF00FF`가 아니라 (231~246, 6~18, 214~233)이에요. 기존 `SpriteCutout.Keyness`(min(R,B)−G, 지우는 기준 140 이상)로 계산하면 204~216이라 지워질 값이에요 (계산만 함). 다만 "NthLife/캐릭터 원화 가공" 메뉴는 `Art/Characters/`에 써서 게임 그림을 바꾸므로 **실행하지 않았어요.** 생성 프레임을 투명 PNG로 만드는 단계는 아직 파이프라인에 없어요 (`build_spritesheet.py`가 RGB를 거부함).

### 3-4. 새 자세용 ControlNet 조사 (2026-12-02, 내려받지 않음)

오너 요청 "Yes, look into it". 메타데이터(Hugging Face·GitHub API)만 읽었어요.

| 항목 | 결과 |
|---|---|
| ComfyUI 기본 노드 | `ControlNetLoader`, `ControlNetApplyAdvanced`(positive·negative·control_net·image·strength·start/end) 있음 → **커스텀 노드 없이 적용 가능** |
| 원본 모델 | `lllyasviel/ControlNet-v1-1`: gated 아님, 라이선스 표기 `openrail`. SD 1.5용 `.pth` 각 1.45GB (`openpose`, `lineart`, `scribble`, `softedge`, `sd15s2_lineart_anime`) |
| fp16 변환본 | `comfyanonymous/ControlNet-v1-1_fp16_safetensors`: 같은 모델의 fp16 safetensors 각 0.72GB (control-LoRA 판은 0.14GB). **저장소 카드에 라이선스 표기가 없음** → 원본의 openrail을 따르는지 오너 확인 필요 |
| 후보 파일 | `control_v11p_sd15_openpose_fp16.safetensors` 0.72GB, SHA-256 `4003c1da17b0e4ba444e02140e1c0d83bb24b79e4dcfd613c3a554d38f0f89c7` / `control_v11p_sd15s2_lineart_anime_fp16.safetensors` 0.72GB, SHA-256 `067bf845109afdd1049bd9553d44faed1ad53691bd6b5ac9ee31c87466ef7c27` |
| 전처리(자세·선 추출) | 보통 `Fannovel16/comfyui_controlnet_aux`(Apache-2.0, 2026-11-17 갱신)를 쓰지만, 처음 쓸 때 annotator 모델을 따로 받아요 (`lllyasviel/Annotators`, 라이선스 표기 `other`, 예: `body_pose_model.pth` 209MB). **필요 없게 할 수 있어요**: 자세 뼈대는 Python으로 직접 그리고, 선화는 우리 그림의 진한 갈색 외곽선(`#3B2F2A`)을 색으로 뽑으면 돼요 (제안) |
| 메모리 (추정, 측정 안 함) | fp16 ControlNet 1개는 가중치 약 0.7GB. 지금 SD 1.5 생성 중 여유 RAM이 6~9GB(24GB 중)라 한 장씩이면 충분할 것으로 봐요. 인수인계 2장은 "여러 ControlNet 동시"를 금지하므로 1개만 써요 |

| 방식 | 새 자세를 어디서 얻나 | 위험 |
|---|---|---|
| A. OpenPose + img2img (denoise 약 0.5) | Python으로 그린 걷기 뼈대 2장 | OpenPose는 실제 사람 비율로 학습돼서 2.3등신 치비(아트 가이드 3장)에서는 몸 비율이 늘어나거나 뼈대를 무시할 수 있음 → **시험으로 확인해야 함** |
| B. lineart_anime / scribble + img2img | 새 자세의 선화를 사람이 대충 그림 | 비율·얼굴 유지는 A보다 나을 가능성이 크지만, 동작마다 손그림이 필요 (결정 283 기준 116장) |
| C. ControlNet 없음 | 코드 움직임(마을 설계 6-3의 대체 방식) 또는 Figma AI(결정 277) | 새 자세가 없음 / 참조 이미지를 못 넣음 |

- 제안: A를 걷기 2장으로 먼저 시험하고, 비율이 무너지면 B로 가요. 다운로드는 모델 1개(0.72GB)만 하고, 오너 승인 뒤에 해요. → 3-5에서 시험함.

### 3-5. OpenPose ControlNet 걷기 2장 시험 (2026-12-02, 오너 승인 "Yes, run the test")

| 항목 | 내용 |
|---|---|
| 다운로드 | `control_v11p_sd15_openpose_fp16.safetensors` (722,601,100 bytes), `huggingface.co/comfyanonymous/ControlNet-v1-1_fp16_safetensors` → `~/AI/ComfyUI/models/controlnet/`. SHA-256 `4003c1da…f89c7` 일치, ComfyUI 목록에 보임 |
| 뼈대 | [`poses/chibi_walk.json`](../tools/character-pipeline/poses/chibi_walk.json)(관절 18점 × 2프레임, `male_elementary.png` 위치를 보고 잡은 값) → [`make_pose_skeleton.py`](../tools/character-pipeline/make_pose_skeleton.py) → `art_source/character_pipeline/poses/chibi_walk/pose_0001·0002.png`. 1번은 원본 보폭, 2번은 다리를 바꿈. 전처리 노드·annotator 모델은 쓰지 않음 |
| 클라이언트 | `comfy_generate.py --control-image <뼈대> [--controlnet <파일>] [--control-strength 1.0]`: 노드 12 ControlNetLoader, 13 LoadImage, 14 ControlNetApplyAdvanced를 더하고 KSampler의 positive·negative를 14번에 연결. ControlNet은 1개만 |
| 설정 | img2img(입력 `male_elementary.png`) + ControlNet 강도 1.0, seed 1, steps 20, 512×768, 한 장씩. 프롬프트는 3-2와 같음 |
| 실행 | 4장 모두 종료 코드 0, 각 14~16초. 끝난 뒤 여유 RAM 9.6GB (메모리 문제 없음) |
| 결과 | `generated/male_elementary/walk_cn_d60/frame_0001·0002.png`, `walk_cn_d80/frame_0001·0002.png` |

| denoise | 뼈대를 따름 | 같은 인물로 보임 | 관찰 |
|---|---|---|---|
| 0.6 | **아니요** | 아니요 | 두 장이 거의 같음 — 2번 뼈대(다리 바꿈)를 무시하고 원본 자세를 따름. 회차 가마가 머리 묶음처럼, 가방이 갈색, 소매가 청록으로 바뀜 |
| 0.8 | 일부 | **아니요** | 2번 장의 다리가 바뀜(두 발을 모은 정면 자세에 가까움). 머리가 삐죽머리, 바지가 초록, 1번 장은 컵을 듦 — 다른 아이 |

- **결론: A 방식은 마을 설계 6-3의 확인 관문을 통과하지 못해요.** 자세를 바꿀 만큼 denoise를 올리면 얼굴·옷이 바뀌고("장면마다 얼굴이 다른 사람처럼 보임" = 실패, 마을 설계 2장), 얼굴을 지킬 만큼 낮추면 자세가 안 바뀌어요.
- 걱정했던 몸 비율은 무너지지 않았어요. 두 denoise 모두 2~2.5등신 치비를 유지했어요.
- 시험하지 않은 것: ControlNet 강도·`end_percent` 조절, 다른 seed, 프롬프트 조정. 결과를 크게 바꿀 가능성은 낮다고 보지만 확인은 안 했어요.
- 남은 길(제안): B(기존 외곽선을 선화로 뽑고 다리만 고친 선화 + lineart_anime ControlNet, 모델 0.72GB 추가 다운로드), 또는 결정 283의 Figma AI·코드 움직임(마을 설계 6-3). 고르는 것은 오너예요. → 오너가 B를 고름, 3-6.

### 3-6. 선화(lineart_anime) ControlNet 걷기 2장 시험 (2026-12-02, 오너 선택 "Try B (line art)")

| 항목 | 내용 |
|---|---|
| 다운로드 | `control_v11p_sd15s2_lineart_anime_fp16.safetensors` (722,601,100 bytes), `huggingface.co/comfyanonymous/ControlNet-v1-1_fp16_safetensors` → `~/AI/ComfyUI/models/controlnet/`. SHA-256 `067bf845…ef7c27` 일치. 라이선스는 3-4와 같음(변환본 카드에 표기 없음, 원본 `openrail`) |
| 선화 | [`make_lineart.py`](../tools/character-pipeline/make_lineart.py): 밝기 70 미만을 선으로 보고, 폭 9px보다 두꺼운 어두운 곳(머리카락)은 안쪽을 지움. 검은 바탕 흰 선. 70·95를 비교해 70을 고름. 전처리 노드·annotator 모델 없음 |
| 2번 자세 | `--flip-below 600`: 다리(y 600 아래)를 엉덩이 가운데(x 255) 기준으로 좌우 뒤집은 색 그림·선화. **사람이 다리를 고쳐 그리는 일을 대신한 시험용 편집**이라 신발 방향도 뒤집혀요. 결과: `art_source/character_pipeline/edited/male_elementary_legflip.png`, `lineart/male_elementary(_legflip).png` |
| 설정 | img2img(1번 = 원본, 2번 = 다리 편집본) + 같은 그림의 선화 ControlNet 강도 1.0, seed 1, steps 20, 512×768, 한 장씩. 프롬프트는 3-2와 같음 |
| 실행 | 4장 모두 종료 코드 0, 각 14~15초. 끝난 뒤 여유 RAM 9.4GB |
| 결과 | `generated/male_elementary/walk_la_d35/frame_0001·0002.png`, `walk_la_d50/frame_0001·0002.png` |

| denoise | 자세(2번 편집을 따름) | 같은 인물로 보임 | 관찰 |
|---|---|---|---|
| 0.35 | 예 | **대체로 예** | 회차 가마·바가지 머리·후드·청록 가방·갈색 반바지 유지. 다리 편집의 이음매(반바지 위 y 600)가 매끄럽게 메워짐. 눈이 가늘고 밝아지고 볼 홍조가 빠지며 코·입이 또렷해짐. 양말이 청록으로 바뀜 |
| 0.5 | 예 | 대체로 예 | 0.35와 비슷. 신발 색이 주황·빨강으로 바뀌고 가방 청록이 더 밝아짐 |

- **결론: 3-5(OpenPose)보다 훨씬 나아요.** 두 denoise 모두 같은 아이로 보이고 자세는 편집한 대로예요. 남은 문제는 얼굴(눈·홍조)과 작은 색 변화예요. 마을 설계 6-3의 확인 관문(오너가 보고 통과 여부를 정함)은 아직 거치지 않았어요.
- 배경 자홍색의 Keyness(min(R,B)−G)는 199 이상이라 기존 `SpriteCutout` 기준(140)으로 지워질 값이에요 (계산만 함).
- 새 자세는 여전히 선화(와 색 그림)를 누군가 고쳐야 나와요. 이번에는 다리를 뒤집어 대신했어요.
- 다음 방법(제안): 다리처럼 바꾼 부분만 다시 그리게 하는 마스크 생성(ComfyUI 기본 노드 `SetLatentNoiseMask`). 얼굴은 원본 픽셀 그대로 남아서 얼굴이 달라지는 문제가 없어져요. 추가 다운로드는 없어요. → 3-7에서 시험함.

### 3-7. 다리만 다시 그리기 시험 (2026-12-02, 오너 요청 "Try legs-only")

| 항목 | 내용 |
|---|---|
| 방식 | 1번 프레임 = 원본 `male_elementary.png` 그대로. 2번 프레임 = 다리 편집본에서 **마스크 안(다리)만** 다시 그림 |
| 마스크 | `make_lineart.py --flip-below 600`이 함께 만듦: `edited/male_elementary_legflip_mask.png` (흰색 = 다시 그림). 이음매 20px 위(y 580)부터, 캐릭터 둘레만(알파를 15px 넓힘), 가장자리 흐림 6px. 실제 범위 (126, 565)~(388, 768) |
| 클라이언트 | `comfy_generate.py --mask <PNG>` (`--init-image` 필요): 노드 15 LoadImageMask(red), 16 SetLatentNoiseMask(KSampler 입력), 17 ImageCompositeMasked(입력 그림 위에 마스크 부분만 붙임 → SaveImage). 모두 ComfyUI 기본 노드, 추가 다운로드 없음 |
| 설정 | 3-6과 같음 (선화 ControlNet 강도 1.0, seed 1, steps 20, 512×768, 한 장씩) + 마스크. denoise 0.35 / 0.5 / 0.7 |
| 실행 | 3장 모두 종료 코드 0, 각 12~14초. 끝난 뒤 여유 RAM 5.3GB |
| 결과 | `generated/male_elementary/walk_legs_d35`·`d50`·`d70/frame_0001.png` |
| 얼굴 | **y 540 위 픽셀 차이 0** (세 장 모두, 자홍색에 얹은 입력과 비교). 얼굴·후드·가방은 원본과 똑같아요 |

| denoise | 반바지 평균 RGB (입력 122, 86, 73) | 관찰 |
|---|---|---|
| 0.35 | 126, 74, 64 | 이음매가 메워짐. 반바지가 조금 붉어짐, 양말 흰색, 신발 회색·흰색 |
| 0.5 | 129, 67, 56 | 0.35와 비슷하고 더 붉음 |
| 0.7 | 121, 61, 52 | 가장 붉음. 신발이 빨강으로 바뀜 |

- **결론: 얼굴이 달라지는 문제(3-6)는 해결됐어요.** 대신 다시 그린 다리 쪽 색이 원본보다 붉어져서(자홍색 배경 영향으로 추정, 확인 안 함), 1번(원본)과 번갈아 보이면 반바지·신발 색이 깜빡일 수 있어요. 0.35가 가장 가까워요.
- 시험하지 않은 것: denoise 0.25 이하, 다시 그린 부분의 색을 원본 색에 맞추는 후처리, 배경을 자홍색이 아닌 색으로 바꾸기, 프롬프트의 색 지정. 
- 마을 설계 6-3의 확인 관문(오너 검수)과 투명 PNG 만들기·Sprite Sheet·Unity 연결은 아직 안 했어요.

### 3-8. 다시 그린 부분 색 맞추기 (2026-12-02, 오너 요청 "Add colour matching")

| 항목 | 내용 |
|---|---|
| 스크립트 | [`match_colors.py`](../tools/character-pipeline/match_colors.py) `<생성 PNG> --reference <입력 PNG> --mask <마스크 PNG> --out <PNG>`. 덮어쓰지 않음. 단위 테스트 [`test_match_colors.py`](../tools/character-pipeline/test_match_colors.py) 2개 (마스크 안은 밝기=생성·색=참조, 마스크 밖은 그대로) + 기존 3개 모두 통과 |
| 1차 방식 (버림) | 마스크 안 캐릭터 픽셀의 채널별 평균·표준편차를 참조에 맞춤. 반바지 G가 74 → 75(0.35), 67 → 71(0.5)로 거의 안 바뀜. 반바지는 붉어지고 신발은 밝아져 영역 전체 평균으로는 서로 상쇄되기 때문. 결과는 `walk_legs_d*_cm/`에 남겨 둠 |
| 2차 방식 (채택) | YCbCr로 나눠 **밝기(Y)는 생성 그림, 색(Cb·Cr)은 참조(다리 편집본)** 를 씀. 마스크 안 + 참조 알파 > 128인 곳만. 생성 그림이 참조와 자리가 같을 때(낮은 denoise)만 맞는 방식 |
| 결과 | `generated/male_elementary/walk_legs_d35_chroma`·`d50`·`d70/frame_0001.png`. 세 장 모두 y 540 위는 보정 전과 같음 |

| denoise | 반바지 평균 RGB (입력 122, 86, 73) | 신발 평균 RGB (입력 147, 112, 95) |
|---|---|---|
| 0.35 | 보정 전 126, 74, 64 → **114, 78, 64** | 141, 117, 117 → **152, 113, 100** |
| 0.5 | 129, 67, 56 → 109, 74, 60 | 145, 115, 117 → 151, 113, 100 |
| 0.7 | 121, 61, 52 → 103, 68, 54 | 145, 115, 126 → 150, 115, 101 |

- **결론: 붉은 기는 없어졌어요.** 신발·양말 색은 원본과 거의 같고, 반바지는 색조는 맞지만 생성 쪽 밝기를 써서 조금 어두워요(denoise가 높을수록 더). 원본(1번)과 0.35 보정본(2번)을 나란히 놓으면 같은 아이·같은 옷으로 보여요. 2번의 신발 방향이 반대인 것은 시험용 좌우 뒤집기 편집 때문이에요.
- 지금까지의 2번 프레임 만드는 순서(제안): 다리 고친 그림·선화 → `make_lineart.py`(선화·마스크) → `comfy_generate.py --init-image --mask --control-image --controlnet …lineart_anime… --denoise 0.35` → `match_colors.py`.
- 아직 안 한 것: 오너 검수(마을 설계 6-3), 자홍색 배경을 투명하게 만드는 단계(그래서 `build_spritesheet.py`·Unity로 아직 못 넘김), 밝기까지 맞추는 보정, 사람이 고친 실제 다리 그림으로 시험.

### 3-9. 투명 처리부터 Unity 클립까지 이어서 실행 (2026-12-02, 오너 요청 "Yes, run it")

| 항목 | 내용 |
|---|---|
| 투명 처리 | [`remove_key.py`](../tools/character-pipeline/remove_key.py) `<자홍색 PNG> --out <투명 PNG>`. 덮어쓰지 않음. `SpriteCutout.RemoveKey`와 같은 규칙(키 값 = min(R,B) − G, 140 이상 투명, 80 초과 또는 40 초과+2px 안 배경이면 자홍색 기 빼기)을 Python으로 옮긴 것. **규칙을 바꾸면 두 파일을 같이 고쳐야 해요.** 단위 테스트 [`test_remove_key.py`](../tools/character-pipeline/test_remove_key.py) 4개 + 기존 5개 모두 통과 |
| 2번 프레임 | `generated/male_elementary/walk_legs_d35_chroma_cut/frame_0001.png` (512×768 RGBA). 알파 범위 (149,215)–(368,753), 원본 (144,215)–(368,753)과 발 밑줄 753이 같음. 나란히 놓고 보았을 때 가장자리에 자홍색이 남지 않음 |
| 승인 폴더 | `approved/male_elementary/walk_gen/`: `frame_0001.png` = 원본 `Assets/_Project/Art/Characters/male_elementary.png` 복사, `frame_0002.png` = 위 2번 프레임. 기존 `walk/`는 건드리지 않음. **오너 검수 전이에요** (마을 설계 6-3) |
| Sprite Sheet | `build_spritesheet.py … --fps 4` 종료 코드 0, 경고 0. `sheets/male_elementary/walk_gen_sheet.png`·`.json` (2열 × 1행, 발 밑줄 둘 다 753) |
| Unity 실행 | 이번엔 Unity Editor가 열려 있어 배치 모드를 쓸 수 없었어요(같은 프로젝트를 두 번 열 수 없음). 열린 Editor에서는 `-spriteOverwrite` 인자를 줄 수 없어서 `SpritePipeline.cs`에 메뉴 "NthLife/캐릭터 애니메이션 다시 만들기 (덮어쓰기)"(`RegenerateAll`)를 더했어요. 기존 메뉴·배치 명령은 그대로예요. UnityMCP로 컴파일(오류 0)한 뒤 이 메뉴를 실행 |
| 결과 | 콘솔 "끝: 캐릭터 1명, 덮어쓰기 True", 백업 4개(`backup/20261202-231510/`). 새로 생긴 것: `walk_gen/frame_0001·0002.png`(Sprite, 정렬 7 = 아래 가운데, Mip Map 끔, Alpha Is Transparency), `male_elementary_walk_gen.anim`(4fps, loop, 키 0·0.25초 + 끝 키 0.5초). Controller 상태 3개(idle·walk·walk_gen), 기본 상태 idle. 기존 `.meta`(GUID) 파일은 바뀌지 않음 |

- 2번 프레임 만드는 순서(제안): 다리 고친 그림·선화 → `make_lineart.py` → `comfy_generate.py --init-image --mask --control-image --controlnet …lineart_anime… --denoise 0.35` → `match_colors.py` → `remove_key.py` → `approved/`에 복사 → `build_spritesheet.py` → Unity 메뉴.
- 아직 안 한 것: Play 모드·Animation 창 육안 확인, 오너 검수, 사람이 고친 실제 다리 그림, 밝기 보정.

## 4. Stage C — 캐릭터 참조와 프레임 설계

| 항목 | 내용 |
|---|---|
| 실제 캐릭터 | 있음. `Assets/_Project/Art/Characters/<성별>_<단계>.png` 12장 (512×768 RGBA), 원화 `art_source/characters/` 7장. **시험 대상은 `male_elementary`** (결정 283·마을 설계 6-3의 "남자 초등학생 먼저") |
| 기준 (얼굴·머리·의상·색·스타일) | [`아트_가이드.md`](./아트_가이드.md) 2~4장이 원본이에요 (복사하지 않음). 남자 초등학생: 짙은 갈색 바가지 머리 + 회차 가마, 베이지 후드 반팔, 갈색 반바지, 청록 `#1F7A70` 가방, 외곽선 `#3B2F2A`, 3/4 정면, 일러스트(픽셀아트 아님) |
| 패키지 예시 | 디스크에 없어서 쓰지 않음 |
| 시험 프레임 | [`make_test_frames.py`](../tools/character-pipeline/make_test_frames.py)로 `male_elementary.png`를 변형: Idle 4장(아래 고정 눌림), Walk 6장(아래 가운데 축 ±2~3° 기울임 + 눌림). **새 그림이 아니라 파이프라인 시험용**이고 게임에 쓰지 않아요 |
| 방식 비교 | 프레임별 생성 vs 부위 분리 리그 중 **프레임별 생성**. 오너가 이미 "동작 그림 생성"을 골랐고(결정 283) 아트 가이드 4장도 한 장 Sprite(②) 방식이에요. 생성 모델은 같은 인물을 보장하지 않으므로 자동 검사 + 사람 검수를 둬요 |
| 사람 검수 | 시험 프레임은 자동 검사만 거쳐 `approved/`로 복사했어요. **사람 검수는 하지 않았어요** |

## 5. Stage D — 프레임 검사와 Sprite Sheet

| 항목 | 결과 |
|---|---|
| 스크립트 | [`build_spritesheet.py`](../tools/character-pipeline/build_spritesheet.py). 검사: 이름 `frame_NNNN.png`·빠진 번호, RGBA, 같은 크기, 빈 프레임, 가장자리 닿음(잘림 의심), 바닥 기준선 흔들림(기본 4px). 오류면 시트를 안 만들고 종료 코드 1 |
| 단위 테스트 | [`test_build_spritesheet.py`](../tools/character-pipeline/test_build_spritesheet.py) 3개 통과 (정상 시트·JSON, 빈 프레임 실패, 빠진 번호 실패) |
| Idle | `art_source/character_pipeline/sheets/male_elementary/idle_sheet.png` + `.json`: 4프레임, 512×768 셀, 4열×1행, 4fps, 기준선 753~754px |
| Walk | `.../walk_sheet.png` + `.json`: 6프레임, 3열×2행, 8fps. **경고: 기준선 751~757px** (기울임 변형 때문. 검사가 제대로 잡음) |
| 폴더 | `art_source/character_pipeline/{generated,approved,sheets}/<캐릭터>/<동작>/` (Assets 밖, 원화 폴더와 같은 규칙). 개별 PNG도 유지 |

## 6. Stage E — Figma Remote MCP

| 항목 | 결과 |
|---|---|
| 연결 | `claude mcp list`: `figma: https://mcp.figma.com/mcp (HTTP) - Connected`. 다시 설치하지 않음 |
| 인증 | `whoami` 성공. 팀 플랜 Starter, 좌석 **View** |
| 파일 | 문서에 시안 파일 키 `eqxwgytK0cWR02pFejk7JI`가 있어요 |
| 쓰기 | **하지 않음.** View 좌석은 디자인 파일 편집이 제한되고, Starter는 MCP 호출 한도가 있어요(이전 세션에서 한도 초과). 기준표·검수 보드는 결정 286(JS·JSON 플러그인 적용) 방식이 대안이에요 |

## 7. Stage F — Unity 자동화

| 항목 | 결과 |
|---|---|
| 스크립트 | [`Assets/_Project/Scripts/UI/Editor/SpritePipeline.cs`](../Assets/_Project/Scripts/UI/Editor/SpritePipeline.cs) (기존 Editor 어셈블리 `NthLife.UI.Editor`에 둠. 인수인계의 `Assets/Editor/`는 이 프로젝트에 없음). 메뉴 "NthLife/캐릭터 애니메이션 만들기", 덮어쓰기는 "NthLife/캐릭터 애니메이션 다시 만들기 (덮어쓰기)" (열린 Editor용, 3-9) |
| 수정한 기존 파일 | `CharacterAssets.cs`의 `Import`를 `private` → `internal` (import 설정을 같게 쓰려고. 동작 변화 없음) |
| import 설정 | 기존 `CharacterAssets.Import` 그대로: Sprite, Single, 피벗 아래 가운데, Mip Map 끔, Alpha Is Transparency. Filter는 기본 Bilinear(일러스트라서) |
| 결과물 | `Assets/_Project/Art/CharacterAnim/male_elementary/`: `idle/`·`walk/` 프레임 10장, `male_elementary_idle.anim`(4fps, loop), `male_elementary_walk.anim`(8fps, loop), `male_elementary.controller`(기본 상태 idle), `male_elementary.prefab`(uGUI Image + Animator, 피벗 아래 가운데, 128×192) |
| 바인딩 | 클립은 uGUI `Image.m_Sprite`를 바꿔요 (프로젝트가 uGUI라서, 결정 74). 클립과 Prefab의 Image 스크립트 GUID가 같은 것 확인 |
| 비파괴 | 기본: 있는 `.anim`·`.controller`·`.prefab`과 내용이 다른 프레임은 건너뜀. `-spriteOverwrite`: `art_source/character_pipeline/backup/<시각>/`에 복사한 뒤 같은 에셋을 고쳐 GUID 유지. 삭제 구문 없음 |

실행 명령:

```bash
"/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/MacOS/Unity" -batchmode -quit -accept-apiupdate -projectPath "$PWD" -executeMethod NthLife.UI.Editor.SpritePipeline.GenerateAll -logFile "$PWD/Logs/sprite-pipeline.log"
```

| 실행 | 종료 코드 | 확인 |
|---|---|---|
| 1회차 (`Logs/sprite-pipeline.log`) | 0 | 컴파일 오류 0, 결과물 14개 생성 |
| 2회차, 덮어쓰기 없음 (`sprite-pipeline-rerun.log`) | 0 | "이미 있어 건너뜀" 4건, 결과물 해시 그대로 |
| 3회차, `-spriteOverwrite` (`sprite-pipeline-overwrite.log`) | 0 | 백업 4개 생성, GUID 4개 그대로 |
| 4회차, 열린 Editor에서 덮어쓰기 메뉴 (UnityMCP) | 해당 없음 | 컴파일 오류 0, 백업 4개, `walk_gen` 클립·상태 추가 (3-9) |

- 로그의 `ExitCode: 4`는 스크립트 컴파일 도구(Bee)가 한 번 더 도는 정상 기록이에요.

## 8. Stage G — 남은 확인

| 항목 | 상태 |
|---|---|
| Editor·Play 모드에서 재생해 프레임 속도·루프·피벗·발 위치 보기 | 미완료 (Editor를 열지 않음) |
| 실제 생성 그림으로 전체 경로 | 미완료 (생성은 되지만 쓸 수 있는 그림이 아직 없음, 3-2) |
| Android/iOS 실기기 | 하지 않음 (범위 밖, 서명·ADB는 사용자 권한) |

## 9. 프로젝트 문서와 다른 점

- 인수인계는 ComfyUI로 그림을 만들고 AnimationClip으로 재생하지만, 프로젝트는 Figma AI로 그리고(결정 277) `CharacterView`가 동작마다 2장을 번갈아 보여 주는 방식이에요 (마을 설계 6·7장, 이름 `<성별>_<단계>_<동작>_<1·2>.png`). [`PROJECT_PROFILE.md`](../PROJECT_PROFILE.md) 7-2 MISMATCH-028에 기록했고, 어느 쪽으로 갈지는 오너가 정해요. → 2026-12-04 결정 295: **혼합.** 게임은 2장 교대(`CharacterView`), 2번 그림만 이 파이프라인으로 만들어요. 그래서 `SpritePipeline.cs`의 AnimationClip·Controller·Prefab 단계는 게임에 쓰지 않아요(코드는 그대로 둠).
- 이번 결과물(`CharacterAnim/`)은 `CharacterSet`이 읽는 `Art/Characters/` 바로 아래가 아니라서 지금 게임 화면에 영향이 없어요.

## 10. 사용자가 직접 할 일

1. **SD 1.5 라이선스 원문 읽기**: CreativeML OpenRAIL-M의 사용 제한 조항(3-1). 모델은 받아 두었어요. 시험 생성 명령:

```bash
cd tools/character-pipeline && python3.11 -I comfy_generate.py --ckpt v1-5-pruned-emaonly.safetensors --character male_elementary --animation walk_sd15 --prompt "<프롬프트>"
```

2. **Unity Editor에서 육안 확인**: `male_elementary.prefab`을 Canvas 아래에 놓고 Play, 또는 `.anim`을 Animation 창에서 재생.
3. **Figma 쓰기가 필요하면**: Editor 좌석이 있는 계정·파일인지 확인 (지금은 View).

## 11. 변경 이력

| 버전 | 날짜 | 작성 | 내용 |
|---|---|---|---|
| 0.1.0 | 2026-12-02 | Claude Code | Stage A~G 실행 결과 처음 기록 |
| 0.2.0 | 2026-12-02 | Claude Code | SD 1.5 다운로드(오너 승인)·SHA-256 확인, 첫 512×512 시험 생성 결과 (3-1, 3-2) |
| 0.3.0 | 2026-12-02 | Claude Code | img2img 워크플로·`--init-image` 추가, denoise 0.35/0.5/0.65 시험 결과 (3-3) |
| 0.4.0 | 2026-12-02 | Claude Code | ControlNet 조사: 노드, 모델 파일·크기·라이선스, 전처리, 방식 비교 (3-4) |
| 0.5.0 | 2026-12-02 | Claude Code | OpenPose ControlNet 다운로드(오너 승인)·걷기 2장 × denoise 0.6/0.8 시험 결과 (3-5) |
| 0.6.0 | 2026-12-02 | Claude Code | 선화 ControlNet 다운로드(오너 선택 B)·`make_lineart.py`·걷기 2장 × denoise 0.35/0.5 시험 결과 (3-6) |
| 0.7.0 | 2026-12-02 | Claude Code | 다리 마스크·`--mask` 추가, 다리만 다시 그리기 denoise 0.35/0.5/0.7 시험 결과 (3-7) |
| 0.8.0 | 2026-12-02 | Claude Code | `match_colors.py`(밝기는 생성, 색은 참조)와 테스트 추가, 1차 방식 실패 기록 (3-8) |
| 0.9.0 | 2026-12-02 | Claude Code | `remove_key.py`(투명 처리)와 테스트, `walk_gen` 2장 승인 폴더·시트, 덮어쓰기 메뉴 추가, Unity 클립·상태 생성 (3-9) |
