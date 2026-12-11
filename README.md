# Undo And Restart

## English

`Undo And Restart` is a Slay the Spire 2 C# mod that adds undo, redo, floor restart, and an action history tab for combat.

One release supports both game branches. The mod folder holds two full builds: `UndoAndRestart.dll` for the main branch (game `0.111`, built from the `release-0.111` branch) and `UndoAndRestart.Beta.dll` for the beta branch (game `0.115` and later, built from this branch). The beta game loads both, the second through `extra_dlls` in the manifest, and `UndoAndRestart.dll` then starts only the beta build; the main-branch game loads and runs `UndoAndRestart.dll` alone. No DLL is loaded by path, as the Workshop rules require.

Manual install: extract the release zip into the game's `mods` folder, so that the files end up in `mods/UndoAndRestart/`.

Mod versions follow `<game version>.<mod patch number>`. The first release for
STS2 `0.114.0` is `0.114.0.1`; additional mod-only fixes increment the final
number. Every Workshop update note must state the supported game version. Before
publishing an update note, verify the latest public and beta game versions and
attach direct download links to their matching GitHub releases.

Workshop update notes use this format:

```text
Game version : x.x.x
Mod version : x.x.x.x

- Change 1
- Change 2

For <latest public version> -> <matching GitHub release download URL>
For <latest beta version> -> <matching GitHub release download URL>
```

### Features

- Undo: default key is left arrow.
- Redo: default key is right arrow.
- Restart floor: default key is `F5`.
- The three hotkeys can be changed from the game's input settings screen.
- They can also be bound to controller buttons there (unassigned by default; not available while Steam Input handles the controller). A bound button keeps its game action as well, so pick one you rarely use in combat, such as the right stick left/right.
- An optional mod setting adds mouse side button controls alongside the keyboard hotkeys (`M4`: undo, `M5`: redo).
- On-screen undo and redo buttons in the style of the end-turn button sit beside the energy orb, for touch screens and players without a keyboard. They are on by default, can be dragged anywhere, and can be reset or turned off in the mod settings.
- With the same setting, a Restart Floor button in the end-turn button style sits in the top bar, left of the top-right icons. A click asks for confirmation; holding it lets you slide it along the top bar.
- Used cards and potions can be viewed in a grid-based action history tab during combat.
- Clicking an item in the action history tab restores the corresponding snapshot.
- Card-selection screens can optionally be stored as undo/redo checkpoints. The option is enabled by default.
- The mod settings screen lets players change the maximum snapshot count, show or hide the action history tab, enable or disable card-selection checkpoints, add M4/M5 controls, and show, hide or reset the on-screen buttons.
- User-facing mod text is loaded from separate English, Korean, Japanese, Simplified Chinese, and Traditional Chinese language files.

### Multiplayer Policy

This mod is distributed with `affects_gameplay=false`. Players should still be able to join multiplayer lobbies with the mod installed, but the actual undo and restart features are designed for singleplayer. The code blocks snapshot capture and F5 restart in normal multiplayer runs.

### Documentation

- STS2 0.113 snapshot audit: [SNAPSHOT_AUDIT_0.113.md](SNAPSHOT_AUDIT_0.113.md)
- Previous STS2 0.111 snapshot audit: [SNAPSHOT_AUDIT_0.111.md](SNAPSHOT_AUDIT_0.111.md)
- STS2 0.111 restore pipeline audit: [RESTORE_PIPELINE_AUDIT.md](RESTORE_PIPELINE_AUDIT.md)
- Previous STS2 0.110 snapshot audit: [SNAPSHOT_AUDIT_0.110.md](SNAPSHOT_AUDIT_0.110.md)
- Previous STS2 0.109 snapshot audit: [SNAPSHOT_AUDIT_0.109.md](SNAPSHOT_AUDIT_0.109.md)
- Architecture notes: [docs/ARCHITECTURE.en.md](docs/ARCHITECTURE.en.md)
- C# file specification: [docs/CS_FILE_SPEC.en.md](docs/CS_FILE_SPEC.en.md)

