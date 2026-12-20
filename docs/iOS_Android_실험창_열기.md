# iOS·Android 실험 창 열기

> - 작성 기준일: 2026년 12월 19일
> - 기준 문서: [`맥_개발환경_구성.md`](./맥_개발환경_구성.md), [`인생방치_개발명세서.md`](./인생방치_개발명세서.md) 2·10장
> - 상태: Draft
> - 적용 대상: Unity 6000.6.11f1 프로젝트의 iOS Simulator와 Android Emulator(AVD) 실행

## 문서 정보

| 항목 | 내용 |
|---|---|
| 문서 ID | DOC-DEV-EXPERIMENT-WINDOWS |
| 문서 체계 역할 | DEVELOPMENT_GUIDE 보완 (모바일 가상 기기에서 실행) |
| 작성 책임 역할 | Codex (조사 보조) |
| 검토·승인 역할 | 프로젝트 오너 |
| 상태 | Draft |
| 버전 | 0.1.0 |
| 적용 여부 | 조건부 |

## 1. 목적

Unity 프로젝트를 iOS Simulator와 Android Emulator 창에서 실행해 화면과 터치를 확인하는 절차예요. 실기기 설치·배포 절차는 [`맥_개발환경_구성.md`](./맥_개발환경_구성.md)와 개발 명세서 10장을 봐 주세요.

## 2. 미리 준비할 것

- 저장소에 정한 Unity 버전 `6000.6.11f1`로 프로젝트를 열어요 (`ProjectSettings/ProjectVersion.txt`).
- Unity Hub에서 해당 에디터에 **iOS Build Support**와 **Android Build Support (OpenJDK, Android SDK & NDK Tools)**가 설치되어 있어야 해요. 모듈 설치 경로는 [`맥_개발환경_구성.md`](./맥_개발환경_구성.md) 1·6장을 봐 주세요.
- iOS는 macOS와 Xcode, Android Emulator는 Android Studio의 Device Manager와 Android 가상 기기(AVD)가 필요해요.
- Unity의 **Device Simulator** 창은 화면 크기·배치 미리보기용이에요. 앱을 iOS 또는 Android 운영체제에서 실행하는 창은 아래 Xcode Device Hub 또는 Android Emulator예요.

## 3. iOS Simulator에서 실행하기

1. Unity에서 프로젝트를 열고 **File > Build Profiles**를 선택해요.
2. **iOS** 프로필을 선택하고 **Switch Profile**을 눌러요. 목록에 iOS가 없으면 iOS Build Support가 설치됐는지 Unity Hub에서 확인해요.
3. Build Profiles의 **Player Settings**를 열고 **iOS > Other Settings > Configuration > SDK Version**을 **Simulator SDK**로 설정해요. 이 설정은 iOS Simulator용 바이너리를 만들어요. 실제 iPhone용 빌드는 **Device SDK**를 선택해야 해요.
4. Build Profiles에서 **Build**를 눌러 Xcode 프로젝트를 내보내요. 저장 위치는 저장소 안에 생성물로 남지 않도록 예를 들어 `/tmp/Nth-Life-iOS-Simulator`처럼 별도 폴더를 사용해요.
5. 내보낸 폴더의 `Unity-iPhone.xcodeproj`를 Xcode에서 열어요.
6. Xcode 도구 막대에서 **Unity-iPhone** 스킴과 원하는 iPhone Simulator 실행 대상을 선택하고 **Run**(▶)을 눌러요. 성공하면 Xcode가 앱을 설치하고 실행하며 Device Hub에 기기 화면을 보여 줘요.
7. 기기 화면을 눌러 터치와 메뉴를 확인해요. Device Hub에서 시뮬레이터를 별도로 열려면 Xcode 메뉴의 **Xcode > Open Developer Tool > Device Hub**를 사용해요. 실행 대상 목록에 원하는 기기나 OS가 없으면 **Xcode > Settings > Components**에서 Simulator 런타임을 설치해요.

Simulator 빌드에는 Apple 계정의 코드 서명이 필요하지 않아요. Xcode의 실행 대상에 실제 iPhone을 선택할 때는 계정과 개발 서명 설정이 필요해요. 시뮬레이터 빌드를 마친 뒤 실제 기기용 빌드를 만들 때는 Unity SDK Version을 **Device SDK**로 되돌려요.

