// TMPFontBatchEditor.cs
// Unity Editor 확장: 특정 TMP_FontAsset을 사용하는 모든 TextMeshPro / TextMeshProUGUI 컴포넌트를 찾아
// 폰트 애셋 / 폰트 사이즈 / 폰트 색 / 정렬을 일괄 변경합니다.
//
// 사용 방법:
//  1) 이 파일을 프로젝트의 Assets/Editor/ 폴더에 넣어주세요.
//  2) 메뉴: Tools > TMP > Font Batch Editor
//  3) (선택) Project 창에서 TMP_FontAsset 우클릭 > "Find TMP References (Batch Edit)" 로도 열 수 있습니다.
//
// 안전 장치:
//  - 씬 / 프리팹 인스턴스 변경: Undo.RecordObject 로 기록되어 Ctrl+Z 가능.
//  - 프리팹 애셋 변경: PrefabUtility.SaveAsPrefabAsset 으로 저장되며 Undo 불가 (확인 다이얼로그에서 명시).
//  - 프리팹 인스턴스는 RecordPrefabInstancePropertyModifications 로 오버라이드 마킹.
//    (프리팹 원본과는 독립된 "개별 컴포넌트"로 취급)
//  - Text Input(.text)은 의도적으로 노출하지 않습니다.

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Editor
{
    public class TMPPropertyEditor : EditorWindow
    {
        // ===== 검색 대상 =====
        private TMP_FontAsset _targetFont;
        private bool _searchInScenes = true;          // 현재 열려있는 씬에서 검색
        private bool _searchAllScenesInBuild = false; // Build Settings 에 등록된 모든 씬 검색
        private bool _searchInPrefabs = true;         // Assets 하위의 모든 프리팹 애셋에서 검색
        private bool _includeInactive = true;         // 비활성 오브젝트 포함

        // ===== 검색 결과 =====
        [Serializable]
        private class FoundEntry
        {
            public bool selected = true;

            // 씬 컴포넌트일 경우 직접 참조. 프리팹 애셋 컨텐츠는 적용 시점에 재로드하므로 null.
            public TMP_Text component;

            // UI 표시용
            public string locationLabel;

            // 프리팹 애셋일 경우 식별 정보
            public bool isPrefabAsset;
            public string assetPath;
            public string prefabComponentPath;   // 프리팹 루트로부터의 hierarchy 경로
            public int componentIndexOnGameObject; // 동일 GameObject 위의 TMP 중 몇 번째인지

            // 씬 프리팹 인스턴스 여부 (적용 시 오버라이드 마킹용)
            public bool isPrefabInstance;
        }

        private readonly List<FoundEntry> _results = new List<FoundEntry>();
        private Vector2 _resultsScroll;
        private Vector2 _propertiesScroll;

        // ===== 적용할 속성 =====
        // 향후 확장을 고려해 동일한 패턴 (applyXxx + newXxx) 을 유지.
        private bool _applyFontAsset; private TMP_FontAsset _newFontAsset;
        private bool _applyFontSize;  private float _newFontSize = 36f;
        private bool _applyColor;     private Color _newColor = Color.white;
        private bool _applyAlignment; private TextAlignmentOptions _newAlignment = TextAlignmentOptions.TopLeft;

        // 폴드아웃 상태
        private bool _foldFont = true;
        private bool _foldSize = true;
        private bool _foldColor = true;
        private bool _foldAlignment = true;

        // ====== 메뉴 등록 ======
        [MenuItem("Tools/TMP/Edit TMP property from font asset")]
        public static void OpenWindow()
        {
            var win = GetWindow<TMPPropertyEditor>("TMP Property Editor");
            win.minSize = new Vector2(520, 520);
            win.Show();
        }

        [MenuItem("Assets/Find TMP References (Batch Edit)", true)]
        private static bool ValidateFindReferences()
        {
            return Selection.activeObject is TMP_FontAsset;
        }

        [MenuItem("Assets/Find TMP References (Batch Edit)")]
        private static void FindReferencesFromAsset()
        {
            var font = Selection.activeObject as TMP_FontAsset;
            if (font == null) return;
            var win = GetWindow<TMPPropertyEditor>("TMP Property Editor");
            win.minSize = new Vector2(520, 520);
            win._targetFont = font;
            win.Show();
            win.SearchReferences();
        }

        // ====== GUI ======
        private void OnGUI()
        {
            DrawHeader();
            EditorGUILayout.Space();
            DrawSearchSection();
            EditorGUILayout.Space();
            DrawResultsSection();
            EditorGUILayout.Space();
            DrawPropertiesSection();
            EditorGUILayout.Space();
            DrawApplySection();
        }

        private void DrawHeader()
        {
            EditorGUILayout.LabelField("TMP Property Editor", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "지정한 TMP Font Asset 을 사용하는 TMP 컴포넌트를 찾아\n" +
                "Font Asset / Font Size / Color / Alignment 를 일괄 변경합니다.\n" +
                "씬/인스턴스 변경은 Undo(Ctrl+Z) 가능, 프리팹 애셋 변경은 영구 저장됩니다.",
                MessageType.Info);
        }

        private void DrawSearchSection()
        {
            EditorGUILayout.LabelField("1. Search", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                _targetFont = (TMP_FontAsset)EditorGUILayout.ObjectField(
                    new GUIContent("Target Font Asset", "이 폰트 애셋을 사용하는 TMP 컴포넌트를 찾습니다."),
                    _targetFont, typeof(TMP_FontAsset), false);

                _searchInScenes = EditorGUILayout.ToggleLeft("Search in currently open scenes", _searchInScenes);
                _searchAllScenesInBuild = EditorGUILayout.ToggleLeft(
                    "Also search all scenes registered in Build Settings (will open scenes)", _searchAllScenesInBuild);
                _searchInPrefabs = EditorGUILayout.ToggleLeft("Search in all prefab assets under /Assets", _searchInPrefabs);
                _includeInactive = EditorGUILayout.ToggleLeft("Include inactive GameObjects", _includeInactive);

                using (new EditorGUI.DisabledScope(_targetFont == null))
                {
                    if (GUILayout.Button("Search", GUILayout.Height(26)))
                    {
                        SearchReferences();
                    }
                }
            }
        }

        private void DrawResultsSection()
        {
            EditorGUILayout.LabelField($"2. Results ({_results.Count})", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Select All", GUILayout.Width(90)))
                    _results.ForEach(r => r.selected = true);
                if (GUILayout.Button("Deselect All", GUILayout.Width(100)))
                    _results.ForEach(r => r.selected = false);
                if (GUILayout.Button("Ping", GUILayout.Width(60)))
                {
                    var first = _results.FirstOrDefault(r => r.selected && r.component != null);
                    if (first != null) EditorGUIUtility.PingObject(first.component);
                }
                GUILayout.FlexibleSpace();
            }

            using (var scroll = new EditorGUILayout.ScrollViewScope(
                _resultsScroll, GUILayout.MinHeight(140), GUILayout.MaxHeight(260)))
            {
                _resultsScroll = scroll.scrollPosition;
                for (int i = 0; i < _results.Count; i++)
                {
                    var entry = _results[i];

                    using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                    {
                        entry.selected = EditorGUILayout.Toggle(entry.selected, GUILayout.Width(18));

                        if (entry.isPrefabAsset)
                        {
                            // 프리팹 애셋은 컴포넌트 참조가 없으므로 라벨로만 표시
                            EditorGUILayout.LabelField(entry.locationLabel, GUILayout.MinWidth(360));
                            if (GUILayout.Button("Ping", GUILayout.Width(44)))
                            {
                                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(entry.assetPath);
                                if (asset != null) EditorGUIUtility.PingObject(asset);
                            }
                        }
                        else
                        {
                            if (entry.component == null)
                            {
                                EditorGUILayout.LabelField("(missing)", EditorStyles.miniLabel);
                                continue;
                            }
                            EditorGUILayout.ObjectField(entry.component, typeof(TMP_Text), true, GUILayout.MinWidth(180));
                            EditorGUILayout.LabelField(entry.locationLabel, EditorStyles.miniLabel, GUILayout.MinWidth(180));
                            if (GUILayout.Button("Ping", GUILayout.Width(44)))
                            {
                                EditorGUIUtility.PingObject(entry.component);
                            }
                        }
                    }
                }
            }
        }

        private void DrawPropertiesSection()
        {
            EditorGUILayout.LabelField("3. Properties to apply (체크된 항목만 적용)", EditorStyles.boldLabel);

            using (var scroll = new EditorGUILayout.ScrollViewScope(_propertiesScroll, GUILayout.MinHeight(140)))
            {
                _propertiesScroll = scroll.scrollPosition;

                _foldFont = EditorGUILayout.Foldout(_foldFont, "Font Asset", true);
                if (_foldFont)
                {
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        DrawToggledRow(ref _applyFontAsset, "Font Asset", () =>
                            _newFontAsset = (TMP_FontAsset)EditorGUILayout.ObjectField(
                                _newFontAsset, typeof(TMP_FontAsset), false));
                    }
                }

                _foldSize = EditorGUILayout.Foldout(_foldSize, "Font Size", true);
                if (_foldSize)
                {
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        DrawToggledRow(ref _applyFontSize, "Font Size", () =>
                            _newFontSize = EditorGUILayout.FloatField(_newFontSize));
                    }
                }

                _foldColor = EditorGUILayout.Foldout(_foldColor, "Color", true);
                if (_foldColor)
                {
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        DrawToggledRow(ref _applyColor, "Vertex Color", () =>
                            _newColor = EditorGUILayout.ColorField(_newColor));
                    }
                }

                _foldAlignment = EditorGUILayout.Foldout(_foldAlignment, "Alignment", true);
                if (_foldAlignment)
                {
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        DrawToggledRow(ref _applyAlignment, "Alignment", () =>
                            _newAlignment = (TextAlignmentOptions)EditorGUILayout.EnumPopup(_newAlignment));
                    }
                }
            }
        }

        // 토글 + 우측 입력 필드를 한 줄에 표시하는 헬퍼 (확장 시 재사용)
        private static void DrawToggledRow(ref bool toggle, string label, Action drawField)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                toggle = EditorGUILayout.ToggleLeft(label, toggle, GUILayout.Width(200));
                using (new EditorGUI.DisabledScope(!toggle))
                {
                    drawField?.Invoke();
                }
            }
        }

        private void DrawApplySection()
        {
            EditorGUILayout.LabelField("4. Apply", EditorStyles.boldLabel);

            int sceneCount  = _results.Count(r => r.selected && !r.isPrefabAsset && r.component != null);
            int prefabCount = _results.Count(r => r.selected &&  r.isPrefabAsset);
            int totalCount  = sceneCount + prefabCount;

            using (new EditorGUI.DisabledScope(totalCount == 0 || !AnyPropertyApplied()))
            {
                if (GUILayout.Button($"Apply To Selected ({totalCount})", GUILayout.Height(32)))
                {
                    string msg =
                        $"Scene / Prefab Instance: {sceneCount} 개  (Undo 가능)\n" +
                        $"Prefab Asset: {prefabCount} 개  (⚠ Undo 불가, 파일이 영구 저장됨)\n\n" +
                        "계속하시겠습니까?";

                    if (EditorUtility.DisplayDialog("일괄 변경 확인", msg, "Apply", "Cancel"))
                    {
                        ApplyToSelected();
                    }
                }
            }

            if (!AnyPropertyApplied())
            {
                EditorGUILayout.HelpBox("적용할 속성을 하나 이상 체크하세요.", MessageType.None);
            }
        }

        private bool AnyPropertyApplied()
        {
            return _applyFontAsset || _applyFontSize || _applyColor || _applyAlignment;
        }

        // ====== 검색 ======
        private void SearchReferences()
        {
            _results.Clear();
            if (_targetFont == null)
            {
                EditorUtility.DisplayDialog("Target Font is null",
                    "검색할 TMP Font Asset 을 먼저 지정해주세요.", "OK");
                return;
            }

            try
            {
                // 1) 현재 열려있는 씬들
                if (_searchInScenes)
                {
                    for (int i = 0; i < SceneManager.sceneCount; i++)
                    {
                        var scene = SceneManager.GetSceneAt(i);
                        if (!scene.isLoaded) continue;
                        CollectFromScene(scene);
                    }
                }

                // 2) 빌드 세팅 씬 (현재 씬이 이미 1)에서 처리되었으면 중복하지 않기 위해 경로 기록)
                if (_searchAllScenesInBuild)
                {
                    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    {
                        Debug.LogWarning("[TMPFontBatchEditor] 씬 저장이 취소되어 빌드 씬 검색을 건너뜁니다.");
                    }
                    else
                    {
                        // 이미 열려있어서 1)에서 처리한 씬은 건너뜀
                        var alreadyProcessed = new HashSet<string>();
                        if (_searchInScenes)
                        {
                            for (int i = 0; i < SceneManager.sceneCount; i++)
                            {
                                var s = SceneManager.GetSceneAt(i);
                                if (!string.IsNullOrEmpty(s.path)) alreadyProcessed.Add(s.path);
                            }
                        }

                        var originalSetup = EditorSceneManager.GetSceneManagerSetup();
                        try
                        {
                            foreach (var sceneEntry in EditorBuildSettings.scenes)
                            {
                                if (!sceneEntry.enabled) continue;
                                if (string.IsNullOrEmpty(sceneEntry.path)) continue;
                                if (alreadyProcessed.Contains(sceneEntry.path)) continue;

                                var scene = EditorSceneManager.OpenScene(sceneEntry.path, OpenSceneMode.Single);
                                CollectFromScene(scene);
                            }
                        }
                        finally
                        {
                            if (originalSetup != null && originalSetup.Length > 0)
                                EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
                        }
                    }
                }

                // 3) 프리팹 애셋 (Assets 하위만, 그리고 GUID 의존성으로 1차 필터링)
                if (_searchInPrefabs)
                {
                    SearchInPrefabs();
                }

                Debug.Log($"[TMPFontBatchEditor] 검색 완료. {_results.Count} 개의 TMP 컴포넌트가 " +
                          $"'{_targetFont.name}' 폰트를 사용 중입니다.");
            }
            catch (Exception e)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogError($"[TMPFontBatchEditor] 검색 중 오류: {e}");
            }
        }

        private void SearchInPrefabs()
        {
            // 폰트 애셋의 GUID 를 사용해, 폰트를 의존성으로 갖는 프리팹만 1차 필터링.
            // Assets 하위만 검색.
            string fontPath = AssetDatabase.GetAssetPath(_targetFont);
            if (string.IsNullOrEmpty(fontPath))
            {
                Debug.LogWarning("[TMPFontBatchEditor] 폰트 애셋 경로를 찾을 수 없습니다.");
                return;
            }
            string fontGuid = AssetDatabase.AssetPathToGUID(fontPath);

            string[] allPrefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });

            // 의존성에 폰트가 포함된 프리팹만 추림
            var candidatePaths = new List<string>();
            for (int i = 0; i < allPrefabGuids.Length; i++)
            {
                if (EditorUtility.DisplayCancelableProgressBar(
                    "Filtering prefabs by dependency...",
                    $"{i + 1} / {allPrefabGuids.Length}",
                    (float)i / Math.Max(1, allPrefabGuids.Length)))
                {
                    EditorUtility.ClearProgressBar();
                    return;
                }

                var path = AssetDatabase.GUIDToAssetPath(allPrefabGuids[i]);
                if (string.IsNullOrEmpty(path)) continue;
                if (!path.StartsWith("Assets/")) continue; // 안전장치

                var deps = AssetDatabase.GetDependencies(path, false);
                bool referencesFont = false;
                for (int d = 0; d < deps.Length; d++)
                {
                    if (AssetDatabase.AssetPathToGUID(deps[d]) == fontGuid)
                    {
                        referencesFont = true;
                        break;
                    }
                }
                if (referencesFont) candidatePaths.Add(path);
            }

            // 후보 프리팹만 실제 로드해서 매칭되는 TMP 컴포넌트 수집
            int total = candidatePaths.Count;
            for (int i = 0; i < total; i++)
            {
                var path = candidatePaths[i];
                if (EditorUtility.DisplayCancelableProgressBar(
                    "Inspecting prefabs...", path, (float)i / Math.Max(1, total)))
                    break;

                var root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                try
                {
                    var tmps = root.GetComponentsInChildren<TMP_Text>(_includeInactive);

                    // 동일 GameObject 에 TMP 가 여러 개 붙어있을 가능성을 위해 인덱스 부여
                    var grouped = tmps.GroupBy(t => t.gameObject);
                    foreach (var g in grouped)
                    {
                        int index = 0;
                        foreach (var tmp in g)
                        {
                            if (tmp.font == _targetFont)
                            {
                                string compPath = GetHierarchyPath(tmp.transform);
                                _results.Add(new FoundEntry
                                {
                                    selected = true,
                                    component = null, // 적용 시 재로드
                                    isPrefabAsset = true,
                                    assetPath = path,
                                    prefabComponentPath = compPath,
                                    componentIndexOnGameObject = index,
                                    locationLabel = $"[Prefab] {path} / {compPath}"
                                                    + (index > 0 ? $" (TMP#{index})" : "")
                                });
                            }
                            index++;
                        }
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            EditorUtility.ClearProgressBar();
        }

        private void CollectFromScene(Scene scene)
        {
            var rootObjects = scene.GetRootGameObjects();
            foreach (var root in rootObjects)
            {
                var tmps = root.GetComponentsInChildren<TMP_Text>(_includeInactive);
                foreach (var tmp in tmps)
                {
                    if (tmp.font == _targetFont)
                    {
                        bool isInstance = PrefabUtility.IsPartOfPrefabInstance(tmp);
                        _results.Add(new FoundEntry
                        {
                            selected = true,
                            component = tmp,
                            isPrefabAsset = false,
                            isPrefabInstance = isInstance,
                            locationLabel = $"[Scene:{scene.name}] {GetHierarchyPath(tmp.transform)}"
                        });
                    }
                }
            }
        }

        private static string GetHierarchyPath(Transform t)
        {
            if (t == null) return "(null)";
            var stack = new Stack<string>();
            while (t != null)
            {
                stack.Push(t.name);
                t = t.parent;
            }
            return string.Join("/", stack);
        }

        // ====== 적용 ======
        private void ApplyToSelected()
        {
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("TMP Property Edit");

            try
            {
                // (1) 프리팹 애셋: 경로별로 묶어 한 번씩만 로드/저장
                var prefabGroups = _results
                    .Where(r => r.selected && r.isPrefabAsset && !string.IsNullOrEmpty(r.assetPath))
                    .GroupBy(r => r.assetPath);

                foreach (var group in prefabGroups)
                {
                    var path = group.Key;
                    var root = PrefabUtility.LoadPrefabContents(path);
                    if (root == null) continue;
                    try
                    {
                        bool anyChanged = false;
                        foreach (var entry in group)
                        {
                            var tmp = ResolvePrefabComponent(root, entry);
                            if (tmp == null)
                            {
                                Debug.LogWarning(
                                    $"[TMPFontBatchEditor] 프리팹 내 컴포넌트를 찾지 못해 건너뜁니다: " +
                                    $"{path} / {entry.prefabComponentPath} (TMP#{entry.componentIndexOnGameObject})");
                                continue;
                            }
                            ApplyProperties(tmp);
                            anyChanged = true;
                        }

                        if (anyChanged)
                        {
                            PrefabUtility.SaveAsPrefabAsset(root, path);
                        }
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(root);
                    }
                }

                // (2) 씬 / 프리팹 인스턴스
                foreach (var entry in _results.Where(r =>
                             r.selected && !r.isPrefabAsset && r.component != null))
                {
                    var tmp = entry.component;
                    Undo.RecordObject(tmp, "TMP Property Edit");

                    ApplyProperties(tmp);

                    if (entry.isPrefabInstance)
                    {
                        PrefabUtility.RecordPrefabInstancePropertyModifications(tmp);
                    }
                    EditorUtility.SetDirty(tmp);
                    EditorSceneManager.MarkSceneDirty(tmp.gameObject.scene);
                }

                Undo.CollapseUndoOperations(undoGroup);
                Debug.Log("[TMPFontBatchEditor] 적용 완료. (결과 리스트는 초기화됩니다)");
            }
            catch (Exception e)
            {
                Debug.LogError($"[TMPFontBatchEditor] 적용 중 오류: {e}");
            }
            finally
            {
                // 적용 후 폰트 매칭 상태가 달라졌을 수 있으므로 리스트 초기화 (사용자에게 Re-search 유도)
                _results.Clear();
                Repaint();
            }
        }

        // 프리팹 루트에서 hierarchy 경로 + 같은 GO 내 인덱스로 정확한 TMP_Text 컴포넌트 찾기
        private static TMP_Text ResolvePrefabComponent(GameObject root, FoundEntry entry)
        {
            // 루트 이름이 경로의 첫 토큰과 일치해야 정상
            var tokens = entry.prefabComponentPath.Split('/');
            if (tokens.Length == 0) return null;

            Transform current = root.transform;
            if (current.name != tokens[0]) return null;

            for (int i = 1; i < tokens.Length; i++)
            {
                var child = current.Find(tokens[i]);
                if (child == null) return null;
                current = child;
            }

            var tmps = current.GetComponents<TMP_Text>();
            if (entry.componentIndexOnGameObject < 0 || entry.componentIndexOnGameObject >= tmps.Length) 
                return null;

            return tmps[entry.componentIndexOnGameObject];
        }

        private void ApplyProperties(TMP_Text tmp)
        {
            if (_applyFontAsset && _newFontAsset != null) 
                tmp.font = _newFontAsset;
            if (_applyFontSize)
                tmp.fontSize = _newFontSize;
            if (_applyColor)
                tmp.color = _newColor;
            if (_applyAlignment)
                tmp.alignment = _newAlignment;

            tmp.SetAllDirty();
        }
    }
}
#endif
