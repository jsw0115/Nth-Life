# Claude Code 작업 인수인계 — 기존 환경에서 이어서 진행

> 목적: macOS Apple Silicon / 통합 메모리 16GB에서 2D 캐릭터의 원화, 프레임, Sprite Sheet, Unity AnimationClip 생성 파이프라인을 완성한다.

## 0. 현재 사용자 진행 상태(반드시 존중)

사용자는 다음 작업을 이미 진행했다고 보고했다.

- Claude Code는 이미 설치되어 있다. 다시 설치하지 않는다.
- ComfyUI 설치 안내의 3-3 단계까지 우선 진행했다. 즉, ComfyUI 소스/가상환경/의존성 설치 및 실행을 시도했을 가능성이 있다. 단, 실제 실행 성공과 MPS 활성화는 확인되지 않았다.
- 이전 안내 중 Python 관련 명령어와 스크립트 실행도 일부 진행했다. 정확한 파일과 실행 결과는 확인되지 않았다.
- 목표는 **캐릭터 스프라이트 및 애니메이션 자동 생성**이다.

따라서 이 작업은 신규 설치가 아니라 **현재 상태 감사 → 누락된 부분만 보완 → 단계별 파이프라인 구현** 순서로 진행한다. 설치된 것을 중복 설치하거나 사용자 파일을 덮어쓰지 않는다.

## 1. 작업 역할

너는 프로젝트 내부의 개발 자동화 에이전트다. 이미지 추론은 로컬 ComfyUI가 담당하고, 파일 처리/스프라이트 조립은 Python, 디자인 컨텍스트는 Figma Remote MCP, AnimationClip 생성은 Unity Editor CLI가 담당한다. Claude 자체에 이미지 생성 기능이 있다고 가정하지 않는다.

## 2. 하드웨어 제약과 기본 원칙

- macOS Apple Silicon (`arm64`), 통합 메모리 16GB
- NVIDIA CUDA를 설치하거나 설정하지 않는다. Apple MPS 지원 여부를 확인한다.
- 처음에는 SD 1.5급의 작은 모델, 512×512, batch 1, 한 장씩 생성하는 저메모리 설정을 사용한다.
- SDXL, 비디오 모델, AnimateDiff, LoRA 학습, 고해상도 업스케일, 여러 ControlNet 동시 사용은 기본 금지한다. 필요성이 생기면 메모리 영향을 먼저 보고한다.
- 모델, LoRA, 커스텀 노드의 라이선스와 상업적 사용 가능 여부를 확인하고 `docs/MODEL_LICENSES.md`에 출처를 기록한다.
- 이미지가 무료로 내려받아진다는 이유만으로 상업적 사용이 허용된다고 판단하지 않는다.

## 3. 시작 전 조사 — 변경 금지 단계

먼저 다음을 실행하고 결과를 요약한다. 이 단계가 끝나기 전에는 설치/파일 수정/생성 작업을 하지 않는다.

```bash
uname -m
sw_vers
system_profiler SPHardwareDataType
command -v claude && claude --version
command -v python3.11 && python3.11 --version
command -v python3 && python3 --version
command -v brew && brew --prefix
command -v node && node --version
ls -ld "$HOME/AI/ComfyUI" 2>/dev/null || true
ls -l "$HOME/AI/ComfyUI/.venv/bin/python" 2>/dev/null || true
curl -fsS --max-time 3 http://127.0.0.1:8188/system_stats | head -c 500 || true
claude mcp list 2>/dev/null || true
ls -1 /Applications/Unity/Hub/Editor 2>/dev/null || true
```

추가로 현재 작업 폴더를 조사한다.

- `pwd`, `git status --short`, `find . -maxdepth 3 -type f`를 사용해 프로젝트 구조를 확인한다.
- Unity 프로젝트는 `ProjectSettings/ProjectVersion.txt`와 `Packages/manifest.json`으로 확인한다.
- `CLAUDE.md`, `README.md`, `Assets/Editor/` 및 기존 Python 스크립트가 있으면 먼저 읽는다.
- Unity 프로젝트가 여러 개면 최근 수정일이나 폴더 이름만으로 임의 선택하지 말고 후보를 보고한다.
- 사용자 프로젝트가 아닌 이 패키지의 `examples/`는 테스트 참조 자료다. 실제 게임 캐릭터로 간주하거나 원본 에셋을 대체하지 않는다.

