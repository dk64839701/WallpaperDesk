# WallpaperDesk 작업 상태

- 확인 경로 `C:\Windows Projects\WallpaperDesk`, 브랜치 `main`, 원격 추적 `origin/main`. 문서 작업 전 기준 커밋은 `4c94d33`이며 작업 트리는 깨끗했다.
- [공개 v1.0.0](https://github.com/dk64839701/WallpaperDesk/releases/tag/v1.0.0)에 WD 브랜드, 사용자별 설정, 설치형과 무설치 단일 EXE를 게시했다. Release 빌드, 자동 검사 및 현재 사용자 설치·업데이트·제거 결과는 `TODO.md`에 기록한다.
- 앱과 설치·제거 마법사에 아제르바이잔어와 터키어를 추가했다. 새 언어는 위젯의 날짜와 달력에도 즉시 반영되며 기존 JSON 설정에 저장된다. 4개 언어 전환, 위젯 표기, 새 프로세스의 언어 복원, 최소 창 크기 텍스트 너비와 Explorer 통합 검사를 통과했다. QA 설치본으로 4개 언어의 현재 사용자 설치·제거를 통과했다. 로컬 설치형·무설치형 검증 빌드는 `artifacts/localization/release/`에 생성했다.
- 남은 검수는 설치·제거 마법사의 대화형 시각 검수, 여러 DPI에서의 새 언어 표시, 관리자 권한의 모든 사용자 설치, 실제 계정 간 설정 분리, 재로그인 자동 시작, .NET 미설치 환경과 전체 드래그 재검증이다. 평균 작업 집합은 초기 100 MB 목표를 초과했다.
- Acer에서 이어서 작업할 때는 WallpaperDesk 저장소를 Windows Projects 작업 폴더 아래 독립적으로 복제한다. .NET 10 SDK와 빌드 도구를 필요에 따라 설치하고 `AGENTS.md`의 명령으로 검증한다. LocalAppData 앱 설정은 해당 Windows 계정에 보관하고 필요한 경우 승인된 별도 수단으로 이관한다.
