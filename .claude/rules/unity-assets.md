---
globs: ["Assets/**/*"]
---

# Unity 에셋 파일 규칙

## .meta 파일
- `.meta` 파일은 Unity Editor가 자동으로 생성·관리한다
- **에이전트는 `.meta` 파일을 직접 생성하거나 수정하지 않는다**
- 스크립트/에셋 파일만 생성하면 Editor가 열릴 때 자동으로 `.meta`를 생성한다
- Git에 `.meta` 파일 반드시 포함 (Editor가 생성한 것만)

## 씬·프리팹·에셋 텍스트 편집
- `.unity`, `.prefab`, `.asset`, `.mat` 파일을 텍스트로 수정한 후에는
  반드시 `unity-cli reserialize [파일경로]` 실행
- 직접 수정보다 `unity-cli exec`으로 C# 코드 실행 권장

## 디렉토리 구조
```
Assets/
├── Scripts/        ← C# 스크립트
├── Scenes/         ← 씬 파일
├── Prefabs/        ← 프리팹
├── SO/             ← ScriptableObject 파일
├── Materials/
├── Textures/
└── Sounds/
```

## 에셋 네이밍
| 종류 | 규칙 | 예시 |
|------|------|------|
| 씬 | PascalCase | `MainMenu.unity` |
| 프리팹 | PascalCase | `PlayerCharacter.prefab` |
| 스크립터블 오브젝트 | PascalCase + 타입 | `EnemyData_Goblin.asset` |
| 머티리얼 | PascalCase + `_Mat` | `Player_Mat.mat` |
