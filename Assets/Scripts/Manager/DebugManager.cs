using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem; // 새 Input System namespace 추가
using UnityEngine.SceneManagement;

public class DebugConsole : MonoBehaviour
{
    private Queue<string> logQueue = new Queue<string>();
    private bool showConsole = false;
    private Vector2 scrollPosition;
    public int maxLogs = 30;
    // 로그 타입별 표시 토글
    private bool showInfo = true, showWarning = true, showError = true;
    // 자동 스크롤 토글
    private bool autoScroll = true;
    // 커맨드 입력창
    private string commandInput = "";
    // 콘솔 창 위치 및 크기
    private Rect windowRect = new Rect(10, 10, 600, 300);
    // FPS 및 메모리 정보 변수
    private float deltaTime = 0.0f;
    // 명령어 히스토리 및 자동완성
    private List<string> commandHistory = new List<string>();
    private int historyIndex = -1;
    private List<string> availableCommands = new List<string> { "godmode", "clear", "loadscene", "event", "teleport", "hyejumodeoff" };
    // 명령어 설명 딕셔너리
    private Dictionary<string, string> commandHelps = new Dictionary<string, string> {
        {"godmode", "godmode : 무적 모드 활성화"},
        {"hyejumode", "hyejumode : 혜주모드 활성화"},
        {"hyejumodeoff", "hyejumodeoff : 혜주모드 비활성화"},
        {"clear", "clear : 콘솔 로그 전체 삭제"},
        {"loadscene", "loadscene [씬이름] : 해당 씬으로 이동"},
        {"event", "event [이벤트이름] : 이벤트/트리거 강제 실행"},
        {"teleport", "teleport [x] [y] [z] : 플레이어 위치 이동, teleport [오브젝트이름/별칭] [x] [y] [z] : 해당 오브젝트 또는 별칭 위치 이동"},
        {"objcount", "objcount : 전체 오브젝트 개수, objcount [타입명] : 해당 타입 오브젝트 개수, objcount detail : 주요 타입별 개수와 이름 목록 출력"},
        {"help", "help [명령어] : 명령어 사용법/목록 표시"}
    };
    [System.Serializable]
    public class AliasEntry {
        public string alias;
        public GameObject obj;
    }
    public List<AliasEntry> aliasList = new List<AliasEntry>();
    public Dictionary<string, GameObject> aliasObjects = new Dictionary<string, GameObject>();
    private bool hyejumodeOn = false;
    private float hyejuBlinkTimer = 0f;
    private bool hyejuBlinkState = false;

    public bool IsConsoleOpen => showConsole;

    private bool prevShowConsole = false;

    void OnEnable()
    {
        Application.logMessageReceived += HandleLog;
    }

    void OnDisable()
    {
        Application.logMessageReceived -= HandleLog;
    }

    void Start()
    {
        // 별칭 등록 리스트를 딕셔너리로 변환
        aliasObjects.Clear();
        foreach (var entry in aliasList)
        {
            if (!string.IsNullOrEmpty(entry.alias) && entry.obj != null)
                aliasObjects[entry.alias] = entry.obj;
        }
    }

    void Update()
    {
        // 새 Input System 적용: Keyboard.current
        if (Keyboard.current.backquoteKey.wasPressedThisFrame)
        {
            showConsole = !showConsole;
        }
        // FPS 계산
        deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;

        // 명령어 히스토리/자동완성 처리
        if (showConsole && Keyboard.current != null)
        {
            if (Keyboard.current.upArrowKey.wasPressedThisFrame)
            {
                if (commandHistory.Count > 0)
                {
                    historyIndex = Mathf.Clamp(historyIndex + 1, 0, commandHistory.Count - 1);
                    commandInput = commandHistory[commandHistory.Count - 1 - historyIndex];
                }
            }
            else if (Keyboard.current.downArrowKey.wasPressedThisFrame)
            {
                if (commandHistory.Count > 0)
                {
                    historyIndex = Mathf.Clamp(historyIndex - 1, -1, commandHistory.Count - 1);
                    if (historyIndex == -1) commandInput = "";
                    else commandInput = commandHistory[commandHistory.Count - 1 - historyIndex];
                }
            }
            else if (Keyboard.current.tabKey.wasPressedThisFrame)
            {
                // 자동완성: 입력한 글자로 시작하는 명령어 자동완성
                if (!string.IsNullOrEmpty(commandInput))
                {
                    var match = availableCommands.Find(cmd => cmd.StartsWith(commandInput));
                    if (!string.IsNullOrEmpty(match))
                    {
                        commandInput = match;
                    }
                }
            }
        }
        // hyejumode 깜빡임 타이머
        if (hyejumodeOn)
        {
            hyejuBlinkTimer += Time.unscaledDeltaTime;
            if (hyejuBlinkTimer > 0.5f)
            {
                hyejuBlinkState = !hyejuBlinkState;
                hyejuBlinkTimer = 0f;
            }
        }
        // 콘솔 상태 변화 감지해서 커서 상태 변경
        if (showConsole != prevShowConsole)
        {
            if (showConsole)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
            else
            {
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }
            prevShowConsole = showConsole;
        }
    }

