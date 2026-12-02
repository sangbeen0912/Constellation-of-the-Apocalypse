# 종말의 성좌

2026-12-02: 타이틀 다음 화면은 저장 진행 정보 카드 중심으로 바뀌었다. 카드 클릭으로 이어하며, 작은 ‘새로 시작’은 카드 아래에 분리했다. 저장이 없으면 정보 칸은 비어 있다. 기존 전체 초기화 경고는 유지한다.

공개 게임: [웹에서 플레이](https://constellation-apocalypse.sangbeen0912.workers.dev). QR은 `Builds/Published/play-qr.png`이며 다음 배포에서도 같은 주소를 사용한다.

기본 웹 빌드·배포 명령은 다음과 같다. Git 커밋/푸시 없이 Unity WebGL 빌드가 성공하면 이 게임 전용 Cloudflare Worker로 자동 배포한다. 일반 코드 수정이나 테스트만으로 배포하지 않는다.

```powershell
powershell -ExecutionPolicy Bypass -File tools/build.ps1
```

Unity 메뉴는 `Tools > Apocalypse > Build Web and Deploy`다. 일반 Unity WebGL Build도 성공 후처리에서 같은 배포 스크립트를 호출한다. 공식 스크립트는 배포물 검증5개와 EditMode/PlayMode 검사를 먼저 실행하며, 한글 경로용 임시 junction을 사용한다. Windows 빌드를 명시한 경우에는 기존 `tools/verify.ps1`을 사용한다.

필요 도구는 Unity **6000.3.23f1 + Web Build Support**, Node.js LTS와 pnpm이다. Codex 번들 Node/pnpm도 자동 탐색하며 경로는 `APOCALYPSE_NODE`, `APOCALYPSE_PNPM`으로 지정할 수 있다. 인증은 공식 `pnpm dlx wrangler@4.170.0 login`의 사용자 캐시 또는 프로세스 환경으로 제공한다. 비밀 값을 프로젝트에 저장하지 않는다.

배포 설정은 `tools/cloudflare/wrangler.jsonc`의 전용 Worker `constellation-apocalypse`다. 빌드 산출물은 `Builds/WebGL`, 공개 주소 확인 결과는 `TestResults/deployment.json`, 고정 주소와 QR은 `Builds/Published/play-url.txt`와 `play-qr.png`다. 실패 시 종료 코드와 실패 단계가 기록되며 성공으로 보고하지 않는다. 완성된 빌드의 배포만 재시도하려면 `tools/deploy.ps1 -BuildDirectory Builds/WebGL`을 사용한다.

WebGL은 Brotli·해시 파일명·ETC2 텍스처·본문/버전 정보 재검증·해시 자산 장기 캐시를 사용한다. Cloudflare의 파일당25MiB를 넘는 Unity 데이터는 순서가 있는8MiB 단위로 나눠 브라우저에서 복원한다. 웹 한글 글꼴은 OFL 라이선스의 Noto Sans KR 파생 서브셋이다. 모바일은 가로 화면을 권장하며 실제 기기의 메모리·성능에 영향을 받는다.

압축 자산만 `tools/cloudflare/worker.mjs`에서 `encodeBody: manual`로 전달해 Cloudflare의 중복 압축을 막는다. 배포 시 헤더뿐 아니라 공개 응답의 압축 해제 본문을 로컬 원본과 비교한다. 전송 설정 해시를 URL에 붙여 전달 방식이 바뀔 때 옛 캐시를 분리하고, 일반 콘텐츠 수정에서는 같은 해시 자산 캐시를 재사용한다.

웹 저장은 같은 브라우저/주소의 IndexedDB에 유지된다. 배포는 게임 파일을 최신화하며 플레이어 저장을 서버나 다른 기기에 동기화하지 않는다. 브라우저 사이트 데이터를 지우면 웹 저장도 사라진다. 개발·검증에서 기존 Windows 사용자 슬롯을 변경하지 않는다.

2026-12-01: 성좌의 아침 예고를 실제 조우의 **암전 → 선택적 소속 문장 → 고유 문구 → 기존 그림·이야기** 연출로 교체했다. 문장3종과 성좌20명의 문구, 넘기기·조작 잠금·저장 복귀를 적용했다. [구현·아트 기록](docs/CONSTELLATION_ENTRANCE_2026-12-01.md), [최신 검증](TEST_REPORT.md).

현재 작업 프로젝트는 `C:/프로젝트모음/Constellation of the Apocalypse/종말의 성좌`다. 아래11월 기록과 다른 컴퓨터의 경로는 이전 작업 이력이다.

2026-12-01 정리: 중복된 옛 문서4개는 기존 변경 이력/UI 기록에 통합했다. 이전 QA 실행 사본·구버전 심볼·임시 생성 파일·검증용 QA 중복 빌드와 미사용 주시 배경을 삭제했다. 현재 Windows 실행 파일과 최신8개 QA 화면/보고서, 테스트 결과, 기획·명령서·아트 프롬프트는 보존했다. QA 빌드가 다시 필요하면 `tools/verify.ps1 -BuildQA`로 생성한다.

개입 불가 상태의 상태 기반 자동 조기 귀환은16시부터 가능하다. 그 전에는 실제 행동과 시간·허기 비용이 계속 처리되며, 사망·사건의 강제 귀환·직접 귀환은 기존 규칙을 따른다.

2026-11-12: 승인한 첫 시안의 픽셀 금속 UI를 실제 게임에 적용했다. 발표 자료는 [제출용 PPT](발표자료/종말의성좌_2023137002_박상빈.pptx)이며, 세계관·아트·최신 실행 화면·구현 범위·개발 예정안을12장과 발표자 메모로 정리했다. 현재 배포는 Windows 버전이다.

2026-11-12: 확인된 옛 검증 자료·코드 사본·교체된 아트와 생성 로그1,239파일/약483MB를 삭제했다. 현재 소스·실행 파일·발표 PPT·최신 검증 결과는 보존했다. Library와 UserSettings도 개발 환경 재구축을 피하려고 유지한다.

Unity 6 기반 오프라인 성좌 후원/생존 게임. 최신 기획은 [GAME_DESIGN.md v6.0 및 11월5일 후속](GAME_DESIGN.md), [11월4일 통합 제작 명령서](docs/PLANNER_ORDER_2026-11-04.md), 설정·보완 정책은 [DECISIONS.md](DECISIONS.md)를 확인한다. 후속 사용자 확정이 이전 명령보다 우선한다.

UI·픽셀아트 레퍼런스 분석은 [데이브 더 다이버 연구 1차](docs/research/DAVE_UI_ART_STUDY.md)를 참조한다. 공식 자료의 실제 관찰, 미확인 사항, 우리 게임의 적용 제안을 구분해 기록했다.

11월11일에는 당시 소스(v0.4.0)를 기준으로 실행·저장 최적화를 적용했다. [최적화 결과와 검증](docs/OPTIMIZATION_2026-11-11.md). 이후11월12일 UI/자동 귀환 수정과12월1일 성좌 조우 연출이 이어진다.

## 실행

Windows 빌드가 생성된 경우 `Builds/Windows/ApocalypseConstellation.exe`를 실행한다.

Unity Hub에서 이 프로젝트 폴더를 Unity **6000.3.23f1**로 열고 `Assets/Scenes/Apocalypse.unity`를 열어 Play할 수도 있다. Scene 재생성은 `Tools > Apocalypse > Generate Scene`, Windows 빌드는 `Tools > Apocalypse > Build Windows`.

## 플레이

1. 새로 시작 → 전체 초기화 경고 확정 → 무작위 일반 인간1명과 자동 계약. 기존 진행은 이어하기로 연다.
2. 쉘터의 의무실·예배방·보급창고·인재관리실에서 회복/보급/성유물/후원을 준비.
3. 전투준비에서 탐사/공략을 고른다. 탐사를 누르면 목적지 UI에서 주거지/지하철을 선택하고 '탐사 출발'. 공략은 '진행'. 하루09:00~24:00,15시간 활동하며 현재 시각과 남은 시간을 위에 표시한다. 주거지 식량 발견30%, 마트70%. 지하철 재탐색1시간/역 복귀30분이며 도보 연출은 넘길 수 있다.
4. 같은 화면의 큰 위치 그림에서 적을 만나 전투하고, 그림 아래 하루 기록과 오른쪽 사건·명령 영역으로 진행한다. 전투 명령은 신위1. 필수 확인/선택 중 다른 버튼은 잠긴다. 성좌 이야기는 확인하면 영구 해금되며 현재 화신체 계승은 별개다.
5. 현재 군단의 일반 좀비는1점, 특수·네임드는3점. 탐사 처치도 반영한다. 진행도50점 이후 균열 활동에서 악마 이벤트가 열린다. 악마·네임드는 균열 활동에서만 등장한다. 사망 또는 봉인 시 해당 진행도를 초기화한다. 일곱 악마 동시 봉인 시 승리.
6. 사망하면 다음 날 다른 후보와 계약. 신위·성좌·네임드 기록·창고는 유지된다.

강화는 체력·공격력 각각10회마다 신위10씩 비싸진다(1~10회10/11~20회20).1회 기본값+10%p이며 기존 투자 능력치는 보존한다. 주거지 신위 사건3종과 기존 신위 사건은 하루 실제 성공1회/보상3~10을 공유한다.

성좌 도감은 획득한 성좌만 표시하며 페이지와 급수 접기를 제공한다. `진명 성좌명 / 급수`를 클릭하면 소속·능력·효과·획득 당시 이야기를 읽는다. 성좌20명의 이벤트와 도감에 일러스트가 연결되어 있다. NPC 초상화는 상태창·인재관리실에서 사용하며 전투 화면에는 적 전신만 표시한다. [적 아트·프롬프트](docs/encounter-rework-2026-11-05/art-manifest.json).

현재 봉인 N명에 따라 모든 적 체력은1+0.5N배, 공격력은1+0.2N배다. 봉인이 만료되면 배율도 낮아진다. 진행도와 신위는 별개다.

인재관리실은 이름에 고정 연결된 정면 픽셀 초상화와 체력·공격력·정신력·허기를 표시한다. NPC12종/시설4종/도시·균열 배경을 새로 제작했다. [현재 아트·프롬프트](docs/art/ART_ASSETS.md). 교체 완료된 옛 아트·코드 사본은 정리했고 현재 제작 원본과 연결 정보는 유지했다.

저장은 `%USERPROFILE%\AppData\LocalLow\Starfall Studio\종말의 성좌\constellation-v1.json`에 기록된다. 중요 단계마다 자동 저장하며 `.bak` 백업을 유지한다. 테스트는 별도 임시 저장 폴더를 사용한다. 옛 방문/승리 기준 저장은 자원·인물·성좌·봉인을 유지하고 정확히 환산할 수 없는 진행도만0부터 새 규칙으로 전환한다.

## 검증

```powershell
powershell -ExecutionPolicy Bypass -File tools/verify.ps1
```

Unity 버전 경로가 다르면 `-Unity`로 실행 파일 경로를 지정한다. `TestResults/editmode.xml`, `playmode.xml`, `simulation-100.json`, `simulation-1000.json`과 각 로그를 생성한다. 실패 시 난수 시드와 직전 상태를 `failure-*.json`에 남긴다.

이 설치 환경의 Unity 빌드 보조 도구는 한글 경로를 잘못 처리하므로, 검증 스크립트가 임시 영문 junction으로 **같은 폴더**를 참조한 뒤 별칭만 제거한다. 소스와 실제 프로젝트 위치는 바뀌지 않는다. 원래 한글 경로에서 Unity 메뉴로 직접 빌드하면 이 도구의 오류가 다시 나타날 수 있으므로 Windows 빌드는 위 스크립트를 사용한다.

빌드 후 `powershell -ExecutionPolicy Bypass -File tools/verify.ps1 -BuildQA`와 `powershell -ExecutionPolicy Bypass -File tools/smoke.ps1`로 실제 게임 창의 렌더링·UI 레이캐스트 클릭·저장·승리 경로를 검사한다. 별도 QA 저장을 사용하고 완료 후 창이 자동 종료된다. 화면8장과 실행 결과는 `TestResults/PlayerQA/Latest` 한 벌만 보관하며 다음 검사에서 교체한다. 이 장치에서는 숨김 게임 창의 프레임 캡처가 검게 나오므로 화면 검증 중 게임 창이 잠시 표시된다.

현재 실제 검증 결과와 알려진 한계는 `TEST_REPORT.md`, 작업 상태는 `DEVELOPMENT_STATUS.md`에 기록한다.