이번 점검에서는 Unity iOS 프로젝트를 Simulator SDK로 내보내고, Xcode에서 **iPhone 18 Pro / iOS 27.3** 실행 대상을 선택해 앱을 실행했어요. Xcode 버전과 설치된 런타임에 따라 목록의 기기·OS 이름은 달라질 수 있어요.

## 4. Android Emulator에서 실행하기

1. Android Studio에서 **Device Manager**를 열어요. 시작 화면에서는 **More Actions > Virtual Device Manager**, 프로젝트가 열려 있으면 **View > Tool Windows > Device Manager**를 선택해요.
2. **Create Device**를 눌러 Phone 하드웨어 프로필을 고르고 **Next**를 눌러요.
3. 사용할 Android 시스템 이미지를 고르고, 다운로드가 필요하면 설치한 뒤 **Next > Finish**를 눌러 AVD를 만들어요.
4. Device Manager의 AVD 행에서 **Launch**(▶)를 눌러 Emulator 창을 켜고, 홈 화면이 뜰 때까지 기다려요.
5. Unity로 돌아가 **File > Build Profiles**에서 **Android** 프로필을 선택하고 **Switch Profile**을 눌러요.
6. **Run Device**에서 켜 둔 에뮬레이터를 골라요. 목록에 없으면 기기를 먼저 시작하고 **Refresh**를 눌러요.
7. **Build And Run**을 눌러 APK를 만들고 에뮬레이터에 설치·실행해요. 실행할 씬이 Build Profiles의 씬 목록에 포함되어 있는지도 확인해요.

Android Build Support는 Unity가 Android 빌드를 만드는 데 필요한 도구예요. 그래픽 에뮬레이터 창은 Android Studio에서 AVD를 만들고 시작해야 사용할 수 있어요. 이 프로젝트의 Android 패키지 ID는 `com.sw.nthlife`예요 (`ProjectSettings/ProjectSettings.asset`).

## 5. 확인과 문제 해결

- **iOS 기기 목록에 시뮬레이터가 없음:** Xcode의 Simulator 런타임 설치 여부와 Unity iOS Build Support를 확인해요.
- **Xcode가 iOS Simulator 빌드에 실패함:** Unity iOS의 SDK Version이 **Simulator SDK**인지, 내보낸 Xcode 프로젝트를 열었는지 확인해요. Device SDK로 빌드한 결과물은 iOS Simulator에서 실행할 수 없어요.
- **Android Run Device가 비어 있음:** Android Studio에서 AVD를 먼저 실행한 다음 Build Profiles에서 **Refresh**를 눌러요. Android SDK/NDK/JDK 모듈 설치도 확인해요.
- **앱은 실행되지만 화면이 검거나 씬이 다름:** Build Profiles의 씬 목록과 현재 활성 빌드 프로필을 확인해요.
- 가상 기기는 화면·기본 입력 확인에 편리하지만 실제 기기의 성능이나 센서·하드웨어 동작을 모두 재현하지는 못해요. 하드웨어 기능은 실기기에서도 확인해요.

## 6. 관련 문서와 공식 안내

- [`맥_개발환경_구성.md`](./맥_개발환경_구성.md): Unity·Xcode·Android Build Support 설치와 실기기 설치
- [`인생방치_개발명세서.md`](./인생방치_개발명세서.md) 10장: Android·iOS 빌드와 출시
- [Unity 6000.3 `PlayerSettings.iOS.sdkVersion`](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/playersettings/ios/sdkversion): Simulator SDK와 Device SDK
- [Unity 6000.6 Android 빌드 절차](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/android/building-and-delivering/build-process): Build Profiles와 Build And Run
- [Apple: 시뮬레이터 또는 실제 기기에서 앱 실행](https://developer.apple.com/documentation/xcode/running-your-app-on-simulated-or-physical-devices): Xcode 실행 대상 선택과 Run
- [Android Studio: 가상 기기(AVD) 만들고 관리하기](https://developer.android.com/studio/run/managing-avds): Device Manager와 Emulator

## 7. 미확정 사항

| ID | 내용 | 확인 방법 | 담당 역할 | 상태 |
|---|---|---|---|---|
| TBD-001 | Android Studio와 AVD가 이 Mac에 설치·구성되어 있는지 | Android Studio Device Manager에서 실행 가능한 AVD 확인 | 프로젝트 오너 | Open |

## 8. 변경 이력

| 버전 | 날짜 | 변경자 역할 | 내용 |
|---|---|---|---|
| 0.1.0 | 2026-12-19 | Codex | iOS Simulator와 Android Emulator 실행 절차를 작성 |