    void HandleLog(string logString, string stackTrace, LogType type)
    {
        string message = $"[{type}] {logString}";
        logQueue.Enqueue(message);

        while (logQueue.Count > maxLogs)
            logQueue.Dequeue();
    }

    void OnGUI()
    {
        if (!showConsole) return;
        windowRect = GUI.Window(123456, windowRect, DrawConsoleWindow, "Debug Console");
    }

    void DrawConsoleWindow(int windowID)
    {
        // 실시간 FPS/메모리 정보 표시
        GUILayout.BeginHorizontal();
        float fps = 1.0f / deltaTime;
        long totalMemory = System.GC.GetTotalMemory(false) / (1024 * 1024);
        long unityUsed = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
        long unityReserved = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / (1024 * 1024);
        long unityMono = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / (1024 * 1024);
        GUILayout.Label($"FPS: {fps:F1}", GUILayout.Width(80));
        GUILayout.Label($"GC: {totalMemory}MB", GUILayout.Width(80));
        GUILayout.Label($"Unity Used: {unityUsed}MB", GUILayout.Width(120));
        GUILayout.Label($"Unity Reserved: {unityReserved}MB", GUILayout.Width(140));
        GUILayout.Label($"Mono: {unityMono}MB", GUILayout.Width(100));
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        // 로그 타입별 토글
        GUILayout.BeginHorizontal();
        showInfo = GUILayout.Toggle(showInfo, "Info");
        showWarning = GUILayout.Toggle(showWarning, "Warning");
        showError = GUILayout.Toggle(showError, "Error");
        autoScroll = GUILayout.Toggle(autoScroll, "Auto Scroll");
        if (GUILayout.Button("Copy All Logs", GUILayout.Width(120)))
        {
            GUIUtility.systemCopyBuffer = string.Join("\n", logQueue.ToArray());
        }
        GUILayout.EndHorizontal();

        // 로그 출력 영역
        GUILayout.BeginArea(new Rect(10, 40, windowRect.width - 20, windowRect.height - 100));
        scrollPosition = GUILayout.BeginScrollView(scrollPosition);
        foreach (var log in logQueue)
        {
            if ((log.Contains("[Log]") && showInfo) ||
                (log.Contains("[Warning]") && showWarning) ||
                (log.Contains("[Error]") && showError))
            {
                GUILayout.Label(log);
            }
        }
        if (autoScroll)
            scrollPosition.y = float.MaxValue;
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        // 커맨드 입력창
        GUILayout.BeginArea(new Rect(10, windowRect.height - 50, windowRect.width - 20, 40));
        GUILayout.BeginHorizontal();
        GUI.SetNextControlName("CommandInputField");
        commandInput = GUILayout.TextField(commandInput, GUILayout.ExpandWidth(true));
        GUI.FocusControl("CommandInputField");
        if (GUILayout.Button("Execute", GUILayout.Width(80)) || (Event.current.isKey && Event.current.keyCode == KeyCode.Return && GUI.GetNameOfFocusedControl() == "CommandInputField"))
        {
            if (!string.IsNullOrWhiteSpace(commandInput))
            {
                commandHistory.Add(commandInput);
                if (commandHistory.Count > 50) commandHistory.RemoveAt(0);
                historyIndex = -1;
                ProcessCommand(commandInput);
                commandInput = "";
            }
        }
        GUILayout.EndHorizontal();
        GUILayout.EndArea();

        // hyejumode 노란불 깜빡임 표시 (오른쪽 위)
        if (hyejumodeOn && hyejuBlinkState)
        {
            float size = 24f;
            float x = windowRect.width - size - 10f;
            float y = 10f;
            Color prev = GUI.color;
            GUI.color = Color.yellow;
            GUI.DrawTexture(new Rect(x, y, size, size), Texture2D.whiteTexture, ScaleMode.StretchToFill);
            GUI.color = prev;
        }

        GUI.DragWindow();
    }

