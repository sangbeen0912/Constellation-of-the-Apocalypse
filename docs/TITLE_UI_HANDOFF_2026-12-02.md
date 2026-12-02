# 종말의 성좌 시작 화면·메뉴 인수인계

## 같은 날 후속 갱신 — 아래 초기 기록보다 우선

- 실제 프로젝트는 `C:/프로젝트모음/Constellation of the Apocalypse/종말의 성좌`, 작업 시작 HEAD는 `c09df16`(타이틀 이미지와 기존 타이틀 조정)이었으며 작업 트리는 깨끗했다. 이번 변경은 사용자가 커밋 이름을 승인한 뒤 커밋·푸시한다. 현재 HEAD는 Git에서 다시 확인한다.
- 타이틀 다음 화면은 폐허 이미지 대신 진행 정보 카드로 변경했다. 이름·초상화·날짜·시각·지역·봉인 수·성좌 수를 표시하고 카드 클릭으로 이어한다. 저장이 없으면 칸을 비워 둔다. 작은 새로 시작은 카드 아래에 분리하고 초기화 경고를 유지한다. 미리보기는 저장/백업/마이그레이션 파일을 쓰지 않는다.
- 기본 빌드 요청은 `tools/build.ps1`: 배포물 검사 → EditMode/PlayMode → WebGL → Cloudflare 자동 배포 → 공개 버전·압축 헤더 검사 → QR 생성이다. Git 커밋·푸시와 독립이다. 일반 수정 요청에서는 빌드하지 않는다. Unity 메뉴 `Tools > Apocalypse > Build Web and Deploy`와 일반 WebGL 성공 후처리도 같은 배포를 호출한다.
- Unity6000.3.23f1 + Web Build Support, Node.js LTS, pnpm이 필요하다. 인증은 공식 Wrangler 캐시/프로세스 환경만 사용한다. 전용 Worker 설정은 `tools/cloudflare/wrangler.jsonc`, 결과는 `TestResults/deployment.json`, 공개 주소·QR은 `Builds/Published`에 둔다. 다른 게임 설정은 변경하지 않는다.
- 웹 저장은 같은 주소·브라우저의 IndexedDB 로컬 저장이며 서버 동기화가 아니다. Windows 실제 사용자 슬롯은 건드리지 않는다. 이번 컴퓨터의 최신 실제 테스트·배포 결과와 남은 작업은 TEST_REPORT.md와 DEVELOPMENT_STATUS.md를 따른다.
- 다음 세션에서도 AGENTS.md의 정확한 커밋 이름 질문과 승인 대기 규칙을 지킨다. 아래 라이선스 오류198과 폐허 메뉴·이전 경로는 처음 작업한 컴퓨터의 기록이며 현재 상태를 뜻하지 않는다.

## 초기 인수인계 기록

2026-12-02 기준으로 다른 컴퓨터에서 이어갈 작업을 정리했다.

## 프로젝트 이동

- 작업 폴더는 `C:/2023137002/Constellation-of-the-Apocalypse`다.
- 저장소는 `https://github.com/sangbeen0912/Constellation-of-the-Apocalypse.git`다. 현재 로컬 HEAD는 `dc9cac3`이며 커밋 제목은 `[버전 0.4.3] 성좌 연출 변경`이다.
- 이번 UI 수정은 로컬 미커밋 상태다. GitHub에서 clone하거나 pull하면 이번 변경이 누락될 수 있다. 현재 작업 폴더의 파일을 직접 옮겨서 이어가야 한다.
- 프로젝트를 복사할 때 `Assets`, `Packages`, `ProjectSettings`, `tools`, `docs`, 루트의 기획·규칙·상태 문서를 함께 옮긴다. 모든 `.meta` 파일을 포함한다. Git 이력도 필요하면 숨김 폴더 `.git`을 함께 옮긴다.
- `Library`, `Temp`, `Logs`, `obj`는 새 컴퓨터에서 재생성할 수 있다.
- 비교 이미지가 필요하면 Git 제외 대상인 `TestResults/TitlePreview`도 별도로 복사한다.
- 새 컴퓨터의 프로젝트 경로는 달라도 된다. 이 문서의 명령은 새 프로젝트 루트에서 실행한다.

## 사용자 요청과 구현 상태

첫 화면과 다음 메뉴를 두 화면으로 분리했다.

