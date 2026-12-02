# Claude 인수인계 패키지 — 먼저 읽기

이 폴더는 기존 게임 프로젝트에 덮어쓰는 프로젝트가 아니라, Claude Code에 전달할 작업 지침·자동화 스크립트·샘플 이미지를 모은 별도 인수인계 자료입니다.

## 사용 순서

1. ZIP을 별도 위치에 압축 해제합니다. 예: `~/Projects/character-sprite-claude-handoff/`
2. 기존 Unity 게임 프로젝트 폴더에서 터미널을 열고 `claude`를 실행합니다.
3. 이 패키지의 `PROMPT_TO_CLAUDE.md` 파일을 열고 코드 블록 안의 프롬프트를 복사해 Claude Code CLI에 입력합니다.
4. 압축 해제 위치가 예시와 다르면 프롬프트 안의 `~/Projects/character-sprite-claude-handoff` 경로만 실제 경로로 바꿉니다.

예시 압축 해제 명령:

```bash
mkdir -p ~/Projects
unzip ~/Downloads/character-sprite-claude-handoff.zip -d ~/Projects
```

기존 프로젝트에서 Claude를 실행하는 예시:

```bash
cd "/실제/경로/기존-Unity-프로젝트"
claude
```

## 사용자가 이미 진행한 상태

- macOS Apple Silicon, 통합 메모리 16GB
- Claude Code 설치 완료
- ComfyUI 설치/실행 안내의 이전 단계 3-3까지 진행했다고 보고함
- 중간에 안내된 Python 명령도 일부 실행함
- 정확한 설치 성공 여부, MPS 사용 여부, ComfyUI 모델/워크플로, Unity 버전은 Claude가 현장에서 검증해야 함

**중요:** Claude가 환경을 점검하기 전에는 Homebrew, Python, PyTorch, ComfyUI, Pillow를 다시 설치하거나 기존 파일을 덮어쓰지 않도록 합니다.
