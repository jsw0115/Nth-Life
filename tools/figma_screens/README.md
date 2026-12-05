# Figma 화면 시안 플러그인 (MCP 없이 쓰기)

Figma MCP 사용 한도가 차거나 연결이 안 될 때, 이 폴더의 JSON·JS를 Figma 데스크톱 앱의 개발용 플러그인으로 바로 실행해요.
화면 75개, 그림 8개, 장면 6개를 만들어요 (2026-12-02 모의 검사 기준).

## 파일
| 파일 | 내용 |
|---|---|
| `manifest.json` | 플러그인 설명 (네트워크 접근 없음) |
| `code.js` | 화면 정의와 실행 코드. 아래 세 JSON은 `check.js --sync`가 안에 넣어요 |
| `theme.json`, `icons.json`, `scenes.json` | 색, 아이콘, 장면 원본 |
| `check.js` | Figma 없이 하는 모의 검사 |

## 실행 순서
1. 터미널에서 `cd tools/figma_screens && node check.js`. 끝에 "통과"가 나와야 해요. JSON을 고쳤으면 `node check.js --sync`를 먼저 돌려요.
2. Figma 데스크톱 앱에서 시안 파일을 열어요 (`docs/화면_시안_기록.md` 3장의 링크).
3. 메뉴 Plugins → Development → Import plugin from manifest... 에서 `manifest.json`을 골라요.
4. Plugins → Development → "N회차 인생 누락 화면 추가"를 실행해요. 여러 번 실행해도 이미 있는 화면은 건너뛰어요.
5. 끝나면 알림에 추가·교체 수와 글자가 넘치는 화면 이름이 나와요. 그 화면은 눈으로 확인해요.

## 알아 둘 것
- `check.js`는 글자 크기·넘침은 알 수 없어요. 실제 Figma에서만 확인돼요.
- 값을 고칠 때는 원본(JSON)을 고치고 `--sync`로 `code.js`에 옮겨요.
- 이 도구는 Figma MCP 없이 돌아요. MCP로 읽거나 쓰는 작업과 따로예요.