### Project Structure

```text
Undo.csproj
UndoAndRestart.json
UndoAndRestartCode/
tools/package_release.py
docs/
```

- `Undo.csproj`: C# project file and STS2 runtime DLL references. Builds `UndoAndRestart.Beta.dll`.
- `tools/package_release.py`: assembles the mod folder and release zip from both builds (`UndoAndRestart.dll` comes from the `release-0.111` branch).
- `UndoAndRestart.json`: STS2 mod manifest. `extra_dlls` lists `UndoAndRestart.Beta.dll`.
- `UndoAndRestartCode/`: mod source code.
- `docs/ARCHITECTURE.en.md`: snapshot engine and flow documentation.
- `docs/CS_FILE_SPEC.en.md`: responsibility list for each `.cs` file.

### Development Note

The broad refactoring pass, code specifications, and README were drafted with Codex, Claude and uploaded after developer review.

## 한국어

`Undo And Restart`는 Slay the Spire 2 전투 중 되돌리기, 다시 실행, 층 다시 시작, 사용 기록 탭을 추가하는 C# 모드입니다.

하나의 릴리스가 두 게임 브랜치를 모두 지원합니다. 모드 폴더에는 전체 빌드 두 개가 들어 있습니다. `UndoAndRestart.dll`은 정식 브랜치(게임 `0.111`, `release-0.111` 브랜치에서 빌드)용이고, `UndoAndRestart.Beta.dll`은 베타 브랜치(게임 `0.115` 이상, 이 브랜치에서 빌드)용입니다. 베타 게임은 둘 다 불러오는데, 두 번째는 매니페스트의 `extra_dlls`로 불러오고, `UndoAndRestart.dll`이 베타 빌드만 시작시킵니다. 정식 게임은 `UndoAndRestart.dll`만 불러와 실행합니다. 창작마당 규칙에 맞게 어떤 DLL도 경로로 직접 불러오지 않습니다.

수동 설치: 릴리스 zip을 게임의 `mods` 폴더에 풀면 `mods/UndoAndRestart/` 안에 파일이 들어갑니다.

모드 버전은 `<게임 버전>.<모드 패치 번호>` 형식을 사용합니다. STS2
`0.114.0`의 첫 배포 버전은 `0.114.0.1`이며, 게임 버전이 그대로인 상태에서
모드만 추가 수정하면 마지막 번호를 1씩 올립니다. 모든 창작마당 업데이트
노트에는 지원하는 게임 버전을 명시합니다. 업데이트 노트를 게시하기 전에
최신 public 및 beta 게임 버전을 확인하고, 각 버전에 맞는 GitHub 릴리스의
직접 다운로드 링크를 함께 추가합니다.

창작마당 업데이트 노트는 다음 형식을 사용합니다.

```text
Game version : x.x.x
Mod version : x.x.x.x

- 변경 내용 1
- 변경 내용 2

For <최신 public 버전> -> <해당 GitHub 릴리스 다운로드 URL>
For <최신 beta 버전> -> <해당 GitHub 릴리스 다운로드 URL>
```

### 기능

