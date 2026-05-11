---
paths:
  - "**/*.cs"
---

# C# 코드 컨벤션

## 네이밍

- 클래스, 구조체, 열거형, 메서드, 프로퍼티, 이벤트: `PascalCase`
- 인터페이스: `I` 접두어 + `PascalCase` (예: `IMovable`, `IDamageable`)
- public 필드, 상수: `PascalCase`
- private/protected 필드: `_camelCase` (예: `_health`, `_currentTile`)
- 로컬 변수, 매개변수: `camelCase`
- 열거형 멤버: `PascalCase`
- 제네릭 타입 파라미터: `T` 접두어 + `PascalCase` (예: `TResult`, `TItem`)

## 포매팅

- 들여쓰기: **Tab** 사용 (스페이스 아님)
- 중괄호: **Allman 스타일** (줄바꿈 후 중괄호)
- `var` 키워드: 타입이 명확한 경우 사용 가능, 모호한 경우 명시적 타입 선언
- 접근 제한자: `private` 포함 **항상 명시**할 것 (생략 금지)
- 한 줄로 표현 가능한 메서드/프로퍼티는 **expression body (`=>`)** 를 사용
- `SerializeField`는 using alias로 축약하여 선언부와 같은 행에 작성

```csharp
using SF = UnityEngine.SerializeField;

// SerializeField 축약 사용
[SF] private int _health;
[SF] private float _speed;

// expression body
public int Health => _health;
public bool IsDead => _health <= 0;
private void HandleDeath() => OnDeath?.Invoke();

// var 사용
var player = new Player();           // 타입이 명확 → var 허용
List<Tile> tiles = GetMatchedTiles(); // 반환 타입 불명확 → 명시적 선언

// 접근 제한자 항상 명시
private void Update() { ... }        // ○ 올바름
void Update() { ... }                // ✕ private 생략 금지
```

## null 처리

- null 조건부 연산자(`?.`, `??`)를 적극 사용한다.

```csharp
// 권장
OnDeath?.Invoke();
var name = player?.Name ?? "Unknown";
var tile = GetTile(pos) ?? fallbackTile;

// 지양
if (player != null) { name = player.Name; } else { name = "Unknown"; }
```

## 클래스 멤버 배치 순서

아래 순서를 따른다. `#region`은 메서드 영역에만 적용한다.

1. Constants / Enums (내부 열거형)
2. Static Fields
3. Fields (인스턴스 필드)
4. Properties
5. Events / Delegates
6. Unity Lifecycle Methods (`Awake`, `OnEnable`, `Start`, `Update`, `OnDisable`, `OnDestroy` 등)
7. Public Methods
8. Private Methods

```csharp
using SF = UnityEngine.SerializeField;

public class ExampleComponent : MonoBehaviour
{
	private const int MaxRetryCount = 3;

	private static int s_instanceCount;

	[SF] private int _health;
	private bool _isInitialized;

	public int Health => _health;
	public bool IsDead => _health <= 0;

	public event Action OnDeath;

	#region Unity Lifecycle

	private void Awake()
	{
		_isInitialized = true;
	}

	private void OnDestroy()
	{
		s_instanceCount--;
	}

	#endregion

	#region Public Methods

	public void TakeDamage(int amount)
	{
		_health -= amount;
		if (IsDead) HandleDeath();
	}

	#endregion

	#region Private Methods

	private void HandleDeath() => OnDeath?.Invoke();

	#endregion
}
```

## 주석

- 주석 언어: **한국어**로 작성
- 복잡한 로직이나 의도가 불분명한 코드에만 주석 추가
- TODO/FIXME 주석은 허용하되, 구체적 내용을 포함할 것

```csharp
// 좋은 예시
// 특정 매칭은 BattleRoyale 모드에서만 허용
private bool CanMatchInBattleRoyale() { ... }

// 나쁜 예시
// 데미지를 준다
public void TakeDamage(int amount) { ... }  // 메서드명으로 충분히 이해 가능
```

## 네임스페이스

- 모든 스크립트에 네임스페이스를 선언할 것
- 네임스페이스는 `Assets/Scripts/` 이하의 **폴더 경로를 반영**한다 (프로젝트명 접두어 없이)
- 예시: `Assets/Scripts/Board/Tiles/TileManager.cs` → `namespace Board.Tiles`

```csharp
// Assets/Scripts/Board/Tiles/TileManager.cs
namespace Board.Tiles
{
	public class TileManager : MonoBehaviour
	{
		...
	}
}
```

## using 문

- 정렬 순서에 대한 별도 규칙 없음 (IDE 기본 정렬 따름)
- 사용하지 않는 using 문은 제거할 것

## 기타

- 한 파일에 하나의 클래스 또는 인터페이스만 선언 (내부 클래스 제외)
- 구조체와 열거형은 관련 클래스 파일 내에 함께 선언해도 무방
- 매직 넘버 사용 금지: 상수 또는 설정값으로 추출할 것
- 상속이 필요 없는 클래스에는 `sealed`를 붙일 것 (성능 최적화 및 설계 의도 명시)
