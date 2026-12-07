
# AI Playtest Observation Guide

## 1. Observation Principle

Unity Game View에서 실제로 확인한 내용을 기록한다.

모든 판단은 실제 화면, 입력 결과, 콘솔 로그를 근거로 작성한다.

## 2. Screen Observation

다음 내용을 확인한다.

- 최초 실행 화면
- 메인 메뉴
- 게임 HUD
- 캐릭터 및 시설
- 업그레이드 메뉴
- 재화 표시
- 보상 팝업
- 설정 화면
- 종료 화면

## 3. Input Observation

- 버튼을 찾을 수 있는가?
- 터치 위치가 적절한가?
- 터치 후 반응이 있는가?
- 같은 버튼을 반복해서 누르게 되는가?
- 팝업이 조작을 방해하는가?
- 터치 영역이 지나치게 작은가?

## 4. Idle Game Observation

- 재화 획득
- 재화 소비
- 업그레이드
- 성장 변화
- 보상 획득
- 반복 플레이
- 오프라인 보상
- 재접속
- 진행 정체

해당 기능이 실제로 노출되거나 검증된 경우만 기록한다.

## 5. Evidence Log

| Time | Screen | Action | Result | Evidence | Status |
|---|---|---|---|---|---|
| | | | | | |

## 6. Problem Classification

- BUG: 실제 구현 오류
- UX: 사용 편의성
- UI: 화면과 메뉴 구성
- GAME DESIGN: 게임 구조 및 재미
- IDLE SYSTEM: 방치형 시스템
- BALANCE: 성장 및 보상 밸런스
- MONETIZATION: 광고 및 결제
- POLISH: 세부 완성도

## 7. Evidence Status

OBSERVED:
실제 입력 또는 화면에서 확인된 내용.

INFERRED:
확인된 행동을 기반으로 한 AI 추론.

NOT_TESTED:
실행하지 않은 항목.

BLOCKED:
실행 환경 또는 MCP 문제로 테스트하지 못한 항목.

## 8. Screenshot Policy

주요 화면 전환과 문제 발생 시 스크린샷을 저장한다.

스크린샷 파일명은 다음 형식을 사용한다.

tester-001-001.png
tester-001-002.png

이미지를 저장하지 못한 경우 실제 저장된 것처럼 표시하지 않는다.

