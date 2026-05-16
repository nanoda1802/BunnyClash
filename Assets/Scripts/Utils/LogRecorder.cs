using System;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
#endif

namespace Utils
{
    public enum LogLevel
    {
        Info,
        Warn,
        Error
    }

    [Flags]
    public enum LogCategory
    {
        Uncategorized = 1 << 0,
        Lobby = 1 << 1,
        // 필요할 때 추가
        // Player        = 1 << 1,
        // Enemy         = 1 << 2,
        // UI            = 1 << 3,
    }
    
    #if UNITY_EDITOR
    [InitializeOnLoad]
    #endif
    public static class LogRecorder
    {
        #if UNITY_EDITOR
        private const string RECORD_DIR_NAME = "_records";
        
        // EditorPrefs 키
        private const string ENABLED_PREF_KEY      = "Utils.LogRecorder.Enabled";
        private const string FILE_OUTPUT_PREF_KEY  = "Utils.LogRecorder.FileOutput";
        private const string MIN_LEVEL_PREF_KEY    = "Utils.LogRecorder.MinLevel";
        private const string CATEGORY_MASK_PREF_KEY = "Utils.LogRecorder.CategoryMask";

        private const string LOG_FORMAT_TYPE = "{0} [{1}_{2}_{3}]";
        private const string LOG_FORMAT_INSTANCE = "{0} [{1}_{2}({3})_{4}]";

        private static readonly StringBuilder TxtBuilder;
        private static readonly StringBuilder JsonlBuilder;

        private static uint _logCount;
        private static Type _recentType;
        private static string _recentInstance;
        private static bool _isRecordingThisSession;
        private static bool _fileOutputThisSession;
        private static LogLevel _minLevelThisSession;
        private static LogCategory _categoryMaskThisSession;

        private static bool HasLog => _logCount > 0;
        private static string DateForDirectoryName => DateTime.Now.ToString("yyyyMMdd");
        private static string TimeForFileName => DateTime.Now.ToString("HHmm");
        private static string CurTime => DateTime.Now.ToString("HH:mm:ss");

        public static bool IsEnabled
        {
            get => EditorPrefs.GetBool(ENABLED_PREF_KEY, false);
            set => EditorPrefs.SetBool(ENABLED_PREF_KEY, value);
        }

        public static bool FileOutput
        {
            get => EditorPrefs.GetBool(FILE_OUTPUT_PREF_KEY, true);
            set => EditorPrefs.SetBool(FILE_OUTPUT_PREF_KEY, value);
        }

        public static LogLevel MinLevel
        {
            get => (LogLevel)EditorPrefs.GetInt(MIN_LEVEL_PREF_KEY, (int)LogLevel.Info);
            set => EditorPrefs.SetInt(MIN_LEVEL_PREF_KEY, (int)value);
        }

        public static LogCategory CategoryMask
        {
            // 기본값: 모든 비트 켜짐 (All On)
            get => (LogCategory)EditorPrefs.GetInt(CATEGORY_MASK_PREF_KEY, ~0);
            set => EditorPrefs.SetInt(CATEGORY_MASK_PREF_KEY, (int)value);
        }

        public static string SaveRootPath =>
            Path.Combine(Directory.GetCurrentDirectory(), RECORD_DIR_NAME);
        
        [Serializable]
        private struct LogEntry
        {
            public string time;
            public string level;
            public string type;
            public string instance;
            public string msg;
            public int frame;
        }

        static LogRecorder()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;

            TxtBuilder = new StringBuilder();
            JsonlBuilder = new StringBuilder();
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode && _isRecordingThisSession) ExportRecord();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ReadyForRecord()
        {
            // 세션 시작 시점에 모든 설정 캡처
            _isRecordingThisSession = IsEnabled;
            if (!_isRecordingThisSession) return;
            
            _fileOutputThisSession = FileOutput;
            _minLevelThisSession = MinLevel;
            _categoryMaskThisSession = CategoryMask;

            TxtBuilder.Clear();
            JsonlBuilder.Clear();

            _logCount = 0;
            _recentType = null;
            _recentInstance = null;

            if (_fileOutputThisSession)
            {
                string categoriesStr = _categoryMaskThisSession.ToString();
                TxtBuilder.AppendLine($"<{CurTime} 기록 [{categoriesStr}]>");
                JsonlBuilder.AppendLine(
                    $"{{\"type\":\"session_start\",\"time\":\"{CurTime}\",\"categories\":\"{categoriesStr}\"}}");
            }

            Debug.Log($"[<b>{RECORD_DIR_NAME}</b>] 로그 기록을 시작합니다." +
                      (_fileOutputThisSession ? "" : " (파일 출력 비활성화 - 콘솔만 출력)"));
        }

