# DIGDIG DEEP (디그디그 딥)

광부 세 명이 땅을 한 줄씩 자동으로 깨며 끝없이 내려가는 **방치형 채굴 RPG**입니다.
블록을 깨서 번 골드로 강화하고, 보석으로 도구를 뽑아 합성하고, 막히면 환생해서 영구 강화를 쌓아 더 깊이 내려갑니다.

**[APK 다운로드 (Android, 0.4.3)](https://drive.google.com/file/d/1dIlDsQ-QRhikPsqq2Eq1ry8Jgocv53Xk/view?usp=sharing)**

![플레이 화면: 채굴, 암반, 도구, 환생](Screenshots/overview.png)

## 게임 흐름

```
블록 채굴 → 골드 → 강화(파워·속도·수익) → 더 깊이
   ↓ 광석·암반에서 보석
도구 뽑기 → 장착 → 같은 등급끼리 합성
   ↓ 강화만으로 막히면
환생 → 환생석 → 영구 강화 → 다음 회차는 더 빠르게
```

| 시스템 | 내용 |
|---|---|
| 기본 공격 | 광부가 가장 가까운 블록을 찾아가 자동으로 친다. 골드로 파워·속도·수익 강화 |
| 도구 4종 | 곡괭이(한 칸, 암반 1.5배) · 삽(가로로 넓게) · 드릴(아래로 세 칸 관통) · 다이너마이트(주변 3×2 폭발) |
| 뽑기·합성 | 보석 20개로 뽑기, 같은 등급 두 개를 합치면 한 등급 위 (D~X 8등급) |
| 암반 | 25m마다 가로 전체를 막는 한 덩어리 벽. 깨면 보석 10개 |
| 환생 | 첫 암반(25m)을 넘으면 가능. 깊이·골드·기본 강화 초기화, 도구·보석·환생석·영구 강화 유지 |
| 영구 강화 | 환생석으로 파워·속도·수익 배율을 영구히 올림 |
| 그 밖에 | 탭 가속(최대 2배), 오프라인 보상, 자동 저장, 뒤로가기 종료 확인 |

## 실행 방법

- **Unity 6000.3.3f1**, URP, Input System
- `Assets/_Project/Scenes/Main.unity`를 열고 Play
- 화면 비율은 세로(9:16 등)로 맞춰 주세요
- 씬이 깨졌을 때는 메뉴 **DIGDIGDEEP → Main 씬 다시 만들기**로 처음부터 다시 만들 수 있습니다

## 테스트

EditMode 테스트 90개가 강화·뽑기·합성·환생·영구 강화 규칙과 밸런스 의도(도구 역할 분리, 회차 단축 등)를 검사합니다.

- 에디터: **Window → General → Test Runner → EditMode → Run All**
- 폴더: `Assets/_Project/Tests/EditMode` (필수 요소 ①~④별로 `Stage1Tests` ~ `Stage4Tests`, 탭 가속은 `TapBoostTests`)

## 코드 구조

게임 규칙은 MonoBehaviour가 아닌 `GameSession`에 있고, 화면 컴포넌트는 이벤트(블록 타격, 깊이 변경, 환생 등)를 구독해 그리기만 합니다. 그래서 화면 없이 규칙만 테스트할 수 있습니다.

```
Assets/_Project/Scripts
├─ Core       GameSession(규칙의 중심), PlayerState(저장 상태), Formulas(공식), SaveSystem, SimplePool
├─ Mining     MinerSquad(광부 AI), ToolPattern(도구별 타격 모양), MinerView
├─ World      StrataModel(지층 데이터), StrataView(블록 그리기·카메라), BedrockView
├─ Progress   UpgradeSystem, ToolInventory(뽑기·합성), PermanentUpgradeSystem, OfflineReward
├─ Data       BalanceConfig(밸런스 수치), ToolData(도구 데이터) 등 ScriptableObject
├─ UI / FX / Audio
└─ Editor     SceneBuilder, MinerPrefabBuilder (씬과 프리팹을 코드로 생성)
```

**새 도구 추가**는 `ToolPattern`을 상속한 타격 모양 클래스 하나와 `ToolData` 에셋 하나면 됩니다.

## 사용 리소스

| 구분 | 이름 | 출처 |
|---|---|---|
| 광부 캐릭터 | Pixel Units - SPUM Bundle Pack | Unity Asset Store |
| UI | Pixel UI Free - GUI Kit Sampler | Unity Asset Store |
| 광석 | 2D Minecraft sprite pack | OpenGameArt.org |
| 블록 | Block textures | Minecraft Wiki |
| 효과음 | Kenney (Impact, Interface, Digital Audio, Sci-Fi Sounds, Casino Audio, Music Jingles) | kenney.nl |
| 배경·도구 이미지·배경음 | Google Gemini로 생성 | - |
| 도구 타격음 | 코드로 합성 | - |
| 글꼴 | 나눔스퀘어 Bold | 네이버 |

## AI 활용

설계 논의, C# 구현, 밸런스 시뮬레이션은 Claude Code와 함께 진행했고, Unity CLI로 에디터를 원격 제어해 씬 편집과 테스트를 돌렸습니다.
게임 방향, 규칙, 밸런스 수치, 에셋 선정은 직접 결정하고, 최종 확인은 휴대폰 플레이로 했습니다.
