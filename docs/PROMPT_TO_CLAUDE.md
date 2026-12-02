# 복사해서 Claude Code에 입력할 프롬프트

아래 문장을 복사해 Claude Code CLI에 붙여 넣으세요. 압축 해제한 폴더의 실제 경로가 다르면 경로만 변경합니다.

```text
현재 열려 있는 Unity 게임 프로젝트를 기준으로 캐릭터 스프라이트/애니메이션 자동화 작업을 이어서 진행해줘. 먼저 `~/Projects/character-sprite-claude-handoff/START_HERE_CLAUDE.md`와 `~/Projects/character-sprite-claude-handoff/docs/CURRENT_STATE.md`를 읽어.

내 환경은 macOS Apple Silicon, 통합 메모리 16GB이고 Claude Code는 이미 설치되어 있어. ComfyUI는 이전 안내의 3-3 단계까지 진행했고, 중간에 Python 관련 명령과 스크립트도 일부 실행했으니 설치를 반복하지 말고 현재 상태와 기존 파일부터 검증해.

패키지의 `examples/` 안에 SampleHero 캐릭터 기준 이미지와 Idle/Walk 개별 프레임, Sprite Sheet 예시가 있어. 이 파일은 파이프라인 검증용 placeholder야. 실제 프로젝트에 공식 캐릭터가 있으면 반드시 실제 캐릭터를 우선 사용하고, 예시 이미지를 상용 게임 에셋으로 대체/복사하지 마.

`START_HERE_CLAUDE.md`의 Stage A부터 G까지 순서대로 수행해. 먼저 Stage A 진단을 하고, 문제가 없으면 확인 질문 없이 안전하게 이어서 진행해. 설치된 도구는 재설치하지 말고, 기존 CLAUDE.md/Unity 에셋/ComfyUI 모델/스크립트를 덮어쓰거나 삭제하지 마. 충돌이 있으면 백업과 변경안을 먼저 준비하고 실제 파일 변경은 비파괴 방식으로 해. RAM 16GB에 맞게 저메모리·한 번에 한 이미지 설정을 사용해.

Figma Remote MCP는 공식 Figma 플러그인 또는 공식 Remote MCP endpoint로 확인하고, 브라우저 인증이 필요하면 내게 직접 인증하도록 안내해. Unity 프로젝트와 Editor 버전을 실제 파일에서 확인하고, 실행하지 않은 결과를 완료했다고 보고하지 마. 최종 현황은 프로젝트 내 `docs/SPRITE_PIPELINE_STATUS.md`에 작성해줘.
```
