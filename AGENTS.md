# WallpaperDesk 개발 지침

- 프로그램 파일과 Git 저장소는 이 폴더 안에서 관리한다.
- Windows 11 x64, .NET 10 LTS, C# 및 WPF를 사용한다. Windows 기본 기능과 .NET 표준 라이브러리를 우선한다.
- 사용자별 설정은 LocalAppData의 JSON에 저장하고, 저장 전 임시 파일과 원자적 교체를 사용한다.
- 자동화 테스트에는 별도 임시 설정과 테스트 이미지를 사용한다. 대화형 테스트에서 변경한 바탕화면과 자동 시작 설정은 복원한다.
- Phase 1 배경화면, Phase 2 위젯, Phase 3 시스템 통합, Phase 4 검수 및 배포 순서로 진행한다. 단계별 빌드와 테스트를 확인한 후 Git에 커밋한다.
- 실제 Windows 동작을 관찰한 결과와 자동화한 결과를 각각 기록한다.

## 목적과 구조

- Windows 11 x64에서 사진 배경화면을 자동으로 바꾸고 날짜·시계·달력 위젯을 표시하는 앱이다. 기존 디자인, 사용자별 설정 호환성과 모니터별 위젯 위치를 유지한다.
- `src/WallpaperDesk/`는 .NET 10 WPF 앱, `tests/`는 회귀 및 설치 검수, `installer/`는 Inno Setup 스크립트다. `build-release.ps1`은 배포 파일을 `dist/`에 생성한다.
- .NET 10 SDK로 `dotnet build src/WallpaperDesk -c Release`를 실행한다. 로컬 실행은 `dotnet run --project src/WallpaperDesk -c Release`, 자동 검사는 `dotnet run --project tests/WallpaperDesk.Checks -c Release`다.
- 앱의 한국어·영어·아제르바이잔어·터키어 문구는 `UiText.cs`에서 함께 관리한다. 설치 문구는 `installer/WallpaperDesk.iss` 및 Inno Setup 언어 파일을 사용한다.
- `docs/manuals/WallpaperDesk_Manual_{KO,EN,AZ,TR}_Illustrated.pdf`는 사용자가 직접 관리한다. 앱과 README는 같은 고정 파일명을 참조한다. 버전 변경, 빌드 및 릴리스 과정에서 PDF를 생성하거나 덮어쓰거나 배포용 EXE에 포함하지 않는다.
- 배포 빌드는 PowerShell 7과 Inno Setup 7을 설치하고 `./build-release.ps1`을 실행한다. 릴리스 전 실제 Windows 검수 범위를 기록하고 서명 여부 및 SmartScreen 안내를 유지한다.

## 두 노트북에서 이어서 작업하기

- 새 Codex 채팅에서는 저장소 루트의 이 파일과 `PROJECT_STATUS.md`를 먼저 읽는다. `git status --short --branch`와 `git branch -vv`로 실제 작업 브랜치와 로컬 변경을 확인한다.
- 처음에는 해당 프로젝트의 GitHub 저장소를 독립된 폴더에 복제한다. 이미 복제했다면 작업 트리의 변경을 확인한 후 `git fetch origin`으로 원격 상태를 확인하고, 필요한 브랜치에서만 갱신한다. 환경 설정과 의존성은 각 PC에서 별도로 준비한다.
- 작업이 끝나면 완료 사항, 검증 결과, 남은 일과 재개 지점을 `PROJECT_STATUS.md`에 갱신한다. 개발 규칙이나 구조가 바뀌면 이 파일에도 반영한다.
- 커밋 전 `git diff --cached`로 포함 범위를 확인한다. 로컬 변경을 임의로 초기화하거나 다른 브랜치로 옮기지 않는다. Push와 운영 배포는 사용자 승인 후에 진행한다.
- 비밀번호, 토큰, API 비밀 키, 개인 설정, `.codex/`, 채팅 기록, 임시 파일과 로컬 DB는 공유하지 않는다. 이미 추적 중인 파일은 ignore 규칙만으로 제외되지 않으므로 별도로 확인한다.
- 새 웹·Windows 프로젝트도 독립 Git 저장소로 만들고 첫 작업에서 두 한국어 관리 파일을 둔다.
