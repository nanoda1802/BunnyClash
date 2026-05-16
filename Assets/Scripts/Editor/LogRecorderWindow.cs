#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using Utils;

namespace Editor
{
    public class LogRecorderWindow : EditorWindow
    {
        private const string MENU_PATH = "Tools/LogRecorder";
        private const string WINDOW_TITLE = "LogRecorder";

        [MenuItem(MENU_PATH)]
        private static void Open()
        {
            var window = GetWindow<LogRecorderWindow>(WINDOW_TITLE);
            window.minSize = new Vector2(320, 280);
            window.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(4);

            DrawEnabledSection();
            
            EditorGUILayout.Space(8);
            
            // Enabled가 꺼져있으면 하위 옵션 비활성화
            using (new EditorGUI.DisabledScope(!LogRecorder.IsEnabled))
            {
                DrawFileOutputSection();
                EditorGUILayout.Space(8);
                DrawFilterSection();
                EditorGUILayout.Space(8);
                DrawPathSection();
            }
            
            EditorGUILayout.Space(8);
            DrawHelpBox();
        }

        private static void DrawEnabledSection()
        {
            EditorGUI.BeginChangeCheck();
            bool enabled = EditorGUILayout.ToggleLeft("Enabled", LogRecorder.IsEnabled, EditorStyles.boldLabel);
            if (EditorGUI.EndChangeCheck())
            {
                LogRecorder.IsEnabled = enabled;
                
                if (enabled)
                    Debug.Log("[<b>_records</b>] 로그 기록이 활성화되었습니다. (다음 플레이 모드부터 적용)");
                else
                    Debug.Log("[<b>_records</b>] 로그 기록이 비활성화되었습니다. (다음 플레이 모드부터 적용)");
            }
        }

        private static void DrawFileOutputSection()
        {
            EditorGUI.BeginChangeCheck();
            bool fileOutput = EditorGUILayout.ToggleLeft(
                new GUIContent("File Output", "켜져 있으면 파일을 저장합니다. 꺼져 있으면 콘솔에만 출력됩니다."),
                LogRecorder.FileOutput);
            if (EditorGUI.EndChangeCheck())
                LogRecorder.FileOutput = fileOutput;
        }

        private static void DrawFilterSection()
        {
            EditorGUILayout.LabelField("Filters", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            var minLevel = (LogLevel)EditorGUILayout.EnumPopup(
                new GUIContent("Min Level", "이 레벨 이상의 로그만 기록합니다."),
                LogRecorder.MinLevel);
            if (EditorGUI.EndChangeCheck())
                LogRecorder.MinLevel = minLevel;

            EditorGUI.BeginChangeCheck();
            var mask = (LogCategory)EditorGUILayout.EnumFlagsField(
                new GUIContent("Categories", "체크된 카테고리만 기록합니다."),
                LogRecorder.CategoryMask);
            if (EditorGUI.EndChangeCheck())
                LogRecorder.CategoryMask = mask;
        }

        private static void DrawPathSection()
        {
            EditorGUILayout.LabelField("Save Path", EditorStyles.boldLabel);
            
            string path = LogRecorder.SaveRootPath;
            EditorGUILayout.SelectableLabel(path,
                EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));

            using (new EditorGUI.DisabledScope(!Directory.Exists(path)))
            {
                if (GUILayout.Button("Open Folder"))
                    EditorUtility.RevealInFinder(path);
            }
        }

        private static void DrawHelpBox()
        {
            EditorGUILayout.HelpBox(
                "설정 변경은 다음 플레이 모드 진입 시점부터 적용됩니다.",
                MessageType.Info);
        }
    }
}
#endif