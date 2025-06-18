using UnityEngine;
using UnityEngine.SceneManagement;
using System.Threading.Tasks;

public class SceneLoader : MonoBehaviour
{
    public async void LoadSceneAsyncAwait(string sceneName)
    {
        Debug.Log($"씬 {sceneName} 로드 시작");

        await LoadSceneTask(sceneName);

        Debug.Log($"씬 {sceneName} 로드 완료");
    }

    private async Task LoadSceneTask(string sceneName)
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        operation.allowSceneActivation = false;

        // 로드 진행 확인 (optional)
        while (operation.progress < 0.9f)
        {
            Debug.Log($"진행률: {operation.progress * 100}%");
            await Task.Yield(); // 한 프레임 양보
        }

        Debug.Log("씬 거의 로드 완료, 활성화 대기 중");

        // 최종 활성화
        operation.allowSceneActivation = true;

        while (!operation.isDone)
        {
            await Task.Yield();
        }
    }
}
