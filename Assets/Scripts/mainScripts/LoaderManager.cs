using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class LoaderManager : MonoBehaviour
{
    public static LoaderManager Instance { get; private set; }
    private Loader loader;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            loader = FindObjectOfType<Loader>();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void LoadSceneAsync(string sceneName)
    {
        StartCoroutine(LoadSceneRoutine(sceneName));
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        loader?.Show();

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        while (!operation.isDone)
        {
            // loader?.SetProgress(operation.progress);
            yield return null;
        }

        loader?.Hide();
    }
}
