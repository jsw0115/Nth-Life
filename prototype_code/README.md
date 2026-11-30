# prototype_code: 프로토타입 C# 코드 (임시 폴더)

> - 작성 기준일: 2026-11-29
> - 기준 문서: [`../docs/기술설계_로드맵1단계.md`](../docs/기술설계_로드맵1단계.md)(이하 "기술 설계") 3~7장, [`../docs/게임_흐름.md`](../docs/게임_흐름.md) 4장, [`../docs/개발_가이드.md`](../docs/개발_가이드.md)
> - 반영한 결정: 174(다음 작업은 프로토타입 C# 코드), 175(이 임시 폴더에 두고 옮김), 176(.NET SDK로 컴파일·테스트), 219(2026-11-30 Built-in 2D 프로젝트에 복사)

Unity 프로젝트가 없을 때, 화면이 필요 없는 로직과 Edit Mode 테스트를 먼저 이 폴더에 써 뒀어요 (기술 설계 9장 순서 3~7). Unity 프로젝트를 만든 뒤 옮겨요.

## 폴더

| 폴더 | 내용 | 옮길 곳 |
|---|---|---|
| `Scripts/` | `NthLife.Core` 어셈블리: Core(`IRandom`, `SystemRandom`, `WeightedPicker`), Gauges(`GaugeType`, `GaugeSet`, `GaugeSystem`), Life(`Tendency`, `EffectApplier`, `ChoiceSystem`, `SchoolSystem`, `SchoolLifeSession`, `SlotStart`), DataModels(JSON 데이터 클래스) | `Assets/_Project/Scripts/` |
| `Tests/EditMode/` | `NthLife.Core.Tests` 어셈블리: 규칙 테스트(기술 설계 7-2), 통계 테스트(7-3) | `Assets/_Project/Tests/EditMode/` |
| `dotnet/` | Unity 없이 컴파일·테스트해 보는 확인용 프로젝트 | **옮기지 않아요** |

- `UI/`(화면 View, `PrototypeGameController`, `SafeAreaFitter`)는 UnityEngine·uGUI가 있어야 해서 아직 없어요 (기술 설계 9장 순서 8).
- `.meta` 파일은 Unity가 만들어요. 이 폴더에는 없어요.

## 옮기는 순서 (기술 설계 9장)

1. 저장소 루트에 Built-in 2D 프로젝트를 둬요 (결정 211, 213). 순서 0은 맥 개발 환경 문서 10장이에요.
2. `Scripts/`와 `Tests/EditMode/`를 위 표의 위치로 복사해요. `dotnet/`은 복사하지 않아요.
3. 데이터를 내보내요: `cd tools/data_export && python3 -I convert_prototype.py ../prototype_sim/params_draft_v2.json ../../Assets/_Project/Data/Prototype` (기술 설계 5장).
4. **Window > General > Test Runner**에서 Edit Mode 테스트를 돌려요. 테스트는 `Application.dataPath/_Project/Data/Prototype/`의 JSON을 읽어요.
5. 통계 테스트(`Category("Statistics")`)는 80,000판을 돌려요. 오래 걸리면 Test Runner에서 이 범주를 빼고 돌려요 (기술 설계 7-3 "확인 필요").

## .NET에서 확인하는 법 (결정 176)

```bash
cd prototype_code/dotnet && dotnet test Tests/NthLife.Core.Tests.csproj
```

- `Core/NthLife.Core.csproj`: `Scripts/`를 .NET Standard 2.1, C# 9.0(Unity와 같은 언어 버전, 개발 가이드 4-4)으로 컴파일해요. 경고도 오류로 다뤄요.
- `Tests/NthLife.Core.Tests.csproj`: NUnit으로 `Tests/EditMode/`를 돌려요. 데이터는 저장소의 `data/prototype/`을 읽어요.
- JSON은 Unity에서는 `JsonUtility`(결정 85), .NET에서는 `System.Text.Json`으로 읽어요 (`TestData.cs`의 `#if UNITY_5_3_OR_NEWER`).

**2026-11-29 실행 결과 (.NET SDK 8.0.134, 이 저장소의 작업 환경)**
- 컴파일: 경고 0, 오류 0
- 테스트 35개 모두 통과 (규칙 31개, 통계 4개. `TestCase` 한 줄을 한 개로 셈)
- 통계 테스트 (학교 4곳 × 집안 형편 5단계, 각 4,000판): 20개 값이 모두 [`../docs/프로토타입_수치초안.md`](../docs/프로토타입_수치초안.md) 8장과 ±2%p 안이었어요 (기준은 ±3%p, 결정 101). 예: 과학고 형편1 64.5% (수치 초안 65%), 외고 형편1 66.9% (65%)
- 코드 규칙 확인 스크립트로 한 줄 120자(결정 80)와 메서드 20줄(결정 81)을 넘는 곳이 없는지 봤어요

## 확인하지 못한 것

- ~~Unity에서 컴파일·테스트는 하지 않았어요.~~ → 2026-11-30 순서 1~3을 마쳤어요 (결정 219). `unity test --mode EditMode`(Unity 6000.6.11f1 배치 실행)로 35개가 모두 통과했어요 (9.4초). 통계 테스트 20개 값은 .NET 결과와 같았어요 (예: 과학고 형편1 64.5%, 외고 형편1 66.9%). 오너의 Test Runner 실행(순서 4)은 아직이에요 (결정 209). 이 Mac에는 .NET SDK가 없어서 이날 `dotnet test`는 돌리지 않았어요.
- `Tests/EditMode/NthLife.Core.Tests.asmdef`의 칸(`overrideReferences`, `precompiledReferences`, `defineConstraints`)은 설치한 Unity 버전 문서로 확인하지 않았어요. 2026-11-30 Unity 6000.6.11f1에서 이 asmdef 그대로 컴파일·테스트가 됐어요. Test Runner로 만든 asmdef(기술 설계 7-1)로 바꿔도 돼요.
- `JsonUtility`가 JSON에 없는 필드를 0으로 두는지(기술 설계 5장 확인 필요)는 Unity에서 `DataLoadTests.MissingEffectFieldIsZero`로 확인해요. 2026-11-30 Unity 배치 실행에서 이 테스트가 통과했어요.
- asmdef가 하위 폴더를 어떻게 나누는지(기술 설계 TBD-004)도 Unity에서 확인해요. `NthLife.Core.asmdef`가 `Scripts/` 바로 아래에 있어서, 나중에 만들 `Scripts/UI/`가 UnityEngine 참조가 없는 이 어셈블리에 들어가면 컴파일되지 않아요. 기술 설계 3장대로 `Scripts/UI/`에 `NthLife.UI.asmdef`를 두면 그 폴더만 빠지는지 확인해야 해요. .NET 확인용 `Core.csproj`는 `Scripts/UI/`를 빼고 컴파일해요.

## 구현 메모

- 처리 순서는 게임 흐름 4-2의 9단계와 같아요. `SchoolLifeSession.BeginSlot()`이 1~6번, `Choose`·`ChooseForcedRest`·`ConfirmHospital`이 7~9번이에요.
- 효과는 `highest_ability`를 먼저 적용하고 나머지 게이지를 더해요. Python은 JSON 키 순서대로 적용하지만, 지금 데이터에서 `highest_ability`는 멘탈과만 함께 나와서 결과가 같아요 (`choice_mid_high_school_prep`).
- 무작위 수열은 Python과 달라서 통계 테스트는 ±3%p로 비교해요 (기술 설계 6장). 그래서 통계 테스트만으로는 작은 규칙 차이를 잡기 어려워요. 경계값(성향 2·3, 돈 부족, 두 번째 0 등)은 규칙 테스트로 따로 확인해요.
- 반올림은 `Math.Round`(기본이 짝수 쪽 반올림, Python `round`와 같음)를 써요. 지금 배율(1.2, 0.8)과 정수 효과로는 .5가 나오지 않아서 이 경우를 따로 테스트하지 않았어요.
