---
name: unity-cli
description: Unity 에디터를 unity-cli로 제어할 때 사용. 컴파일 확인, 플레이모드 테스트, 콘솔 로그 조회, C# 코드 실행, 에셋 재직렬화 등 에디터 조작이 필요할 때 자동 로드.
allowed-tools: [PowerShell]
---

# unity-cli 사용 가이드

unity-cli는 HTTP로 Unity 에디터를 직접 제어하는 단일 바이너리입니다.
서버 실행 불필요 — Unity 패키지가 자동으로 수신 대기합니다.

> **⚠️ Windows 환경 주의**
> `Bash` 도구는 WSL(`/usr/bin/bash`) 환경이므로 Windows 바이너리인 unity-cli를 인식하지 못한다.
> **반드시 `PowerShell` 도구를 사용**할 것.
> unity-cli 경로는 `.claude/settings.json`의 `env.PATH`에 등록되어 있어야 한다.

## 사전 확인

```powershell
# Unity 연결 상태 및 프로젝트 정보 확인
unity-cli status
# 출력 예: Unity (port 8090): ready / Project: /path/to/project
```

Unity가 응답하지 않으면 명령 전송 전 자동으로 대기합니다 (컴파일/리로드 중일 때).

## 에디터 제어

```powershell
unity-cli editor play               # 플레이모드 진입
unity-cli editor play --wait        # 플레이모드 진입 후 완전히 로드될 때까지 대기 (권장)
unity-cli editor stop               # 플레이모드 종료
unity-cli editor pause              # 일시정지 (플레이모드 중에만)
unity-cli editor refresh            # 에셋 새로고침
unity-cli editor refresh --compile  # 새로고침 + 스크립트 재컴파일 (완료까지 대기)
```

## 콘솔 로그

```powershell
unity-cli console                           # 에러 + 경고 (기본)
unity-cli console --type error              # 에러만
unity-cli console --type error,warning,log  # 전체 로그
unity-cli console --lines 20 --type log     # 최근 20줄
unity-cli console --stacktrace user         # 유저 코드 스택트레이스 포함
unity-cli console --clear                   # 콘솔 초기화
```

## C# 코드 실행 (exec)

Unity 에디터 안에서 임의의 C# 코드를 실행합니다.
UnityEngine, UnityEditor, ECS 등 로드된 모든 어셈블리에 접근 가능합니다.

```powershell
# return으로 결과 출력
unity-cli exec "return Application.dataPath;"
unity-cli exec "return EditorSceneManager.GetActiveScene().name;"

# 프로젝트 전용 네임스페이스 추가
unity-cli exec "return World.All.Count;" --usings Unity.Entities

# 복잡한 코드는 stdin으로 파이프 (셸 이스케이프 문제 회피)
echo 'var go = new GameObject("Marker"); return go.name;' | unity-cli exec
# PowerShell에서 stdin 파이프:
@'
var go = new GameObject("Marker"); return go.name;
'@ | unity-cli exec
```

## 에셋 재직렬화 (reserialize)

텍스트로 `.prefab`, `.unity`, `.asset`, `.mat` 파일을 수정한 후 반드시 실행합니다.
Unity 직렬라이저로 다시 저장해 YAML 무결성을 보장합니다.

```powershell
unity-cli reserialize                               # 전체 프로젝트
unity-cli reserialize Assets/Prefabs/Player.prefab  # 특정 프리팹
unity-cli reserialize Assets/Scenes/Main.unity      # 특정 씬
```

## 테스트 실행

```powershell
unity-cli test                     # EditMode 테스트 (기본)
unity-cli test --mode PlayMode     # PlayMode 테스트
unity-cli test --filter MyClass    # 이름으로 필터
```

## 메뉴 실행

```powershell
unity-cli menu "File/Save Project"
unity-cli menu "Assets/Refresh"
```

## 커스텀 툴 확인

```powershell
unity-cli list  # 빌트인 + 프로젝트 커스텀 툴 전체 목록 및 파라미터 스키마 출력
```

## 구현 후 필수 체크 순서

```powershell
unity-cli console --type error              # 1. 컴파일 에러 확인
unity-cli editor play --wait                # 2. 플레이모드 진입
unity-cli console --type error,warning,log  # 3. 런타임 로그 확인
unity-cli editor stop                       # 4. 종료
```

## 다중 Unity 인스턴스

```powershell
unity-cli --project MyGame editor play  # 프로젝트 경로로 지정
unity-cli --port 8091 editor play       # 포트로 지정
```

## 주의사항

- Unity 창 비활성화 시 명령 지연 가능
  → **Edit → Preferences → General → Interaction Mode → No Throttling** 설정 권장
- 텍스트로 에셋 파일 수정 후에는 반드시 `reserialize` 실행
- `File/Quit` 메뉴 실행은 안전을 위해 차단됨