- 되돌리기: 기본값은 왼쪽 방향키입니다.
- 다시 실행: 기본값은 오른쪽 방향키입니다.
- 층 다시 시작: 기본값은 `F5`입니다.
- 게임의 입력 설정 화면에서 세 기능의 단축키를 직접 변경할 수 있습니다.
- 같은 화면에서 컨트롤러 버튼도 지정할 수 있습니다(기본값은 지정 없음, Steam Input이 컨트롤러를 처리 중이면 지정 불가). 지정한 버튼은 원래 게임 동작도 그대로 하므로, 전투에서 잘 쓰지 않는 버튼(예: 오른쪽 스틱 좌우)을 고르세요.
- 모드 설정에서 키보드 단축키와 함께 사용할 마우스 옆 버튼 조작을 선택적으로 추가할 수 있습니다(`M4`: 되돌리기, `M5`: 다시 실행).
- 터치 화면이나 키보드 없이 플레이하는 경우를 위해 에너지 옆에 턴 종료 버튼 모양의 되돌리기 / 다시 실행 화면 버튼이 표시됩니다. 기본값은 켜짐이며, 드래그로 옮길 수 있고 모드 설정에서 위치 초기화나 끄기를 할 수 있습니다.
- 같은 설정으로 상단바의 우상단 아이콘 왼쪽에 턴 종료 버튼 모양의 층 다시 시작 버튼이 표시됩니다. 누르면 확인 창이 뜨고, 길게 누르면 상단바를 따라 옮길 수 있습니다.
- 전투 중 사용한 카드와 포션을 격자형 사용 기록 탭으로 볼 수 있습니다.
- 사용 기록 탭에서 특정 항목을 클릭하면 해당 스냅샷으로 이동합니다.
- 카드 선택창을 선택적으로 undo/redo 체크포인트에 포함할 수 있으며 기본값은 켜짐입니다.
- 모드 설정에서 최대 스냅샷 수, 사용 기록 탭 표시 여부, 카드 선택창 체크포인트 사용 여부, M4/M5 조작 추가 여부, 화면 버튼 표시와 위치 초기화를 조절할 수 있습니다.
- 사용자에게 표시되는 모드 문구는 영어, 한국어, 일본어, 중국어 간체, 중국어 번체 언어 파일로 분리되어 있습니다.

### 멀티플레이어 정책

이 모드는 `affects_gameplay=false`로 배포됩니다. 멀티플레이어 방에는 접속할 수 있어야 하지만, 전투 상태를 직접 되돌리는 기능은 싱글플레이 중심으로 설계되어 있습니다. 코드에서는 일반 멀티플레이어 런에서 스냅샷 캡처와 F5 재시작을 차단합니다.

### 문서

- STS2 0.113 스냅샷 감사: [SNAPSHOT_AUDIT_0.113.md](SNAPSHOT_AUDIT_0.113.md)
- 이전 STS2 0.111 스냅샷 감사: [SNAPSHOT_AUDIT_0.111.md](SNAPSHOT_AUDIT_0.111.md)
- STS2 0.111 복원 파이프라인 감사: [RESTORE_PIPELINE_AUDIT.md](RESTORE_PIPELINE_AUDIT.md)
- 이전 STS2 0.110 스냅샷 감사: [SNAPSHOT_AUDIT_0.110.md](SNAPSHOT_AUDIT_0.110.md)
- 이전 STS2 0.109 스냅샷 감사: [SNAPSHOT_AUDIT_0.109.md](SNAPSHOT_AUDIT_0.109.md)
- 한국어 구조 명세: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
- 한국어 C# 파일 명세: [docs/CS_FILE_SPEC.md](docs/CS_FILE_SPEC.md)

### 프로젝트 구조

```text
Undo.csproj
UndoAndRestart.json
UndoAndRestartCode/
tools/package_release.py
docs/
```

- `Undo.csproj`: C# 프로젝트와 STS2 런타임 DLL 참조를 정의합니다. `UndoAndRestart.Beta.dll`을 빌드합니다.
- `tools/package_release.py`: 두 빌드로 모드 폴더와 릴리스 zip을 만듭니다(`UndoAndRestart.dll`은 `release-0.111` 브랜치 빌드).
- `UndoAndRestart.json`: STS2 모드 매니페스트입니다.
- `UndoAndRestartCode/`: 실제 모드 소스입니다.
- `docs/ARCHITECTURE.md`: 스냅샷 엔진과 주요 흐름 설명입니다.
- `docs/CS_FILE_SPEC.md`: `.cs` 파일별 책임 명세입니다.

### 개발 노트

전반적인 리팩토링, 코드 명세서, README는 Codex, Claude에서 초안을 작성했고 개발자가 검토를 마친 후 업로드되었습니다.
