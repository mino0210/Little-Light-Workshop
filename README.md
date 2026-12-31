# 작은 불빛 공방 · CircuitFlow

[🎬 데모 영상](https://www.youtube.com/watch?v=OAAo1_EIiCA&feature=youtu.be) · [🇯🇵 日本語 README](README-JP.md) · [📖 게임플레이 및 개발 문서](Docs/gameplay.md)

[**웹에서 플레이**](https://small-light-workshop.pages.dev/)　·　[**Android APK**](https://github.com/mino0210/CircuitFlow/releases/download/v1.0.0/Small-Light-Workshop.apk)　·　[릴리스 및 체크섬](https://github.com/mino0210/CircuitFlow/releases/tag/v1.0.0)

회로 타일을 시계 방향으로 돌려 모든 전구에 불을 켜는 퍼즐 게임입니다. 6×6 작업판에서 시작해 10×10까지 커지며, 챕터를 마칠 때마다 복원한 소품이 공방에 놓입니다.

| 공방 | 챕터 선택 | 회로 연결 | 복원 결과 |
|:---:|:---:|:---:|:---:|
| ![공방 시작 화면](Screenshots/Main.png) | ![다섯 챕터](Screenshots/Chapters.png) | ![첫 회로와 회전할 타일](Screenshots/Play.png) | ![첫 회로 별 세 개](Screenshots/Result.png) |

**Unity 6000.3.6f1 · C# · uGUI · Input System · Web / Android · 한국어**

## 제작 배경

게임잼처럼 제한된 시간 안에 한 편의 게임을 완성하는 경험을 해 보고 싶어, 하루 안에 필요한 에셋을 수집·제작하고 게임을 개발했습니다. 완성한 앱은 국내 앱 마켓 **원스토어(ONE store)**에 등록했습니다.

## 첫 회로 플레이

1. 시작 화면을 누르고 1장 첫 번째 회로를 엽니다.
2. 원이 표시된 타일을 한 번 누르면 왼쪽 전원에서 위쪽 전구까지 빛이 이어집니다.
3. 다음 회로에서는 되돌리기, 초기화, 힌트를 사용할 수 있습니다. 되돌려도 회전 횟수는 유지됩니다.

총 5개 챕터에 50개 퍼즐이 있습니다. 15회 이내에 풀면 별 3개, 30회 이내면 2개를 받습니다. 재도전해도 가장 높은 기록이 남습니다.

## 코드 살펴보기

| 관심 영역 | 구현과 확인할 지점 |
|---|---|
| [회로 판정](Source/CircuitBoard.cs) | 상하좌우 연결을 4비트로 표현합니다. 전원부터 서로 마주 보는 포트만 너비 우선으로 탐색해, 힌트와 다른 경로도 모든 전구가 켜지면 인정합니다. |
| [레벨 데이터](Source/WorkshopStages.cs) | 행마다 16진수로 배선을 기록하고 회전할 칸의 목록으로 초기 상태를 만듭니다. 같은 번호가 여러 번 나오면 그만큼 더 회전합니다. |
| [진행과 저장](Source/WorkshopProgress.cs) | 최근 100회 조작을 기억합니다. 저장 데이터를 읽을 때 타일 형태와 레이아웃 버전을 확인하고, 복구가 필요하면 백업을 읽습니다. |
| [입력과 화면 갱신](Source/WorkshopGame.cs) | 안전 영역에 작업판을 맞추고, 회전 후 바뀐 타일과 통전 표시를 갱신합니다. |
| [화면 전환](Source/WorkshopScreens.cs) · [소품](Source/WorkshopProp.cs) | 공방과 도감에서 같은 그림과 소품 좌표를 공유합니다. 수집 기록은 표시 이름과 분리한 ID로 저장합니다. |
| [그래픽](Source/WorkshopDrawing.cs) · [셰이더](Source/WorkshopSoftFocus.shader) | uGUI 메시로 회로와 기호를 그리고 작업판 뒤 배경에 흐림 효과를 적용합니다. |

## 보드 검사 실행

.NET 10 SDK가 설치된 환경에서 저장소 루트에서 실행합니다. Unity 설치나 이미지 파일 없이 동작합니다.

```sh
dotnet run --project Checks
```

[검사 코드](Checks/Program.cs)는 50개 보드의 순서, 시작 상태와 해답, 전원 단절, 3,300개 타일의 회전 가능 여부와 튜토리얼 첫 수를 확인합니다. [Unity 에디터 검사](Source/Editor/WorkshopStageCheck.cs)에는 단자 중복과 힌트 경로 검사도 포함됩니다.

## 공개 범위와 크레딧

게임 로직, 화면 코드, 셰이더와 실행 가능한 보드 검사를 담은 포트폴리오입니다. 스크린샷은 Unity에서 `Assets/Scenes/SampleScene.unity`를 실행해 캡처했습니다. 씬과 원본 아트, 음악, 프로젝트 설정은 포함하지 않아 게임 전체는 위 웹 링크 또는 APK로 체험할 수 있습니다. 두 배포본은 공개용 리팩터링 이전 빌드입니다.

- UI, 효과음, 빛 텍스처 — [Kenney](https://kenney.nl/assets) · [CC0](https://creativecommons.org/publicdomain/zero/1.0/)
- 글꼴 — [배민 연성체](https://github.com/woowabros/Yeonsung), [Patrick Hand](https://github.com/google/fonts/tree/main/ofl/patrickhand) · [SIL OFL 1.1](Credits/FontLicenses.txt)