        private static void ExportRecord()
        {
            if (!_fileOutputThisSession)
            {
                Debug.Log($"[<b>{RECORD_DIR_NAME}</b>] 옵션이 비활성화 상태입니다. 파일을 생성하지 않고 종료합니다.");
                return;
            }
            if (!HasLog)
            {
                Debug.Log($"[<b>{RECORD_DIR_NAME}</b>] 기록된 로그가 없어 파일을 생성하지 않았습니다.");
                return;
            }

            try
            {
                string directoryPath = Path.Combine(SaveRootPath, DateForDirectoryName);

                if (!Directory.Exists(directoryPath))
                    Directory.CreateDirectory(directoryPath);

                string fileBase = Path.Combine(directoryPath, TimeForFileName);
                string txtPath = fileBase + ".txt";
                string jsonlPath = fileBase + ".jsonl";

                // 동일 분대 덮어쓰기는 의도된 동작
                File.WriteAllText(txtPath, TxtBuilder.ToString());
                File.WriteAllText(jsonlPath, JsonlBuilder.ToString());

                Debug.Log($"[<b>{RECORD_DIR_NAME}</b>] 로그가 저장되었습니다: {txtPath}, {jsonlPath}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[<b>{RECORD_DIR_NAME}</b>] 로그 저장 중 오류 발생: {e.Message}");
            }
        }

        private static string LevelToString(LogLevel level) => level switch
        {
            LogLevel.Info => "info",
            LogLevel.Warn => "warn",
            LogLevel.Error => "error",
            _ => "info"
        };
        
        private static string LevelToTag(LogLevel level) => level switch
        {
            LogLevel.Info => "INFO",
            LogLevel.Warn => "WARN",
            LogLevel.Error => "ERROR",
            _ => "INFO"
        };

        private static void AppendLog(string msg, Type type, string instance, LogLevel level, LogCategory category)
        {
            if (!_isRecordingThisSession) return;
            if (type == null) return;

            // 레벨 필터: 세션 캡처된 최소 레벨 이상만 통과
            if (level < _minLevelThisSession) return;
            
            // 카테고리 필터: 세션 캡처된 마스크와 겹치는 비트가 있어야 통과
            if ((_categoryMaskThisSession & category) == 0) return;

            _logCount += 1;

            string typeName = type.Name;
            string levelTag = LevelToTag(level);
            string txtLog = string.IsNullOrEmpty(instance)
                ? string.Format(LOG_FORMAT_TYPE, msg, levelTag, typeName, CurTime)
                : string.Format(LOG_FORMAT_INSTANCE, msg, levelTag, typeName, instance, CurTime);

            // 콘솔 출력 (항상)
            switch (level)
            {
                case LogLevel.Warn: Debug.LogWarning(txtLog); break;
                case LogLevel.Error: Debug.LogError(txtLog); break;
                default: Debug.Log(txtLog); break;
            }

            // 파일 출력 비활성화면 버퍼링 스킵
            if (!_fileOutputThisSession) return;
            
            // txt: 타입 또는 인스턴스가 바뀌면 빈 줄로 시각적 구분
            if (_recentType != type || _recentInstance != instance)
            {
                TxtBuilder.AppendLine();
                _recentType = type;
                _recentInstance = instance;
            }

            TxtBuilder.AppendLine(txtLog);

            var entry = new LogEntry
            {
                time = CurTime,
                level = LevelToString(level),
                type = typeName,
                instance = instance ?? string.Empty,
                msg = msg,
                frame = Time.frameCount
            };
            JsonlBuilder.AppendLine(JsonUtility.ToJson(entry));
        }
        #endif

        [Conditional("UNITY_EDITOR")]
        public static void Write(string rawMsg, Type type, 
            LogLevel level = LogLevel.Info, LogCategory category = LogCategory.Uncategorized)
        {
            #if UNITY_EDITOR
            string msg = rawMsg?.Trim(' ');
            if (string.IsNullOrEmpty(msg)) return;
            AppendLog(msg, type, null, level, category);
            #endif
        }

        [Conditional("UNITY_EDITOR")]
        public static void Write(string rawMsg, UnityEngine.Object context, 
            LogLevel level = LogLevel.Info, LogCategory category = LogCategory.Uncategorized)
        {
            #if UNITY_EDITOR
            string msg = rawMsg?.Trim(' ');
            if (string.IsNullOrEmpty(msg) || context == null) return;
            AppendLog(msg, context.GetType(), context.name, level, category);
            #endif
        }
    }
}


