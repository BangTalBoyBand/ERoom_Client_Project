using System.Collections.Generic;
using UnityEngine;
using Data.Models;

namespace Data
{
    /// <summary>
    /// 방 데이터 제공자 컴포넌트
    /// </summary>
    public class RoomDataProvider : MonoBehaviour
    {
        [SerializeField] private int sampleRoomCount = 15;
        [SerializeField] private bool randomizeOnRefresh = true;

        private List<RoomData> cachedRooms;

        /// <summary>
        /// 방 목록을 가져옵니다. 실제 구현에서는 서버에서 데이터를 가져올 수 있습니다.
        /// </summary>
        public List<RoomData> GetRooms()
        {
            // 실제 앱에서는 서버 API를 호출하여 데이터를 가져옴
            // 샘플 데이터 생성

            if (cachedRooms == null || randomizeOnRefresh)
            {
                GenerateSampleRooms();
            }

            return cachedRooms;
        }

        private void GenerateSampleRooms()
        {
            cachedRooms = new List<RoomData>();

            for (int i = 1; i <= sampleRoomCount; i++)
            {
                cachedRooms.Add(RoomData.CreateSample(i));
            }
        }
    }
}
