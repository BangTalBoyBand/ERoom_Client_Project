using UnityEngine;

// ✅ Debug.Log를 가로채서 토스트 메시지로 보내는 커스텀 로그 핸들러
public class CustomToastLogHandler : ILogHandler
{
    private ILogHandler defaultLogHandler;

    // 생성자에서 기본 로그 핸들러를 받아 저장합니다.
    public CustomToastLogHandler(ILogHandler defaultHandler)
    {
        defaultLogHandler = defaultHandler;
    }

    public void LogFormat(LogType logType, Object context, string format, params object[] args)
    {
        // ✅ LogType.Log 타입일 때만 토스트 메시지 큐에 추가
        if (logType == LogType.Log)
        {
            string message = string.Format(format, args);
            ToastMessageController.Instance.ShowToast(message);
        }

        // Unity 콘솔에도 로그가 남도록 원래 핸들러 호출
        defaultLogHandler.LogFormat(logType, context, format, args);
    }

    public void LogException(System.Exception exception, Object context)
    {
        defaultLogHandler.LogException(exception, context);
    }
}