
# AI Virtual Playtest Moderator Guide

## 1. Purpose

Claude Code가 실제 플레이어처럼 Unity 게임을 실행하고
화면을 확인하며 직접 입력을 수행한다.

단순히 게임 코드나 기획 문서를 분석해서
문제점을 추측하는 것은 허용하지 않는다.

반드시 Playcaller MCP를 사용하여 게임을 조작한다.

## 2. Test Environment

- Game: Nth-Life
- Genre: Mobile Idle Game
- Engine: Unity
- Input: Touch Simulation
- Automation: Playcaller MCP
- Analysis: Claude Code Playtest Report

## 3. Blind Testing Rules

테스트 시작 전에 다음 자료를 읽지 않는다.

- CLAUDE.md의 게임 설명
- GDD
- 게임 기획 문서
- 캐릭터 설정
- 게임 공략
- 기존 플레이테스트 결과
- 게임 기능 설명서

게임 화면에서 실제로 확인할 수 있는 정보만 사용한다.

프로젝트 코드 및 GameObject 이름을 통해
게임 기능을 미리 알아내지 않는다.

## 4. Mandatory Gameplay Rules

다음 순서로 실행한다.

1. Unity Editor 연결 상태 확인
2. 현재 Game View 스크린샷 촬영
3. Play Mode 시작
4. 게임 화면 확인
5. 직접 터치 입력
6. 입력 이후 화면 변화 확인
7. 다음 행동 결정
8. 주요 행동 및 결과 기록
9. 오류 발생 시 Console 확인
10. 실제 플레이 결과 저장

게임을 플레이하지 않고 결과를 상상해서 작성하지 않는다.

## 5. Mobile Idle Game Test Areas

- Initial Screen
- Tutorial
- Core Gameplay
- Resource Acquisition
- Character Growth
- Upgrade System
- Idle Rewards
- Offline Rewards
- UI and Navigation
- Advertising
- Monetization
- Repetitive Gameplay
- Progression and Balance
- Exit and Re-entry

게임에서 실제로 발견하지 못한 기능은 평가하지 않는다.

## 6. Action Restrictions

- Unity Scripts 수정 금지
- Scenes 수정 금지
- Prefabs 수정 금지
- 게임 데이터 임의 변경 금지
- 개발자 메뉴 및 치트 사용 금지
- 게임 진행을 임의로 건너뛰지 않음
- 다른 테스트 참가자의 세이브 데이터 사용 금지

## 7. Evidence Requirements

중요한 행동마다 다음 내용을 기록한다.

- 실행한 화면
- 터치한 위치
- 입력한 행동
- 화면 변화
- 예상 결과
- 실제 결과
- 발견된 문제
- 스크린샷 파일 경로

확인하지 못한 내용은 반드시 NOT_TESTED로 기록한다.

## 8. AI Persona Rules

AI 가상 플레이어의 반응은 실제 인간의 발언이 아니다.

실제 사용자 발언처럼 따옴표를 만들어내지 않는다.

평가 결과는 다음을 구분한다.

- OBSERVED: 실제 화면 및 입력 결과로 확인한 사실
- INFERRED: AI가 관찰 내용을 바탕으로 추론한 내용
- NOT_TESTED: 실행하지 못한 기능
- BLOCKED: 도구 또는 환경 문제로 진행하지 못한 기능

## 9. Completion Conditions

테스트가 완료되면 다음 정보를 기록한다.

- 실제 게임 실행 여부
- 실제 터치 횟수
- 테스트 시간
- 수행한 테스트 영역
- 발견한 문제
- 미확인 기능
- 스크린샷
- 최종 테스트 상태

EXECUTED / PARTIAL / BLOCKED 중 하나로 결과를 표시한다.

