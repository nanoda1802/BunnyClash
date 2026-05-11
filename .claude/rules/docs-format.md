---
globs: ["_docs/**/*"]
---

# 문서 작성 규칙

## 디렉토리 구조
```
_docs/
├── logs/        ← 작업 기록
├── notes/       ← 구현 방법 및 작동 방식 설명 
├── plans/       ← 작업 계획 및 인수 인계 기록
└── specs/       ← 기능 명세
```

## 파일명 규칙
| 종류 | 형식 | 예시 |
|------|------|------|
| 기능 명세 | `SPEC_기능명.md` | `SPEC_PlayerMovement.md` |
| 작업 계획 | `PLAN_기능명.md` | `PLAN_InputSystem.md` |
| 인수인계서 | `HANDOVER_기능명.json` | `HANDOVER_InputSystem.json` |
| 기능 설명 | `NOTE_기능명.md` | `NOTE_InputSystem.md` |
| 작업 기록 | `LOG_YYYYMMDD.md` | `LOG_20250115.md` |


## 공통 규칙
- 제목은 `#` 하나, 섹션은 `##`
- 체크리스트는 `- [ ]` / `- [x]` 사용
- 코드 블록에 언어 명시: ` ```csharp `, ` ```bash `
- 날짜 형식: `YYYYMMDD`