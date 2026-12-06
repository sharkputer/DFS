# DFS

## 백업 정보

- **한 줄 설명**: 도로 카메라 영상, 번호판 인식(LPR), 레이더 속도로 차량을 검지·단속하고 전광판에 문구를 표출하는 서버 프로그램(`DFSSvr`)이에요. 제주 화물차 운행 제한 단속으로 시작해 레이더 속도 연동, 통합 플랫폼 데이터 연계로 기능이 늘었어요(커밋 기록 기준). DFS라는 이름의 뜻은 저장소 안에서 확인되지 않아요.
- **소속과 시기**: ㈜서경산업 R&D 부서 재직 중(2020–2024) 개발. 커밋 기간 2021-04-20 ~ 2024-06-28.
- **내 기여**: 전체 커밋 55개 중 28개(작성자 이름 `최성훈`, `shark667`, `sunghun`). 나머지는 같은 부서 동료들의 커밋이에요.
- **브랜치**(9개): `main`(기본), `yangcheon`, `feature/2023-11-14-제주배포`, `feature/2024-01-04-제주-오라초-MaxSpeed-작업`, `feature/gwanak`, `feature/v1.1`, `feature/사무실-테스트`, `YHJ_DFS_devices-tatus`, 그리고 원본 PC에만 있던 커밋을 보존한 `local/main`(아래 백업 메모 참고).
- 공개 전환(2026-12-06): 비밀번호·토큰 값은 ********로 가렸어요.

### 주요 구성

| 위치 | 하는 일 |
|---|---|
| `DFSSvr/` | 서버 본체(창 제목 "DFSSvr V1.0") — 카메라·레이더·전광판 장비 관리, 영상 보기, 차량 검지와 번호판 인식(`LPR/`의 외부 인식 엔진), 단속 이미지 저장·자동 삭제, 플랫폼 업로드, 설정 |
| `SetupDFSSvr/` | 설치 프로젝트(`.vdproj`) |
| `DFSSvr.sln` | 솔루션 파일 |
| `packages/` | NuGet 패키지 |

커밋 기록에 나오는 기능: 제주 4.5톤 이상 화물차 운행 제한 단속, 레이더 속도 연동과 단속 시 속도 표출, 전광판 표출 문구, 레이더 없는 카메라의 최고 속도(MaxSpeed) 처리, 통합 플랫폼 데이터 연계·단속 자료 업로드, 장비 핑 시험.

### 기술

- C# / WPF, .NET Framework 4.6.1, Visual Studio 2017 솔루션
- Telerik UI for WPF(R2 2019), MySql.Data, SSH.NET, Newtonsoft.Json, MahApps.Metro.IconPacks
- 번호판 인식: `DFSSvr/LPR/`의 외부 엔진 DLL(`StRecThreeModule32` 등)

### 빌드 메모

- `DFSSvr.sln`이 옆 저장소를 상대 경로로 참조해요: `..\ictskcommon`(IctSkCommon), `..\ictskvideolibs`(RTSP, libH26xDec), `..\IctSkRadar`(RadarLib). `ictskvideolibs`와 `IctSkRadar`는 이번 백업에 들어 있지 않아요(원본 Drive의 같은 `Git` 폴더에 있어요).
- Telerik UI for WPF R2 2019(상용)가 `C:\Program Files (x86)\Progress\` 아래에 설치돼 있어야 해요(csproj의 HintPath 기준).

### 백업 메모

- 원본 위치: Google Drive `내 드라이브/main_archive/2026-11-05/원본파일/ictsk/Main/Git/DFS` (회사 Git 서버에서 받아 둔 작업 사본)
- 백업일: 2026-12-06 — 전체 커밋 55개를 그대로 옮겼어요. 원본 사본의 로컬 브랜치와 서버 추적 브랜치(`origin/*`)를 합쳐, 이름마다 더 앞선 쪽 커밋을 브랜치로 올렸어요. `main`은 양쪽이 갈라져 있어서 서버 쪽을 `main`으로, 원본 PC에만 있던 커밋(2023-12-18 "전광판 속도 제한 변경사항")은 `local/main`으로 따로 올렸어요.
- 이력에서 뺀 파일: 없음. 98.3MB `DFSSvr/LPR/st2000_2.tam`은 100MB 아래라 이력에 그대로 있어요.
- 공개 저장소예요(2026-12-06 공개). 원본 이력은 비공개 보관본에 따로 있어요.
