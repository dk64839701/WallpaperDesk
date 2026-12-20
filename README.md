# WallpaperDesk

WallpaperDesk는 Windows 11에서 로컬 사진으로 배경화면을 변경하고 날짜, 시계, 월간 달력을 바탕화면에 표시하는 WPF 프로그램입니다. MIT 라이선스로 개발하며 현재 버전은 v0.1.0 개발판입니다.

## 실행 및 테스트

Windows 11 x64에서 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)를 설치합니다. 시스템에 설치하려면 PowerShell에서 `winget install --id Microsoft.DotNet.SDK.10 --exact`를 실행할 수 있습니다. ZIP으로 설치할 경우 압축을 풀고 해당 디렉터리의 `dotnet.exe`를 사용합니다.

```powershell
dotnet build src/WallpaperDesk/WallpaperDesk.csproj -c Release
dotnet run --project tests/WallpaperDesk.Checks -c Release
dotnet run --project src/WallpaperDesk -c Release
```

이 작업 폴더에 SDK를 로컬로 풀어 둔 경우, 빌드한 프로그램을 다음과 같이 실행할 수 있습니다.

```powershell
.\.tools\dotnet\dotnet.exe .\src\WallpaperDesk\bin\Release\net10.0-windows\WallpaperDesk.dll
```

## Phase 1 사용 방법

1. **사진 폴더**에서 폴더를 추가하고 필요한 경우 **하위 폴더 포함**을 선택합니다.
2. **배경화면**에서 초, 분, 시간 단위의 변경 간격과 변경 순서, 표시 방식을 선택합니다. 기본 간격은 5분입니다.
3. **홈**에서 즉시 변경, 이전 사진, 일시 중지 및 재개를 사용할 수 있습니다. 이전 사진은 현재 실행 중 적용된 사진 이력을 사용합니다.

설정은 변경할 때마다 `%LOCALAPPDATA%\WallpaperDesk\settings.json`에 저장됩니다. 기존 파일 교체 전에 같은 디렉터리에 임시 파일을 작성하며, 읽을 수 있는 최근 백업이 있으면 손상 시 복원에 사용합니다.

JPG, JPEG, PNG, BMP는 원본 경로를 사용합니다. WebP는 Windows의 WebP 이미지 디코더로 열고 배경화면 적용용 PNG로 변환합니다. 해당 디코더를 사용할 수 없으면 Windows의 WebP 이미지 확장을 설치하세요. 적용한 변환본은 Windows가 다시 참조할 수 있도록 보존하고 다음 사진 적용 후 정리합니다.

## Phase 2 위젯 사용 방법

1. **날짜 및 시계**에서 날짜와 시계의 표시 여부를 각각 선택합니다. 날짜 형식, 12시간제·24시간제, 초 표시도 여기서 바꿀 수 있습니다.
2. **달력**에서 표시 여부와 시작 요일을 선택합니다. 이전 달과 다음 달을 볼 수 있으며 **이번 달**을 누르면 오늘이 속한 달로 돌아갑니다. 오늘 날짜는 테두리와 배경으로 강조됩니다.
3. **위젯 모양과 위치**에서 날짜, 시계 또는 달력을 선택합니다. 각각의 크기, 글꼴, 글자 크기, 글자·배경 색상과 배경 불투명도를 조절할 수 있습니다. 색상은 `#RRGGBB`로 입력합니다.
4. 위젯을 옮기려면 **위치 잠금**을 해제하고 바탕화면에서 위젯을 끕니다. 위치는 마우스를 놓을 때 저장됩니다. 잠금 상태에서는 클릭이 뒤의 바탕화면이나 창으로 전달됩니다. 잠긴 달력은 설정 창에서 달을 탐색할 수 있습니다.

세 위젯은 기본 설정에서 꺼져 있습니다. 표시 여부와 모양, 위치, 잠금은 다음 실행에 복원됩니다. 달력은 실행 시 현재 달을 표시합니다.

## 검증

자동 검사에서는 새 프로세스의 설정 복원, 저장 중단을 모사한 임시 파일, JSON 손상 후 백업 복구, 사진 목록과 변경 이력, 이미지 디코딩을 확인합니다. WPF 타이머와 이동 버튼 검사에는 동작을 기록하는 배경화면 적용 함수를 사용합니다. 실제 바탕화면 표시와 외부 모니터 동작은 대화형 Windows 세션에서 검증합니다.

Phase 2 자동 검사에는 Phase 1 JSON 호환, 세 위젯의 설정 복원, 날짜·시계 형식, 윤년 달력, 월 이동 및 오늘 강조 렌더링이 포함됩니다. 대화형 Windows x64 세션에서 다음 명령으로 Win+D를 별도로 검사할 수 있습니다. 검수 창과 세 위젯을 열어 실제 단축키 입력과 적중 테스트를 수행합니다.

```powershell
dotnet run --project tests/WallpaperDesk.Checks -c Release -- --desktop-wind
```

개발 환경의 Windows 11에서 Win+D로 세 위젯이 표시되고, 날짜 위젯을 끌어 새 위치를 저장할 수 있으며, 잠긴 시계 위젯이 클릭을 통과시키는 것을 확인했습니다. 두 번째 Win+D에서는 일반 창이 복원되어 위젯을 덮었습니다.

진행 중인 기능과 실제 Windows에서 확인할 항목은 [TODO.md](TODO.md)에 기록합니다.