진단 결과를 `docs/SPRITE_PIPELINE_STATUS.md`에 기록한다. 기존 `docs/`가 없다면 안전하게 만든다.

## 4. 변경 안전 규칙

1. 기존 `CLAUDE.md`, `README.md`, `.gitignore`, Unity 에셋, ComfyUI 모델을 덮어쓰지 않는다.
2. 수정 전 `git status --short` 확인 및 백업을 수행한다. Git 저장소가 아니라면 수정 파일의 `.bak-YYYYMMDD-HHMMSS` 백업을 만든다.
3. 새 문서/스크립트는 가능한 한 `tools/character-pipeline/` 또는 사용자가 지정한 폴더에 추가한다.
4. 패키지 예시 파일을 실제 게임 Assets로 복사하기 전에 기존 게임의 캐릭터 스타일과 폴더 규칙을 확인한다. 예시 이미지는 테스트/레이아웃 참고용임을 명시한다.
5. 실행하지 않은 작업을 완료했다고 쓰지 않는다. 오류 로그와 실제 경로를 보고한다.
6. 사용자 승인 없이 모델 수 GB 다운로드, 유료 API 연결, 라이선스가 불명확한 에셋의 상용 배포를 진행하지 않는다.

## 5. 단계별 실행 계획

### Stage A — 현재 환경 확인 및 스크립트 차이 분석

- `ComfyUI`의 실제 경로, Python 가상환경, torch, MPS, requirements 설치 상태를 확인한다.
- ComfyUI 서버가 이미 실행 중이면 재기동하지 않고 `/system_stats`와 `/object_info`를 확인한다.
- 서버가 꺼져 있으면 기존 환경을 사용해 실행하고 로그를 저장한다. 새 설치는 누락이 확인된 경우에만 한다.
- Pillow가 설치된 Python 환경을 확인한다. ComfyUI venv와 프로젝트 유틸 venv를 혼용하지 않는다.
- 이 패키지의 `scripts/`와 프로젝트 안의 기존 스크립트가 있으면 비교하고, 기능이 겹치는 경우 새 복제본을 만들지 말고 기존 스크립트를 보완한다.
- Python 버전이 3.11이 아닌 경우, 사용자의 현재 설치가 정상이라면 무조건 3.11로 바꾸지 않는다. ComfyUI 호환성에 문제가 있는지 먼저 판단한다.

### Stage B — ComfyUI 워크플로 준비

- `models/checkpoints/`에 모델이 존재하는지 확인한다. 파일명/크기만 보고 모델의 라이선스를 추측하지 않는다.
- 모델이 없으면 즉시 수 GB를 다운로드하지 말고, 필요한 모델 후보/용량/라이선스/상업적 사용 조건을 보고한다. 사용자가 이미 보유한 모델을 우선한다.
- ComfyUI UI에서 기본 text-to-image 워크플로를 만들고, `Workflow > Export Workflow (API)`로 API JSON을 저장한다.
- JSON은 `workflows/character_base_api.json`에 보관하되 기존 파일이 있으면 덮어쓰지 않는다.
- Positive/Negative CLIPTextEncode, KSampler seed, SaveImage 노드 ID 및 입력 키를 확인해 설정 파일에 기록한다.
- API JSON은 UI 저장 JSON이 아니라 API-format인지 검증한다.
- 첫 테스트는 512×512, batch 1, 1장만 실행한다.
- 서버가 `/prompt`, `/history/{prompt_id}`, `/view` 호출에 정상 응답하는지 확인한다.

### Stage C — 캐릭터 참조와 프레임 설계