#region 초안
// using System;
// using System.IO;
// using System.Text;
// using UnityEditor;
// using UnityEngine;
//
// #if UNITY_EDITOR
// namespace Utils
// {
//     [InitializeOnLoad]
//     public static class LogRecorder
//     {
//         private const string RECORD_DIR_NAME = "_record";
//
//         private const string LOG_DEFAULT_FORMAT = "{0} [{1}_{2}]";
//         private const string LOG_WARN_FORMAT = "{0} [{1}_{2}_WARN]";
//         
//         private static readonly StringBuilder RecordBuilder;
//
//         private static Type _recentType;
//
//         private static bool HasRecord => RecordBuilder is { Length: > 0 };
//         private static string DateForDirectoryName => DateTime.Now.ToString("yyyyMMdd");
//         private static string TimeForFileName => DateTime.Now.ToString("HHmm") + ".txt";
//         private static string CurTime => DateTime.Now.ToString("HH:mm:ss");
//         
//         
//         static LogRecorder()
//         {
//             EditorApplication.quitting += () =>
//             {
//                 EditorApplication.playModeStateChanged -= OnPlayModeChanged;
//             };
//             
//             EditorApplication.playModeStateChanged += OnPlayModeChanged;
//             
//             RecordBuilder = new StringBuilder();
//         }
//
//         private static void OnPlayModeChanged(PlayModeStateChange state)
//         {
//             switch (state)
//             {
//                 case PlayModeStateChange.EnteredPlayMode: ReadyForRecord();
//                     break;
//                 case PlayModeStateChange.ExitingPlayMode: ExportRecordToTxt();
//                     break;
//                 case PlayModeStateChange.EnteredEditMode:
//                     break;
//                 case PlayModeStateChange.ExitingEditMode:
//                     break;
//                 default:
//                     throw new ArgumentOutOfRangeException(nameof(state), state, null);
//             }
//         }
//
//         private static void ReadyForRecord()
//         {
//             RecordBuilder.Clear();
//             RecordBuilder.AppendLine($"<{CurTime} 기록>");
//
//             _recentType = null;
//             
//             Debug.Log($"[<b>{RECORD_DIR_NAME}</b>] 로그 기록을 시작합니다.");
//         }
//
//         private static void ExportRecordToTxt()
//         {
//             if (!HasRecord) return;
//             
//             try
//             {
//                 string rootPath = Directory.GetCurrentDirectory();
//                 string directoryPath = Path.Combine(rootPath, RECORD_DIR_NAME, DateForDirectoryName);
//                 
//                 if (!Directory.Exists(directoryPath))
//                     Directory.CreateDirectory(directoryPath);
//
//                 string filePath = Path.Combine(directoryPath, TimeForFileName);
//
//                 // 기존 파일이 있으면 덮어쓰기
//                 File.WriteAllText(filePath, RecordBuilder.ToString());
//
//                 Debug.Log($"[<b>{RECORD_DIR_NAME}</b>] 로그가 저장되었습니다: {filePath}");
//             }
//             catch (Exception e)
//             {
//                 Debug.LogError($"[<b>{RECORD_DIR_NAME}</b>] 로그 저장 중 오류 발생: {e.Message}");
//             }
//         }
//         
//         public static void Write(string rawMsg, Type type)
//         {
//             string msg = rawMsg.Trim(' ');
//             if (string.IsNullOrEmpty(msg)) return;
//
//             if (_recentType != type)
//             {
//                 RecordBuilder.AppendLine();
//                 _recentType = type;
//             }
//
//             var log = string.Format(LOG_DEFAULT_FORMAT, msg, nameof(type), CurTime);
//             
//             Debug.Log(log);
//             RecordBuilder.AppendLine(log);
//         }
//
//         public static void Warn(string rawMsg, Type type)
//         {
//             string msg = rawMsg.Trim(' ');
//             if (string.IsNullOrEmpty(msg)) return;
//             
//             if (_recentType != type)
//             {
//                 RecordBuilder.AppendLine();
//                 _recentType = type;
//             }
//             
//             var log = string.Format(LOG_WARN_FORMAT, msg, nameof(type), CurTime);
//             
//             Debug.LogWarning(log);
//             RecordBuilder.AppendLine(log);
//         }
//     }
// }
// #endif
#endregion