    void ProcessCommand(string command)
    {
        if (string.IsNullOrWhiteSpace(command)) return;
        var args = command.Split(' ');
        switch (args[0])
        {
            case "godmode":
                Debug.Log("God mode activated!");
                break;
            case "hyejumode":
                hyejumodeOn = true;
                Debug.Log("코딩몬스터 혜주모드 활성화!");
                break;
            case "hyejumodeoff":
                hyejumodeOn = false;
                Debug.Log("코딩몬스터 혜주 퇴근zZ");
                break;
            case "clear":
                logQueue.Clear();
                break;
            case "loadscene":
                if (args.Length > 1)
                {
                    try { SceneManager.LoadScene(args[1]); }
                    catch { Debug.LogError($"씬 {args[1]} 로드 실패"); }
                }
                else Debug.Log("사용법: loadscene [씬이름]");
                break;
            case "event":
                if (args.Length > 1)
                {
                    Debug.Log($"이벤트 트리거: {args[1]}");
                    // 실제 이벤트 트리거 코드 추가 가능
                }
                else Debug.Log("사용법: event [이벤트이름]");
                break;
            case "teleport":
                if (args.Length == 4 && float.TryParse(args[1], out float x) && float.TryParse(args[2], out float y) && float.TryParse(args[3], out float z))
                {
                    var player = GameObject.FindGameObjectWithTag("Player");
                    if (player != null)
                    {
                        player.transform.position = new Vector3(x, y, z);
                        Debug.Log($"플레이어 위치 이동: ({x}, {y}, {z})");
                    }
                    else Debug.LogError("Player 태그 오브젝트를 찾을 수 없습니다.");
                }
                else if (args.Length == 5 && float.TryParse(args[2], out float ox) && float.TryParse(args[3], out float oy) && float.TryParse(args[4], out float oz))
                {
                    GameObject obj = null;
                    if (aliasObjects.ContainsKey(args[1]))
                        obj = aliasObjects[args[1]];
                    else
                        obj = GameObject.Find(args[1]);
                    if (obj != null)
                    {
                        obj.transform.position = new Vector3(ox, oy, oz);
                        Debug.Log($"{args[1]} 오브젝트 위치 이동: ({ox}, {oy}, {oz})");
                    }
                    else Debug.LogError($"{args[1]} 오브젝트(또는 별칭)를 찾을 수 없습니다.");
                }
                else Debug.Log("사용법: teleport [x] [y] [z] 또는 teleport [오브젝트이름/별칭] [x] [y] [z]");
                break;
            case "objcount":
                if (args.Length == 1)
                {
                    int total = FindObjectsOfType<GameObject>().Length;
                    Debug.Log($"현재 씬의 전체 오브젝트 개수: {total}");
                }
                else if (args[1].ToLower() == "detail")
                {
                    var allObjects = FindObjectsOfType<GameObject>();
                    Dictionary<string, int> typeCounts = new Dictionary<string, int>();
                    Dictionary<string, List<string>> typeNames = new Dictionary<string, List<string>>();
                    foreach (var obj in allObjects)
                    {
                        string type = obj.GetType().Name;
                        if (!typeCounts.ContainsKey(type)) typeCounts[type] = 0;
                        typeCounts[type]++;
                        if (!typeNames.ContainsKey(type)) typeNames[type] = new List<string>();
                        typeNames[type].Add(obj.name);
                    }
                    Debug.Log("[상세 오브젝트 타입별 개수 및 이름 목록]");
                    foreach (var kv in typeCounts)
                    {
                        Debug.Log($"{kv.Key} : {kv.Value}개");
                        string names = string.Join(", ", typeNames[kv.Key]);
                        Debug.Log($"  이름: {names}");
                    }
                }
                else
                {
                    string typeName = args[1];
                    var type = System.Type.GetType("UnityEngine." + typeName + ", UnityEngine");
                    if (type == null) type = System.Type.GetType(typeName);
                    if (type != null)
                    {
                        var found = FindObjectsOfType(type);
                        Debug.Log($"{typeName} 오브젝트 개수: {found.Length}");
                        List<string> names = new List<string>();
                        foreach (var obj in found) names.Add(((GameObject)obj).name);
                        Debug.Log($"  이름: {string.Join(", ", names)}");
                    }
                    else
                    {
                        Debug.Log($"{typeName} 타입을 찾을 수 없습니다.");
                    }
                }
                break;
            case "help":
                if (args.Length == 1)
                {
                    Debug.Log("사용 가능한 명령어:");
                    foreach (var kv in commandHelps)
                    {
                        Debug.Log(kv.Value);
                    }
                }
                else
                {
                    string key = args[1];
                    if (commandHelps.ContainsKey(key))
                        Debug.Log(commandHelps[key]);
                    else
                        Debug.Log($"{key} : 사용법 정보를 찾을 수 없습니다.");
                }
                break;
            default:
                Debug.Log($"Unknown command: {command}");
                break;
        }
    }
}