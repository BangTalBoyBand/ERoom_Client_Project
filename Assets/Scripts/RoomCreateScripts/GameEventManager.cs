using System;
using UnityEngine;

public class GameEventManager : MonoBehaviour
{
    public static GameEventManager Instance;
    public void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void ShowExitDoorKeyPad()
    {
        Debug.Log($"[GameEventManager] 키패드 시작");
    }

    public void CloseExitDoorKeyPad()
    {
        Debug.Log($"[GameEventManager] 키패드 종료");
    }

    public void ExitComplete()
    {
        Debug.Log($"[GameEventManager] 탈출 성공!");
    }
}
