using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Newtonsoft.Json;
using UI.Data;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;

namespace UI.Controllers
{
    /// <summary>
    /// GameMainScene UI 전체를 관리하는 컨트롤러
    /// </summary>
    public class MainGameUIController : MonoBehaviour
    {
        [Header("UI Document")]    
        [SerializeField] private UIDocument uiDocument;

        [Header("Timer Settings")]    
        [Tooltip("초 단위 카운트다운 시작 시간")]
        [SerializeField] private float startTimeSeconds = 90 * 60f;

        // UI Elements
        private VisualElement root;
        private Button testButton;
        private Button exitButton;
        private Button settingsButton;
        private Button docsButton;
        private VisualElement hintModal;
        private VisualElement docsSideView;
        private ListView puzzlesListView;
        private Label timerLabel;
        private Image userThumb;
        private Label userNameLabel;
        private Label userLevelLabel;
        private Label userCreditsLabel;

        private float remainingTime;
        private Coroutine timerCoroutine;

        private void Awake()
        {
            if (uiDocument == null)
                uiDocument = GetComponent<UIDocument>();

            if (uiDocument == null)
                Debug.LogError("[GameMainUIController] UIDocument를 찾을 수 없습니다!");
        }

        private void OnEnable()
        {
            userThumb = uiDocument.rootVisualElement.Q<Image>("img-user-thumb");
            StartCoroutine(LoadThumbnail("https://img.freepik.com/premium-photo/adorable-white-pomeranian-puppy-spitz_463999-7.jpg?semt=ais_hybrid&w=740"));
            
            InitializeUI();
            RegisterEvents();
            StartTimer();
        }

        private void OnDisable()
        {
            UnregisterEvents();
            if (timerCoroutine != null)
                StopCoroutine(timerCoroutine);
        }

        private void InitializeUI()
        {
            root = uiDocument.rootVisualElement;

            testButton      = root.Q<Button>("btn-test");
            exitButton      = root.Q<Button>("btn-exit");
            settingsButton  = root.Q<Button>("btn-settings");
            docsButton      = root.Q<Button>("btn-docs");

            hintModal       = root.Q<VisualElement>("hint-modal");
            docsSideView    = root.Q<VisualElement>("docs-sideview");
            puzzlesListView = root.Q<ListView>("listview-puzzles");

            timerLabel      = root.Q<Label>("lbl-timer");

            userThumb       = root.Q<Image>("img-user-thumb");
            userNameLabel   = root.Q<Label>("lbl-username");
            userLevelLabel  = root.Q<Label>("lbl-user-level");
            userCreditsLabel= root.Q<Label>("lbl-credits");

            // 초기 숨김 상태 보장
            hintModal.visible    = false;
            docsSideView.visible = false;
        }

        private void RegisterEvents()
        {
            testButton.clicked   += OnTestButtonClicked;
            exitButton.clicked   += OnExitButtonClicked;
            settingsButton.clicked += OnSettingsButtonClicked;
            docsButton.clicked   += ToggleDocsSideView;
        }

        private void UnregisterEvents()
        {
            testButton.clicked   -= OnTestButtonClicked;
            exitButton.clicked   -= OnExitButtonClicked;
            settingsButton.clicked -= OnSettingsButtonClicked;
            docsButton.clicked   -= ToggleDocsSideView;
        }

        private void OnTestButtonClicked()
        {
            Debug.Log("[GameMainUIController] Test 버튼 클릭됨");

            // test();
            StartCoroutine(LoadMapAndSavedObjects());
        }

        private void test()
        {
            string filePath = Path.Combine(Application.persistentDataPath, "roomSave.dat");
            if (!File.Exists(filePath))
            {
                Debug.LogError($"[TestDeserializer] 파일을 찾을 수 없습니다: {filePath}");
                return;
            }

            SaveData loadedData;
            try
            {
                using var fs = File.OpenRead(filePath);
                var bf = new BinaryFormatter();
                loadedData = bf.Deserialize(fs) as SaveData;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[TestDeserializer] 역직렬화 실패: {ex.Message}");
                return;
            }

            if (loadedData == null || loadedData.objects == null)
            {
                Debug.LogError("[TestDeserializer] 데이터가 비어있습니다.");
                return;
            }

            bool found = false;
            Debug.Log($"[TestDeserializer] 전체 오브젝트 개수: {loadedData.objects.Count}");

            foreach (var obj in loadedData.objects)
            {
                Debug.Log($"[TestDeserializer] 경로: {obj.path}");
                if (obj.path.EndsWith("GameManager") || obj.path.Contains("/GameManager"))
                {
                    found = true;
                    Debug.Log($"[TestDeserializer] ▶ GameManager 오브젝트를 찾았습니다: {obj.path}");
                }
            }

            if (!found)
                Debug.LogWarning("[TestDeserializer] GameManager 오브젝트가 저장 데이터에 없습니다.");
        }
        