1. 첫 화면에 기존에 확정한 붉은 하늘의 균열, 악마를 바라보는 생존자, 왼쪽에서 생존자를 바라보는 성좌 일러스트를 사용한다.
2. 선택한 아이보리·금빛 ‘종말의 성좌’ 로고를 왼쪽 아래에 배치한다.
3. 하단 중앙에 `Enter 또는 Space를 눌러 시작`을 표시한다. 약 1.6초 주기로 밝아졌다 어두워지는 점멸 코드를 구현했다.
4. Enter, 숫자패드 Enter, Space 또는 화면 클릭으로 다음 메뉴를 연다.
5. 다음 메뉴는 기존 픽셀아트 폐허 도시를 전체 배경으로 사용한다. 아래쪽을 어둡게 하고 시작 버튼을 하단 중앙에 배치한다.
6. 저장이 있으면 금빛 ‘이어하기’와 그 아래 ‘새로 시작’을 표시한다. 첫 플레이에는 ‘새로 시작’ 하나를 표시한다.
7. 이전 제목 바, 설명 패널, ‘성좌의 관측소’ 제목과 소개 문구를 제거했다.
8. 새 게임 초기화는 기존 경고창에서 플레이어가 확정할 때 실행한다. 시작 화면을 넘기는 입력으로 즉시 새 게임이 시작되지 않도록 메뉴 선택을 한 프레임 뒤로 미뤘다.

현재 프로젝트 소스에 구현돼 있다. Unity 실제 실행과 새 Windows 빌드 검증은 남아 있다. 공개 웹 게임은 이전 버전이다.

## 변경 파일

| 파일 | 내용 |
| --- | --- |
| `Assets/Scripts/UI/TitleUI.cs` 및 `.meta` | 새 첫 화면, 점멸, 메뉴 배치, 버튼, 입력 전환 |
| `Assets/Scripts/UI/GameApp.cs` | 시작 화면과 메뉴 렌더링 연결, 시작·로드 경로, 생성 텍스처 정리 |
| `Assets/Scripts/UI/SmokeRunner.cs` | 새 화면을 통과하는 격리 QA 경로와 메뉴 캡처·이어하기 검사 |
| `Assets/Tests/PlayMode/ScreenTests.cs` | 새 시작 화면의 점멸·클릭·저장 무생성 검사와 기존 화면 테스트 진입 수정 |
| `Assets/Resources/Art/Title.meta` | 아트 폴더 메타데이터 |
| `Assets/Resources/Art/Title/crimson-rift-v1.png` 및 `.meta` | 확정한 배경 그림 |
| `Assets/Resources/Art/Title/celestial-wordmark-v1.png` 및 `.meta` | 확정한 투명 로고 |
| `ProjectSettings/ProjectSettings.asset` | Unity 자체 시작 스플래시 표시 설정 해제 |
| `TEST_REPORT.md`, `DEVELOPMENT_STATUS.md` | 검증 결과와 남은 작업 |

필요한 아트는 프로젝트 Resources에 복사돼 있다. 예전 랜딩페이지 작업 폴더에 추가로 접근할 필요가 없다.

## 검증한 범위와 현재 차단 사유

- Unity 6000.3.23f1 참조 어셈블리로 런타임·PlayMode·EditMode 코드의 Roslyn 독립 컴파일을 통과했다.
- 확정 원본과 복사된 두 PNG의 SHA256 일치를 확인했다.
- `git diff --check`를 통과했다.
- `TestResults/TitlePreview`의 1280×720 배치 미리보기 3장을 육안 확인했다. 해당 이미지는 코드의 배치를 참고해 제작한 정적인 미리보기다.
- Unity 배치 검증은 라이선스 초기화 단계에서 중단됐다. 샌드박스 밖에서도 `No valid Unity Editor license found`와 종료 코드 198이 발생했다. 그래픽을 켠 배치 모드 재시도도 같은 결과였다.
- 이번 변경에 대한 EditMode·PlayMode 테스트 실행 결과, 실제 키 입력·점멸 확인, 새 Windows 빌드 결과는 아직 없다.
- 2026-12-01의 과거 테스트 PASS 기록은 이전 버전의 검증 이력이다.

## 다른 컴퓨터에서 이어갈 순서

