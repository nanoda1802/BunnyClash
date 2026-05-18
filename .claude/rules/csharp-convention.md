---
paths:
  - "**/*.cs"
---

# C# 코드 컨벤션

> 런타임·에디터 코드 기준. 테스트 코드는 `Assets/Tests/` 스코프 규칙이 우선한다.

## 네이밍

- 클래스, 구조체, 열거형, 메서드, 프로퍼티, 이벤트, 열거형 멤버: `PascalCase`
- 인터페이스: `I` 접두어 + `PascalCase` (예: `IMovable`)
- public 필드: `PascalCase`
- const 필드: `SCREAMING_SNAKE_CASE` (예: `MAX_RETRY_COUNT`)
- private/protected 필드: `_camelCase` (예: `_health`)
  - 단, `SerializeField`가 붙으면 `_` 없는 `camelCase` (예: `[SF] private int tryCount`). 인스펙터 표기와 일치시키기 위함.
- 로컬 변수, 매개변수: `camelCase`

## 포매팅

- 들여쓰기: **Tab**
- 중괄호: **Allman 스타일**. 단문 분기·반복도 **중괄호 생략 금지** (diff·검증 안정성).
- 접근 제한자: `private` 포함 **항상 명시** (생략 금지)
- 한 줄로 표현 가능한 메서드/프로퍼티는 **expression body (`=>`)**
- `var`: 우변이 `new` 또는 명시적 캐스트로 타입을 드러내면 `var` 사용. 메서드 반환값을 받으면 명시적 타입 선언.
- `SerializeField`는 using alias로 축약해 선언부와 같은 행에 작성

```csharp
using SF = UnityEngine.SerializeField;

[SF] private int health;
public int Health => health;
private void HandleDeath() => OnDeath?.Invoke();

var player = new Player();              // 우변이 타입을 드러냄 → var
List<Tile> tiles = GetMatchedTiles();  // 메서드 반환값 → 명시적

if (IsDead)
{
    HandleDeath();   // 단문도 중괄호
}
```

## 비동기

- 비동기는 UniTask 사용 (코루틴 신규 작성 금지 — 루트 규약).
- `~Async` 접미어를 강제하지 않는다. 비동기 여부는 호출부의 `await`/`.Forget()`으로 드러난다.
- 비동기 반환은 호출부에서 **`await` 또는 `.Forget()`으로 반드시 소비**한다. 미소비(누락) 금지.
- 비동기 예외를 **빈 `catch`로 삼키지 않는다**. 의도적으로 억제할 경우 `SuppressCancellationThrow()` 등 의도가 코드에 드러나는 수단을 쓰고, 그 결과를 분기 처리한다.

## 클래스 멤버 배치 순서

`#region`을 사용하지 않는다. 아래 순서만 따른다.

1. Constants / Enums
2. Static Fields
3. Fields
4. Properties
5. Events / Delegates
6. Unity Lifecycle Methods (`Awake`, `OnEnable`, `Start`, `Update`, `OnDisable`, `OnDestroy` 등)
7. Public Methods
8. Private Methods

```csharp
using SF = UnityEngine.SerializeField;

public sealed class ExampleComponent : MonoBehaviour
{
    private const int MAX_RETRY_COUNT = 3;

    private static int _instanceCount;

    [SF] private int health;
    private bool _isInitialized;

    public int Health => health;
    public bool IsDead => health <= 0;

    public event Action OnDeath;

    private void Awake()
    {
        _isInitialized = true;
    }

    private void OnDestroy()
    {
        _instanceCount--;
    }

    public void TakeDamage(int amount)
    {
        health -= amount;
        if (IsDead)
        {
            HandleDeath();
        }
    }

    private void HandleDeath() => OnDeath?.Invoke();
}
```

## 필드 노출

- 인스펙터 노출이 필요하면 public 필드가 아니라 `[SF] private` 필드를 쓴다. 외부 읽기가 필요하면 프로퍼티로 노출한다.
- public 필드는 상수성 데이터 등 캡슐화가 불필요하거나, event 키워드와 쓰이는 경우로 한정.

## 주석

- 언어: 한국어.
- **금지 — what 주석**: 코드가 *무엇을 하는지*를 그대로 옮긴 주석. 코드를 읽으면 바로 아는 내용의 반복.
- **권장 — why 주석**: 코드만 봐선 알 수 없는 *이유·결정·제약*에만 단다. 비자명한 도메인 규칙, 의도적으로 비직관적인 선택의 근거, 외부 제약(라이브러리 우회 등).
- `TODO`/`FIXME`는 허용하되 구체 내용 필수. `// TODO` 단독 금지.
- **XML 문서 주석(`///`)**: 외부에 노출되는 public 타입·메서드·이벤트에 작성한다. 단, 시그니처만으로 자명한 것(단순 getter 프로퍼티, 자명한 1줄 expression body)은 면제 — 자명한 멤버에 `///`를 다는 것은 what 주석과 같다. 비자명한 매개변수·반환·예외·제약은 `<param>`/`<returns>`/`<remarks>`로 기술.

```csharp
// ✕ what — 코드의 직역
// 데미지를 준다
public void TakeDamage(int amount) { ... }

// ○ why — 코드 밖 이유
// 특정 매칭은 BattleRoyale 모드에서만 허용
private bool CanMatchInBattleRoyale() { ... }

// ○ TODO — 구체 내용 포함
// TODO: 리롤 시 시드 고정 처리 필요

// ○ /// — 외부 사용자가 알아야 할 비자명 정보
/// <summary>현재 보드에서 해소 가능한 매칭을 모두 찾는다.</summary>
/// <param name="includeItems">배틀 아이템 효과로 생성된 매칭 포함 여부</param>
public IReadOnlyList<Match> FindMatches(bool includeItems) { ... }

// ✕ /// — 자명한 멤버엔 면제 (이런 주석 달지 말 것)
/// <summary>체력</summary>
public int Health => health;
```

## 네임스페이스

- 모든 스크립트에 선언.
- `Assets/Scripts/` 이하 폴더 경로를 반영 (프로젝트명 접두어 없이).
- 예: `Assets/Scripts/Board/Tiles/TileManager.cs` → `namespace Board.Tiles`

## using

- 정렬은 IDE 기본을 따른다.
- 미사용 using 제거.

## 기타

- 한 파일에 클래스/인터페이스 하나 (내부 클래스 제외).
- 구조체·열거형은 관련 클래스 파일 내 동거 무방.
- 매직 넘버 금지: 상수 또는 설정값으로 추출.
- 상속이 필요 없는 클래스에는 `sealed`를 붙인다.
