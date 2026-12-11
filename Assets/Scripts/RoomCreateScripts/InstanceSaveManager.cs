using System;
using System.IO;
using UnityEngine;
using ES3Internal;  // ES3 네임스페이스가 다르다면 `using ES3;` 등으로 변경하세요

public static class SaveManager
{
    // 마지막으로 사용한 key (필요시 재저장에 사용)
    private static string _lastKey;

    // 저장 디렉터리
    private static readonly string SaveDir = Application.persistentDataPath;

    // ES3Settings 헬퍼
    private static ES3Settings Settings(string fullPath) =>
        new ES3Settings(
            fullPath,
            ES3.ReferenceMode.ByRefAndValue,
            ES3.EncryptionType.None
        );

    /// <summary>
    /// 주어진 key와 root GameObject를 ".es3" 파일에 저장합니다.
    /// _lastKey에 key를 기록합니다.
    /// </summary>
    public static void Save(string key, GameObject root)
    {
        if (string.IsNullOrEmpty(key))
        {
            Debug.LogError("[SaveManager] key가 비어 있습니다.");
            return;
        }
        if (root == null)
        {
            Debug.LogError("[SaveManager] 저장할 GameObject(root)가 null입니다.");
            return;
        }

        string file = Path.Combine(SaveDir, key + ".es3");
        try
        {
            ES3.Save(key, root, Settings(file));
            _lastKey = key;
            Debug.Log($"[SaveManager] 저장 완료: {file} (key={key})");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveManager] ES3.Save 실패: {ex.Message}");
        }
    }

    /// <summary>
    /// 지정한 key로부터 ".es3" 파일을 로드하여 GameObject 계층을 복원합니다.
    /// 성공 시 인스턴스화된 GameObject를, 실패 시 null을 반환합니다.
    /// </summary>
    public static GameObject Load(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            Debug.LogError("[SaveManager] key가 비어 있습니다.");
            return null;
        }

        string file = Path.Combine(SaveDir, key + ".es3");
        if (!File.Exists(file))
        {
            Debug.LogError($"[SaveManager] 파일이 없습니다: {file}");
            return null;
        }

        try
        {
            // ES3Type_GameObject 등이 준비되어 있어야 합니다
            GameObject loaded = ES3.Load<GameObject>(key, Settings(file));
            if (loaded == null)
            {
                Debug.LogError($"[SaveManager] ES3.Load<GameObject>가 null을 반환했습니다. key={key}");
                return null;
            }

            // "(Clone)" 제거
            if (loaded.name.EndsWith("(Clone)"))
                loaded.name = loaded.name.Replace("(Clone)", "");

            Debug.Log($"[SaveManager] 로드 완료: {file} (key={key})");
            return loaded;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveManager] ES3.Load<GameObject> 실패: {ex.Message}");
            return null;
        }
    }
}