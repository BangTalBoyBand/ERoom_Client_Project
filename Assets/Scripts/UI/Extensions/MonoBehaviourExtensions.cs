using System;
using System.Collections;
using UnityEngine;

namespace UI.Extensions
{
    /// <summary>
    /// MonoBehaviour 클래스용 확장 메서드
    /// </summary>
    public static class MonoBehaviourExtensions
    {
        /// <summary>
        /// 지연된 호출을 실행합니다 (코루틴 기반)
        /// </summary>
        /// <param name="behaviour">대상 MonoBehaviour</param>
        /// <param name="delay">지연 시간 (초)</param>
        /// <param name="action">실행할 액션</param>
        /// <returns>시작된 코루틴</returns>
        public static Coroutine DelayedCall(this MonoBehaviour behaviour, float delay, Action action)
        {
            return behaviour.StartCoroutine(DelayedCallRoutine(delay, action));
        }

        private static IEnumerator DelayedCallRoutine(float delay, Action action)
        {
            yield return new WaitForSeconds(delay);
            action?.Invoke();
        }
    }
}
