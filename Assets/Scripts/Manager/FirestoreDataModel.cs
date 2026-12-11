using System;
using System.Collections.Generic;
using Firebase.Firestore;
using UnityEngine;

namespace Manager
{
    #region 방(Room) 데이터

    /// <summary>
    /// Firestore 방 데이터 모델
    /// </summary>
    [FirestoreData]
    public class RoomData
    {
        [FirestoreProperty] public string RoomId { get; set; }

        [FirestoreProperty] public string RoomTitle { get; set; }

        [FirestoreProperty] public string RoomDescription { get; set; }

        [FirestoreProperty] public string Theme { get; set; }

        [FirestoreProperty] public string Difficulty { get; set; }
        
        [FirestoreProperty] public List<string> Keywords { get; set; }

        // [FirestoreProperty] public int CurrentPlayers { get; set; }

        [FirestoreProperty] public int LikeCount { get; set; }

        [FirestoreProperty] public int PlayCount { get; set; }

        [FirestoreProperty] public List<string> CommentAuthorIds { get; set; }

        [FirestoreProperty] public string CreatorId { get; set; } // username으로 사용 예정

        [FirestoreProperty] public Timestamp CreatedDate { get; set; } // 최초 생성

        [FirestoreProperty] public Timestamp LastUpdated { get; set; } // 수정 후 

        //[FirestoreProperty] public bool isPublished { get; set; }

        [FirestoreProperty] public string Thumbnail { get; set; } //base64 인코딩된 데이터(함수로 전달 받음)

        [FirestoreProperty] public string RoomPrefabUrl { get; set; }

        [FirestoreProperty] public int Version { get; set; } // 수정된 횟수 something like v_1

        // 방 구조 데이터
        // [FirestoreProperty] public List<string> ObjectIds { get; set; } // 아래의 objectId를 사용.
        [FirestoreProperty] public List<RoomObject> Objects { get; set; }
    }

    /// <summary>
    /// 방 오브젝트 데이터
    /// </summary>
    [FirestoreData]
    public class RoomObject
    {
        [FirestoreProperty] public string ObjectId { get; set; } // 랜덤으로 생성

        [FirestoreProperty] public string Type { get; set; }

        [FirestoreProperty] public string Name { get; set; }
        
        [FirestoreProperty] public string Description { get; set; }
        
        [FirestoreProperty] public string PrefabPath { get; set; } //storage
    }

    #endregion

    #region 유저(User) 데이터

    /// <summary>
    /// 유저 데이터
    /// </summary>
    [FirestoreData]
    public class UserData
    {
        [FirestoreProperty] public string AvatarUrl { get; set; }
        [FirestoreProperty] public string Bio { get; set; }
        [FirestoreProperty] public bool CanChangeUsername { get; set; }
        [FirestoreProperty] public Timestamp CreatedAt { get; set; }
        [FirestoreProperty] public int Credits { get; set; }
        [FirestoreProperty] public string DisplayName { get; set; }
        [FirestoreProperty] public string Email { get; set; }
        [FirestoreProperty] public Timestamp LastLoginAt { get; set; }
        [FirestoreProperty] public int Level { get; set; }
        [FirestoreProperty] public int Points { get; set; }
        [FirestoreProperty] public string Role { get; set; }
        [FirestoreProperty] public UserSettings Settings { get; set; }
        [FirestoreProperty] public UserSocial Social { get; set; }
        [FirestoreProperty] public UserStats Stats { get; set; }
        [FirestoreProperty] public string Uid { get; set; } // Firebase User ID (UID)
        [FirestoreProperty] public Timestamp UpdatedAt { get; set; }
        [FirestoreProperty] public string Username { get; set; } // 고유 닉네임 (변경 가능성 고려)
    }

    /// <summary>
    /// 유저 설정 (Settings)
    /// </summary>
    [FirestoreData]
    public class UserSettings
    {
        [FirestoreProperty] public bool Achievements { get; set; }
        [FirestoreProperty] public bool FriendRequests { get; set; }
        [FirestoreProperty] public bool GameInvites { get; set; }
        [FirestoreProperty] public bool Marketing { get; set; }
        [FirestoreProperty] public bool Messages { get; set; }
        [FirestoreProperty] public bool Updates { get; set; }
    }

    /// <summary>
    /// 유저 소셜 관계 (Social)
    /// </summary>
    [FirestoreData]
    public class UserSocial
    {
        [FirestoreProperty] public List<string> Blocked { get; set; } // 차단된 유저 UID 목록
        [FirestoreProperty] public List<string> Followers { get; set; } // 팔로워 유저 UID 목록
        [FirestoreProperty] public List<string> Following { get; set; } // 팔로잉 유저 UID 목록
        [FirestoreProperty] public int FriendCount { get; set; }
        [FirestoreProperty] public List<string> Friends { get; set; } // 친구 유저 UID 목록
    }

    /// <summary>
    /// 유저 통계 (Stats)
    /// </summary>
    [FirestoreData]
    public class UserStats
    {
        [FirestoreProperty] public List<string> Achievements { get; set; } // 획득한 업적 ID 목록
        [FirestoreProperty] public double AvgClearTime { get; set; }
        [FirestoreProperty] public int MapsCompleted { get; set; }
        [FirestoreProperty] public int MapsCreated { get; set; }
        [FirestoreProperty] public long TotalPlayTime { get; set; } // 변경된 필드 이름 (기존 UserData의 TotalPlayTime)
        [FirestoreProperty] public double WinRate { get; set; }
    }

    #endregion
    
    #region 기타 데이터

    /// <summary>
    /// 댓글/리뷰 데이터
    /// </summary>
    [FirestoreData]
    public class Comment
    {
        [FirestoreProperty] public string CommentId { get; set; } 

        [FirestoreProperty] public string RoomId { get; set; } //

        [FirestoreProperty] public string UserId { get; set; }

        [FirestoreProperty] public string Content { get; set; }

        [FirestoreProperty] public Timestamp Timestamp { get; set; }

        // [FirestoreProperty] public bool Reported { get; set; }
    }
    
    #endregion
}