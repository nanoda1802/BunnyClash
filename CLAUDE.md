# BunnyClash

3-Match 퍼즐 기반 온라인 대전 게임. 싱글 플레이 없음, 멀티 전용.

## 게임 개요

- **모드 2종**
  - 듀오 대전 (1v1): 2인 매칭, 공유 보드를 턴마다 조작. 모든 라운드 종료 시 전투력 높은 쪽 승.
  - 다인 난투 (Battle Royale): 6인 매칭, 2인씩 페어링. 각 페어는 별개 보드 10회 조작, 누적 전투력 높은 쪽 승. 패배 시 체력 감소, 소진 시 탈락. 생존자끼리 새로 페어링. 우승자 결정 또는 탈락 시 세션 종료.
- **톤**: 편안하고 유쾌. 모든 이미지 요소는 크레파스 톤. 대전 게임이나 분위기는 가볍게.

> 모드별 세부 규칙(전투력 산식, 라운드 진행 디테일 등)은 이 문서에 없음. 작업 단위로 별도 전달됨.

## 도메인 용어

- **Bunny**: 플레이어블 3D 토끼. 8종(추가 가능). 각자 고유 스킬 + 선호 과일 보유.
- **Fruit**: 보드 타일. 5종 — 블루베리, 바나나, 키위, 딸기, 복숭아.
- **Item**: 8종(추가 가능). 각자 고유 효과, 보드에 영향.
- **Power**: 전투력. 라운드 승패 판정 기준 수치.

> 스킬·아이템의 구체 효과/수치는 이 문서에 없음. 작업 단위로 전달됨.

## 기술 스택

- Unity 6 (6000.3.14f1), URP
- 타겟: PC + Mobile
- 언어: C#
- 입력: New Input System

| 영역 | 라이브러리 |
|---|---|
| UI 구성 | uGUI + TextMeshPro |
| 비동기 | UniTask (async/await 기반) |
| 리소스 관리 | Addressables (로컬 수준, 별도 서버 없음) |
| 네트워크 | Netcode for GameObjects |
| 세션/매칭 | UGS Lobby + UGS Relay |
| 인증/유저 | UGS Authentication + Firebase (익명 로그인 → PlayerId 발급, 기기 기반 상태 유지, Firebase를 DB로) |
| 다국어 | Localization (한국어, 영어) |
| 트위닝 | PrimeTween (UI 애니메이션) |
| 결제 | Unity IAP (도입 미확정) |

## 기술 규약 (불변)

- 비동기/지연 로직은 **UniTask** 사용. 코루틴 신규 작성 금지.
- 입력은 **New Input System** 사용. 레거시 `Input` API 금지.
- 리소스 로딩은 **Addressables** 경유. 직접 경로 로드 금지.
- UI 트위닝은 **PrimeTween** 사용.
- 사용자 노출 문자열은 **Localization** 경유. 하드코딩 금지.
- `.meta` 파일은 생성·수정·삭제 대상이 아님. Unity가 관리.

## 어셈블리 정의 (asmdef) 원칙

- **Editor 코드**는 반드시 별도 asmdef로 분리 (`includePlatforms: Editor`). 런타임 빌드 오염 방지.
- **테스트 코드**는 반드시 별도 asmdef. Unity Test Framework 요구사항.
- **런타임**은 단일 어셈블리로 시작. 도메인 경계가 명확해지면 점진 분할.
- 어셈블리 간 의존은 **단방향**. 순환 참조 금지(컴파일 거부됨).

> 구체 분할 맵·네이밍 규칙은 `Assets/Scripts/` 스코프 문서에서 별도 관리.

## 컨텍스트 인덱스

- 애셋 루트: `Assets/`
- 스크립트: `Assets/Scripts/`
- 테스트: `Assets/Tests/`

> 하위 스코프 문서는 운영하며 추가됨.
