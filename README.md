# Undo And Restart: build for game 0.111

This branch builds `UndoAndRestart.dll`, the DLL that every game version loads. It is the full mod for the main-branch game (`0.111`). On a beta game (`0.115` and later) it does not start itself: it starts `UndoAndRestart.Beta.dll`, which is built from the `main` branch.

One release holds both DLLs. The mod's description, installation and controls are in the [README on `main`](https://github.com/yuudong123/Sts2UndoAndRestart/blob/main/README.md), and the build steps are in [docs/BUILDING.md](https://github.com/yuudong123/Sts2UndoAndRestart/blob/main/docs/BUILDING.md).

- [Architecture](docs/ARCHITECTURE.en.md)
- [C# file specification](docs/CS_FILE_SPEC.en.md)
- [Audit records](docs/audits/)

## 한국어

이 브랜치는 모든 게임 버전이 불러오는 `UndoAndRestart.dll`을 빌드합니다. 정식 브랜치 게임(`0.111`)용 전체 모드이고, 베타 게임(`0.115` 이상)에서는 자신 대신 `main` 브랜치에서 빌드한 `UndoAndRestart.Beta.dll`을 시작시킵니다.

릴리스 하나에 두 DLL이 모두 들어 있습니다. 모드 설명과 설치 방법, 조작은 [`main` 브랜치의 README](https://github.com/yuudong123/Sts2UndoAndRestart/blob/main/README.ko.md)에 있습니다.

- [구조 명세](docs/ARCHITECTURE.md)
- [C# 파일 명세](docs/CS_FILE_SPEC.md)
- [점검 기록(영어)](docs/audits/)