        private IEnumerator LoadMapAndSavedObjects()
        {
            // 1) 바이너리 DAT 파일 읽기
            string datPath = Path.Combine(Application.persistentDataPath, "roomSave.dat");
            if (!File.Exists(datPath))
            {
                Debug.LogError($"[MainGameUIController] DAT 파일을 찾을 수 없습니다: {datPath}");
                yield break;
            }

            SaveData saveData;
            try
            {
                using var fs = File.OpenRead(datPath);
                var bf = new BinaryFormatter();
                saveData = bf.Deserialize(fs) as SaveData;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[MainGameUIController] DAT 역직렬화 오류: {ex.Message}");
                yield break;
            }

            if (saveData == null)
            {
                Debug.LogError("[MainGameUIController] 로드된 데이터가 null입니다.");
                yield break;
            }

            // 2) theme 에 따라 Addressables 키 결정
            string addressKey = saveData.theme switch
            {
                "surgery"   => "testMap01.prefab",
                "garage"    => "testMap02.prefab",
                "victoria"  => "testMap03.prefab",
                "horror"    => "testMap04.prefab",
                "warehouse" => "testMap05.prefab",
                "funeral"   => "testMap06.prefab",
                _ => null
            };
            if (string.IsNullOrEmpty(addressKey))
            {
                Debug.LogError($"[MainGameUIController] 알 수 없는 theme 값: {saveData.theme}");
                yield break;
            }

            LoadSceneRuntime();
        }
        
        /// <summary>
        /// InstanceSaveManager에서 key에 해당하는 ES3 파일을 로드합니다.
        /// </summary>
        /// <param name="key">SaveInstance에서 사용한 키</param>
        public void LoadSceneRuntime()
        {
            const string KEY = "roomSave";

            // 1) ES3 파일에서 불러오기
            GameObject loadedRoot = SaveManager.Load(KEY);
            if (loadedRoot == null)
            {
                Debug.LogError($"[Load] '{KEY}' 로드 실패 (null 반환)");
                return;
            }

            // 2) 이름 복원
            loadedRoot.name = "rootGameObjects";
            Debug.Log($"[Load] 전체 계층 복원 완료: key={KEY}");
        }
        
        private void ToggleDocsSideView()
        {
            docsSideView.visible = !docsSideView.visible;
        }

        private void OnExitButtonClicked()
        {
            // 빌드 환경에서는 Application.Quit()
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            Application.Quit();
            #endif
        }

        private void OnSettingsButtonClicked()
        {
            Debug.Log("[GameMainUIController] Settings 버튼 클릭됨");
            // TODO: 설정창 표시 로직 추가
        }

        private void StartTimer()
        {
            remainingTime = startTimeSeconds;
            timerCoroutine = StartCoroutine(UpdateTimer());
        }

        private IEnumerator LoadThumbnail(string url)
        {
            using (var uwr = UnityWebRequestTexture.GetTexture(url))
            {
                yield return uwr.SendWebRequest();
                if (uwr.result == UnityWebRequest.Result.Success)
                {
                    var tex = DownloadHandlerTexture.GetContent(uwr);
                    userThumb.image = tex;             // Texture2D 할당
                }
                else
                {
                    Debug.LogError($"이미지 로드 실패: {uwr.error}");
                }
            }
        }
        
        private IEnumerator UpdateTimer()
        {
            while (remainingTime > 0f)
            {
                UpdateTimerLabel();
                yield return null;
                remainingTime -= Time.deltaTime;
            }

            remainingTime = 0f;
            UpdateTimerLabel();
        }

        private void UpdateTimerLabel()
        {
            int minutes      = Mathf.FloorToInt(remainingTime / 60f);
            int seconds      = Mathf.FloorToInt(remainingTime % 60f);
            int milliseconds = Mathf.FloorToInt((remainingTime - Mathf.Floor(remainingTime)) * 1000f);
            timerLabel.text = string.Format("{0:00}:{1:00}:{2:000}", minutes, seconds, milliseconds);
        }

        /// <summary>
        /// 유저 정보 업데이트
        /// </summary>
        public void SetUserInfo(Sprite thumbnail, string userName, int level, int credits)
        {
            if (userThumb != null)        userThumb.sprite = thumbnail;
            if (userNameLabel != null)    userNameLabel.text = userName;
            if (userLevelLabel != null)   userLevelLabel.text = $"Lv.{level}";
            if (userCreditsLabel != null) userCreditsLabel.text = credits.ToString();
        }

        /// <summary>
        /// 퍼즐 목록 설정
        /// </summary>
        public void SetPuzzles(List<string> puzzles)
        {
            if (puzzlesListView == null) return;
            puzzlesListView.itemsSource = puzzles;
            puzzlesListView.makeItem  = () => new Label();
            puzzlesListView.bindItem  = (element, i) =>
            {
                var label = element as Label;
                label.text = puzzles[i];
            };
            puzzlesListView.selectionType = SelectionType.None;
            puzzlesListView.Rebuild();
        }
    }
}