- 실제 게임 프로젝트의 원본 캐릭터를 우선 찾는다. `assets/references/` 등의 기존 폴더도 확인한다.
- 실제 캐릭터가 없다면 이 패키지의 `examples/reference/character_reference.png`는 샘플 예제로만 쓴다. 사용자의 공식 캐릭터로 설정하지 않는다.
- 캐릭터 기준 문서에 얼굴, 머리, 의상, 체형, 색상 팔레트, 액세서리, 카메라 방향, 픽셀/일러스트 스타일을 기록한다.
- 원본 이미지는 읽기 전용으로 취급하고 복사본에서 작업한다.
- 목표 애니메이션은 우선 `Idle`, `Walk`만 검증하고, 이후 `Run`, `Jump`, `Attack`, `Hit`, `Die`를 확장한다.
- 모델이 동일 인물의 프레임 일치를 보장하지 않음을 명시한다. 프레임 생성 후 자동 검사와 사람의 육안 검수를 둔다.
- 16GB 환경에서는 우선 별도 프레임별 생성 또는 레이어 분리/Unity 2D Animation Rig 방식을 비교해 메모리와 품질 측면에서 더 적합한 방식을 선택한다.

### Stage D — Python 프레임 정리 및 Sprite Sheet

- 입력 프레임은 `generated/<Character>/<Animation>/`, 검수 승인 프레임은 `approved/<Character>/<Animation>/`으로 분리한다.
- 파일명은 `frame_0001.png` 형식으로 자연 정렬 가능하게 한다.
- 이미지 크기, RGBA/투명도, 프레임 수, alpha bbox, 바닥 기준선, 잘림, 빈 프레임을 검사한다.
- Sprite Sheet를 만들 때 셀 크기를 고정하고, 여백/열 수/행 수/프레임 순서를 JSON 메타데이터로 기록한다.
- 프레임은 개별 PNG도 유지한다. Unity AnimationClip은 개별 PNG 입력을 기준으로 한다.
- 샘플 프레임은 `examples/sample_frames/SampleHero/`에 있으므로, Python 스크립트를 샘플에 실행해 결과와 메타데이터를 검증한다. 원본 예시 파일은 수정하지 않는다.
- 기존 `build_spritesheet.py`가 있으면 검사한 뒤 재사용한다.

### Stage E — Figma Remote MCP

- Figma는 Remote MCP를 우선 사용한다. 기본 엔드포인트는 `https://mcp.figma.com/mcp`다. 데스크톱 앱을 필수로 요구하지 않는다.
- `claude plugin install figma@claude-plugins-official`로 설치된 플러그인이 있는지 먼저 확인한다. 이미 설치되어 있으면 중복 설치하지 않는다.
- 플러그인이 없으면 공식 문서 방식으로 Remote MCP를 추가하고, `/mcp`에서 사용자 브라우저 인증이 필요한 경우 사용자가 인증하도록 안내한다. 토큰/인증 파일을 문서나 Git에 저장하지 않는다.
- Figma 파일 URL이 프로젝트 문서나 환경에 존재하는지 확인한다. 없으면 임의의 파일을 만들거나 계정에 쓰기 작업을 하지 말고, 연결 상태와 다음 필요 입력을 기록한다.
- Figma에서 캐릭터 기준표, 표정 시트, 프레임 검수 보드를 만들 수 있으면 실제 파일/권한/무료 플랜의 범위를 먼저 확인한다.
- 디자인 변경은 새 페이지/프레임에 초안 작성하고 기존 원본 프레임은 변경하지 않는다.

### Stage F — Unity 스프라이트 및 AnimationClip 자동화

- Unity 설치 경로를 `/Applications/Unity/Hub/Editor/<version>/Unity.app/Contents/MacOS/Unity`에서 탐색한다.
- 실제 Unity 프로젝트는 `ProjectSettings/ProjectVersion.txt`로 버전을 확인한다. 버전을 추측하지 않는다.
- 기존 프로젝트의 `Assets/Editor/`와 C# 스크립트를 조사한다. 기존 SpritePipeline 또는 애니메이션 생성기가 있으면 중복 파일을 만들지 않는다.
- `SpritePipeline.cs`는 `Assets/Editor/` 아래에 두고 프로젝트의 실제 폴더 경로에 맞게 조정한다.
- 현재 템플릿 코드에 기존 `.anim`, `.controller`, `.prefab`을 삭제하는 구문이 있는지 확인한다. 사용자의 기존 결과물을 무조건 삭제/재생성하지 않도록 안전한 백업 또는 명시적 덮어쓰기 옵션을 추가한다.
- 개별 프레임 PNG를 Unity 입력 폴더로 복사하고 Sprite import settings(타입, PPU, Filter Mode, Compression, Pivot)를 프로젝트에 맞게 설정한다. 픽셀아트는 Point, 일반 일러스트는 Bilinear 등 실제 스타일에 맞게 선택한다.
- Unity batch 실행에는 `-batchmode`, `-quit`, `-projectPath`, `-executeMethod`, `-logFile`을 사용한다. 필요한 경우 `-accept-apiupdate`를 함께 사용한다.
- Unity CLI 종료 코드와 로그를 확인하고, AnimationClip/Controller/Prefab 파일이 실제 생성됐는지 검사한다.
- 실행 예시는 아래와 같으며 경로는 실제 탐색 결과로 치환한다.

