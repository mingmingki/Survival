# 서바이벌 (김포)

좀비가 점령한 김포에서 살아남는 3D 서바이벌 게임입니다. 휴대폰·태블릿용으로 만들고, 개발은 맥북의 Unity에서 합니다.

- 실제 김포와 비슷하게 만든 도시예요. 한강신도시(구래·마산·장기·운양), 사우동 구도심, 48번 국도, 양촌 산업단지, 대곶·월곶 논밭, 문수산·애기봉·가현산, 한강 철책, 염하, 아라뱃길이 들어 있어요.
- 모든 건물에 들어갈 수 있어요. 계단으로 **모든 층과 옥상**에 올라가 문을 닫고 숨을 수 있어요.
- 조작은 마인크래프트식이에요. 왼쪽 조이스틱, 오른쪽 드래그로 둘러보기, 화면을 톡 치면 공격·열기, 아래 단축칸 9개를 써요.
- 체력·포만감·수분을 관리해요. 냉장고, 진열대, 사물함을 뒤져 물자를 모아요.
- 좀비는 보고 듣고 쫓아와요. 닫힌 문은 부수고, 숨으면 놓쳐요. 밤에는 더 많고 빨라요.
- 저장 파일(`save.json`)은 기기 저장공간(SSD)에 남아요. 90초마다, 그리고 앱을 내릴 때 자동으로 저장돼요.

> 그래픽은 아직 임시예요. 단순한 도형과 색으로 되어 있고, 게임 구조가 자리 잡으면 진짜 에셋으로 바꿀 예정이에요.

## 맥북에서 처음 준비하기

1. **Unity Hub**를 설치해요: https://unity.com/download
2. Unity Hub에서 **Installs → Install Editor**로 들어가 **Unity 6 (LTS)**를 설치해요. 설치할 때 아래 모듈을 같이 체크해요.
   - **Android Build Support**: 갤럭시 폰·탭용이에요. 안의 OpenJDK와 Android SDK & NDK도 같이 체크해요.
   - **iOS Build Support**: 아이폰·아이패드용이에요. 필요할 때만 체크하면 되고, App Store에서 **Xcode**도 설치해야 해요.
3. Unity Hub에서 **Projects → New project → Universal 3D** 템플릿을 고르고, 이름을 `Survival`로 해서 만들어요.
4. 만든 프로젝트 폴더에 이 저장소 코드를 넣어요. Unity를 닫고 **터미널**에서 아래를 실행해요.
   ```bash
   cd ~/"Unity Projects"/Survival   # 3번에서 만든 프로젝트 폴더 (위치가 다르면 바꿔 주세요)
   git init -b main
   git remote add origin https://github.com/mingmingki/survival.git
   git fetch origin main
   git reset origin/main            # 저장소 기록만 가져오고, Unity가 만든 파일은 그대로 둡니다
   git checkout -- .                # 저장소에 있는 게임 코드(Assets/Survival 등)를 꺼냅니다
   ```
   git이 낯설면 GitHub에서 **Code → Download ZIP**으로 받아 `Assets/Survival` 폴더를 프로젝트의 `Assets` 폴더에 복사해도 돼요.
5. 프로젝트를 다시 열어요. 처음 열면 Console에 `[Survival] 기본 재질을 만들었어요`가 보여요. 레이어 이름, 재질, 가로 화면 설정은 자동으로 돼요.
6. `Assets/Scenes/SampleScene`을 열고 ▶ **Play**를 눌러요. 게임은 씬에 아무것도 안 넣어도 자동으로 시작해요.

## 휴대폰에서 해보기

- **에디터에서 터치 화면 미리보기**: 플레이 중에 **T** 키를 누르면 터치 버튼 화면으로 바뀌어요. Game 창 왼쪽 위 메뉴를 **Simulator**로 바꾸면 갤럭시나 아이패드 화면 크기로 볼 수 있어요.
- **갤럭시에 설치**
  1. 폰에서 **설정 → 휴대전화 정보 → 소프트웨어 정보 → 빌드번호**를 7번 눌러 개발자 모드를 켜요.
  2. **개발자 옵션 → USB 디버깅**을 켜요.
  3. 맥북에 USB로 연결해요.
  4. Unity에서 **File → Build Profiles → Android → Switch Platform** 후 **Build And Run**을 눌러요.
- **아이패드·아이폰**: **Build Profiles → iOS**로 빌드하면 Xcode 프로젝트가 나와요. Xcode에서 기기를 골라 실행해요.

## 조작법

| | 휴대폰·태블릿 | 컴퓨터 (테스트용) |
|---|---|---|
| 이동 | 왼쪽 아무 곳에 엄지 → 조이스틱 | WASD |
| 달리기 | 조이스틱을 끝까지 앞으로 | Ctrl + W |
| 둘러보기 | 오른쪽을 드래그 | 마우스 |
| 공격 | 공격 버튼 (누르고 있으면 계속), 또는 화면 톡 | 왼쪽 클릭 |
| 열기·줍기·뒤지기 | 노란 버튼, 또는 그쪽을 보고 화면 톡 | 오른쪽 클릭 |
| 먹기·마시기·치료 | 초록 버튼 (단축칸에 든 걸 사용) | 오른쪽 클릭 |
| 점프 / 숨기(웅크리기) | 점프 / 숨기 버튼 | Space / Shift |
| 단축칸 | 아래 칸을 톡 | 1~9, 마우스 휠 |
| 가방 / 손전등 / 버리기 / 일시정지 | 오른쪽 위 버튼 | E / F / Q / Esc |

## 살아남는 요령

- 뛰면 소리가 크게 나서 좀비가 몰려와요. 숨기(웅크리기) 상태로 걸으면 조용하고 잘 안 보여요.
- 문을 닫고 방에 숨으면 좀비가 못 봐요. 대신 숨는 걸 본 좀비는 문을 부숴요. 뒷문이나 다른 방으로 피하세요.
- 밤(19:30~05:30)에는 좀비가 많아지고 빨라져요. 손전등은 잘 보이지만 좀비에게도 잘 보여요.
- 4m 넘게 떨어지면 다쳐요. 옥상은 안전하지만 내려갈 길은 계단뿐이에요.

## 코드 구조

```
Assets/Survival/
  Scripts/Core/        GameManager (게임 흐름·저장), GameConfig (밸런스 숫자 모음), Layers
  Scripts/World/       CityGenerator (김포 지도), Building/BuildingBuilder (층·계단·방·가구), Terrain (산·강)
  Scripts/Player/      이동·체력·상호작용·손에 든 아이템
  Scripts/Zombies/     좀비 AI, 좀비 수 조절
  Scripts/Items/       아이템 목록, 가방, 상자별 전리품
  Scripts/Interaction/ 문, 뒤질 수 있는 가구, 바닥 아이템
  Scripts/Systems/     낮·밤, 저장, 소리, 좀비 길찾기(NavMesh)
  Scripts/UI/          HUD, 터치 조작, 가방 화면, 메뉴
  Scripts/Input/       키보드·마우스·터치를 한곳으로
  Editor/              프로젝트 자동 설정, Survival 메뉴 (세이브 폴더 열기·지우기)
```

밸런스(속도, 좀비 수, 배고픔 속도 등)는 `Scripts/Core/GameConfig.cs` 한 파일에서 바꿀 수 있어요.

더 자세한 설계는 [docs/DESIGN.md](docs/DESIGN.md)에 있어요.