1. 복사한 프로젝트에서 `AGENTS.md`, `GAME_DESIGN.md`, `docs/PLANNER_ORDER_2026-11-04.md`, `DEVELOPMENT_STATUS.md`, `TEST_REPORT.md`와 이 문서를 읽는다.
2. Unity Hub에서 Unity `6000.3.23f1`과 Windows 빌드 지원 모듈을 준비하고 유효한 에디터 라이선스를 활성화한다.
3. Unity로 프로젝트를 열어 패키지·아트 임포트가 끝날 때까지 기다린다. `Tools > Apocalypse > Generate Scene`을 실행한다.
4. 실제 사용자 저장 대신 격리된 임시 슬롯에서 검증한다. PlayMode 테스트의 `saveDirectoryOverride`와 QA 실행의 `-smoke-test`는 격리 경로를 사용한다. 일반 Play에서 실제 사용자 저장을 새 게임으로 초기화하지 않는다.
5. Unity 에디터를 종료한 뒤 프로젝트 루트에서 아래 명령을 실행한다. Unity 설치 위치가 다르면 `-Unity` 인수에 실제 Unity.exe 경로를 넘긴다.

```powershell
powershell -ExecutionPolicy Bypass -File tools/verify.ps1 -BuildQA
```

6. 성공한 실행의 `TestResults/editmode.xml`, `playmode.xml`과 빌드 로그를 확인한다. 전체 EditMode 실행은 `TestResults/simulation-1000.json`도 생성하며 다음 QA에서 사용한다.
7. QA 빌드가 준비되면 아래 명령을 실행한다. 이 스크립트는 `TestResults/PlayerQA/Latest`의 이전 QA 증빙을 교체한다.

```powershell
powershell -ExecutionPolicy Bypass -File tools/smoke.ps1
```

8. 자동 검사에 더해 격리된 실행에서 Enter·숫자패드 Enter·Space·클릭을 각각 확인한다. 한 번 누르면 메뉴까지만 전환되는지, 점멸이 자연스러운지, 저장 유무에 맞는 버튼이 표시되는지, 이어하기와 초기화 취소·확정이 동작하는지 확인한다. 1280×720과 1920×1080에서 로고·문구·버튼 잘림을 확인한다.
9. 실패를 재현하면 수정하고 관련 검사를 다시 실행한다. 실제 결과를 `TEST_REPORT.md`에 기록하고 `DEVELOPMENT_STATUS.md`의 대기 상태를 갱신한다.
10. 검증을 통과한 실행 파일은 `Builds/Windows/ApocalypseConstellation.exe`다. 공개 웹 게임 갱신에는 별도 WebGL 빌드·배포가 필요하다. 현재 Windows 검증 스크립트는 WebGL을 배포하지 않는다.

## 새 Codex 채팅에 붙여넣을 요청

```text
이 폴더는 다른 컴퓨터에서 옮긴 ‘종말의 성좌’ Unity 프로젝트다.
docs/TITLE_UI_HANDOFF_2026-12-02.md와 AGENTS.md, 최신 기획·상태·검증 문서를 먼저 읽고 시작 화면·메뉴 리뉴얼 작업을 이어서 완료해줘.

현재 구현한 내용은 붉은 균열 배경과 확정 로고가 있는 첫 화면,
‘Enter 또는 Space를 눌러 시작’ 안내의 약 1.6초 점멸,
Enter·숫자패드 Enter·Space·클릭으로 넘어가는 폐허 도시 메뉴,
저장 유무에 따른 ‘이어하기’·‘새로 시작’ 배치다.
이 컴퓨터로 복사한 미커밋 변경 파일과 PNG·meta가 모두 있는지 먼저 확인해줘.

이전 컴퓨터에서는 Unity 라이선스 문제로 실제 테스트와 빌드가 중단됐고,
런타임 및 테스트 코드의 독립 컴파일과 정적 배치 미리보기만 확인했다.
Unity 6000.3.23f1에서 tools/verify.ps1 -BuildQA와 tools/smoke.ps1로
실제 테스트·Windows 빌드·격리 QA를 진행하고 실패가 있으면 수정해줘.
시작 화면의 키 입력과 점멸, 메뉴 전환 시 입력 중복, 이어하기,
초기화 경고창의 취소와 확정, 화면 잘림을 실제로 검증해줘.
검증 중에는 격리된 임시 저장 슬롯을 사용해줘.
실제 결과와 완료 상태를 TEST_REPORT.md와 DEVELOPMENT_STATUS.md에 남겨줘.
```