```bash
"$UNITY_EDITOR" -batchmode -quit -accept-apiupdate \
  -projectPath "$UNITY_PROJECT" \
  -executeMethod SpritePipeline.GenerateAll \
  -logFile "$UNITY_PROJECT/Logs/sprite-pipeline.log"
```

### Stage G — 최종 검증 및 보고

- 샘플 `Idle`, `Walk`을 이용해 먼저 전체 경로를 끝까지 테스트한다.
- 생성된 스프라이트 시트 PNG와 JSON, Unity `.anim`, `.controller`, `.prefab`, 로그를 확인한다.
- 가능하면 Unity Editor 또는 게임 플레이 모드에서 애니메이션을 직접 재생해 프레임 속도/루프/피벗/발 위치를 확인한다.
- Android/iOS 실기기 테스트는 개발자 옵션/ADB/Xcode 서명 등 사용자 권한이 필요한 단계와 분리한다. CLI 빌드 성공을 실기기 테스트 성공이라고 표현하지 않는다.
- 최종 결과를 `docs/SPRITE_PIPELINE_STATUS.md`에 기록한다. 설치/이미지 생성/Figma/Unity 각각에 대해 `완료`, `부분 완료`, `미완료`, `사용자 조치 필요` 상태를 표시한다.

## 6. 완료 기준

아래 항목이 실제로 확인되어야 완료로 보고한다.

- [ ] 기존 ComfyUI 가상환경의 torch/MPS 상태 확인
- [ ] ComfyUI 서버 API 응답 확인
- [ ] API 형식 workflow JSON 확보 및 node ID 기록
- [ ] 단일 512×512 테스트 이미지 생성 및 로컬 저장
- [ ] 실제 캐릭터 참조 파일/기준 문서 확인
- [ ] 샘플 Idle/Walk 프레임의 Sprite Sheet와 JSON 생성
- [ ] Unity 프로젝트 버전/경로 확인
- [ ] Unity AnimationClip / AnimatorController / Prefab 생성 확인
- [ ] 기존 에셋 비파괴 처리 확인
- [ ] Figma Remote MCP 연결 상태 확인 또는 인증 대기 기록
- [ ] `docs/SPRITE_PIPELINE_STATUS.md`에 결과 및 남은 작업 기록

## 7. 최종 보고 형식

1. 이미 정상 작동한 항목
2. 보완/수정한 파일과 이유
3. 실행한 명령어(민감정보 제외)
4. 생성된 이미지/시트/Unity 에셋 경로
5. Figma MCP 연결 상태
6. 발견한 오류와 해결 결과
7. 사용자가 직접 해야 하는 작업만 별도 정리
8. 다음 실행에 필요한 단 하나의 추천 작업

작업을 시작하라. Stage A 진단 후, 문제가 없고 사용자 승인이 필요하지 않은 단계는 Stage B부터 G까지 순서대로 계속 수행하라. 모델 다운로드/라이선스/계정 인증/원본 에셋 변경처럼 사용자의 명시적 선택이나 브라우저 승인이 필요한 단계만 멈추고, 나머지 독립 작업은 계속 진행하라. 각 단계 사이에 확인 질문을 반복하지 말고, 실행한 결과와 미완료 사유를 `docs/SPRITE_PIPELINE_STATUS.md`에 누적 기록하라.
