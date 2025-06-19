using System;
using System.Collections.Generic;
using Firebase.Firestore;
using UnityEngine;

namespace Manager
{
    #region 방(Room) 관련 모델

    /// <summary>
    /// Firestore 방 데이터 모델
    /// </summary>
    [FirestoreData]
    public class RoomData
    {
        [FirestoreProperty] public string roomId { get; set; }

        [FirestoreProperty] public string roomTitle { get; set; }

        [FirestoreProperty] public string roomDescription { get; set; }

        [FirestoreProperty] public string themeName { get; set; }

        [FirestoreProperty] public string difficulty { get; set; }

        [FirestoreProperty] public List<string> tags { get; set; }

        [FirestoreProperty] public int maxPlayers { get; set; }

        [FirestoreProperty] public int currentPlayers { get; set; }

        [FirestoreProperty] public int likeCount { get; set; }

        [FirestoreProperty] public int playCount { get; set; }

        [FirestoreProperty] public int commentCount { get; set; }

        [FirestoreProperty] public double rating { get; set; }

        [FirestoreProperty] public string creatorId { get; set; }

        [FirestoreProperty] public string creatorName { get; set; }

        [FirestoreProperty] public Timestamp createdDate { get; set; }

        [FirestoreProperty] public Timestamp lastUpdated { get; set; }

        [FirestoreProperty] public bool isPublished { get; set; }

        [FirestoreProperty] public bool isFeatured { get; set; }

        [FirestoreProperty] public string thumbnailUrl { get; set; }

        [FirestoreProperty] public string roomPrefabId { get; set; }

        [FirestoreProperty] public string version { get; set; }

        // 방 구조 데이터
        [FirestoreProperty] public RoomBounds roomBounds { get; set; }

        [FirestoreProperty] public List<RoomObject> objects { get; set; }

        [FirestoreProperty] public LightingData lighting { get; set; }

        [FirestoreProperty] public List<PuzzleData> puzzles { get; set; }
    }

    /// <summary>
    /// 방 크기 데이터
    /// </summary>
    [FirestoreData]
    public class RoomBounds
    {
        [FirestoreProperty] public double width { get; set; }

        [FirestoreProperty] public double height { get; set; }

        [FirestoreProperty] public double depth { get; set; }
    }

    /// <summary>
    /// 방 오브젝트 데이터
    /// </summary>
    [FirestoreData]
    public class RoomObject
    {
        [FirestoreProperty] public string objectId { get; set; }

        [FirestoreProperty] public string prefabName { get; set; }

        [FirestoreProperty] public string fbxPath { get; set; }

        [FirestoreProperty] public string fbxUrl { get; set; }

        [FirestoreProperty] public Vector3Data position { get; set; }

        [FirestoreProperty] public Vector3Data rotation { get; set; }

        [FirestoreProperty] public Vector3Data scale { get; set; }

        [FirestoreProperty] public ObjectProperties properties { get; set; }

        [FirestoreProperty] public Dictionary<string, object> customData { get; set; }
    }

    /// <summary>
    /// Vector3 데이터 (Firestore용)
    /// </summary>
    [FirestoreData]
    public class Vector3Data
    {
        [FirestoreProperty] public double x { get; set; }

        [FirestoreProperty] public double y { get; set; }

        [FirestoreProperty] public double z { get; set; }

        public Vector3Data()
        {
        }

        public Vector3Data(Vector3 v)
        {
            x = v.x;
            y = v.y;
            z = v.z;
        }

        public Vector3 ToVector3()
        {
            return new Vector3((float)x, (float)y, (float)z);
        }
    }

    /// <summary>
    /// 오브젝트 속성
    /// </summary>
    [FirestoreData]
    public class ObjectProperties
    {
        [FirestoreProperty] public bool isInteractable { get; set; }

        [FirestoreProperty] public bool hasPhysics { get; set; }

        [FirestoreProperty] public string layer { get; set; }

        [FirestoreProperty] public List<string> tags { get; set; }
    }

    /// <summary>
    /// 조명 데이터
    /// </summary>
    [FirestoreData]
    public class LightingData
    {
        [FirestoreProperty] public double ambientIntensity { get; set; }

        [FirestoreProperty] public double fogDensity { get; set; }

        [FirestoreProperty] public string fogColor { get; set; }
    }

    /// <summary>
    /// 퍼즐 데이터
    /// </summary>
    [FirestoreData]
    public class PuzzleData
    {
        [FirestoreProperty] public string puzzleId { get; set; }

        [FirestoreProperty] public string type { get; set; }

        [FirestoreProperty] public Vector3Data position { get; set; }

        [FirestoreProperty] public string solution { get; set; }

        [FirestoreProperty] public List<string> linkedObjects { get; set; }
    }

    #endregion

    #region 유저(User) 관련 모델

    /// <summary>
    /// 유저 데이터
    /// </summary>
    [FirestoreData]
    public class UserData
    {
        [FirestoreProperty] public string userId { get; set; }

        [FirestoreProperty] public string username { get; set; }

        [FirestoreProperty] public string displayName { get; set; }

        [FirestoreProperty] public string email { get; set; }

        [FirestoreProperty] public string profileAvatarUrl { get; set; }

        [FirestoreProperty] public int level { get; set; }

        [FirestoreProperty] public int experience { get; set; }

        [FirestoreProperty] public int credits { get; set; }

        [FirestoreProperty] public int premiumCredits { get; set; }

        [FirestoreProperty] public Timestamp registrationDate { get; set; }

        [FirestoreProperty] public Timestamp lastLoginDate { get; set; }

        [FirestoreProperty] public long totalPlayTime { get; set; }

        [FirestoreProperty] public string status { get; set; }

        [FirestoreProperty] public string bio { get; set; }

        [FirestoreProperty] public List<string> badges { get; set; }

        [FirestoreProperty] public List<Achievement> achievements { get; set; }

        [FirestoreProperty] public UserPreferences preferences { get; set; }
    }

    /// <summary>
    /// 업적 데이터
    /// </summary>
    [FirestoreData]
    public class Achievement
    {
        [FirestoreProperty] public string id { get; set; }

        [FirestoreProperty] public Timestamp unlockedAt { get; set; }
    }

    /// <summary>
    /// 유저 설정
    /// </summary>
    [FirestoreData]
    public class UserPreferences
    {
        [FirestoreProperty] public string language { get; set; }

        [FirestoreProperty] public string theme { get; set; }

        [FirestoreProperty] public bool soundEnabled { get; set; }

        [FirestoreProperty] public double musicVolume { get; set; }

        [FirestoreProperty] public double effectsVolume { get; set; }

        [FirestoreProperty] public bool notificationsEnabled { get; set; }

        [FirestoreProperty] public bool reducedMotion { get; set; }

        [FirestoreProperty] public bool highContrast { get; set; }
    }

    #endregion

    #region 플레이 세션(Play Session) 관련 모델

    /// <summary>
    /// 플레이 세션 데이터
    /// </summary>
    [FirestoreData]
    public class PlaySession
    {
        [FirestoreProperty] public string sessionId { get; set; }

        [FirestoreProperty] public string roomId { get; set; }

        [FirestoreProperty] public string userId { get; set; }

        [FirestoreProperty] public Timestamp startTime { get; set; }

        [FirestoreProperty] public Timestamp endTime { get; set; }

        [FirestoreProperty] public long duration { get; set; }

        [FirestoreProperty] public bool completed { get; set; }

        [FirestoreProperty] public int score { get; set; }

        [FirestoreProperty] public int hintsUsed { get; set; }

        [FirestoreProperty] public int puzzlesSolved { get; set; }

        [FirestoreProperty] public int puzzlesFailed { get; set; }

        [FirestoreProperty] public int playerCount { get; set; }

        [FirestoreProperty] public List<string> playerList { get; set; }

        [FirestoreProperty] public PerformanceMetrics performanceMetrics { get; set; }

        [FirestoreProperty] public GameProgress gameProgress { get; set; }
    }

    /// <summary>
    /// 성능 지표
    /// </summary>
    [FirestoreData]
    public class PerformanceMetrics
    {
        [FirestoreProperty] public double averageFPS { get; set; }

        [FirestoreProperty] public int peakMemoryUsage { get; set; }

        [FirestoreProperty] public int networkLatency { get; set; }
    }

    /// <summary>
    /// 게임 진행 상태
    /// </summary>
    [FirestoreData]
    public class GameProgress
    {
        [FirestoreProperty] public string progressId { get; set; }

        [FirestoreProperty] public List<Checkpoint> checkpoints { get; set; }

        [FirestoreProperty] public Vector3Data currentPosition { get; set; }

        [FirestoreProperty] public string currentArea { get; set; }

        [FirestoreProperty] public GameState gameState { get; set; }
    }

    /// <summary>
    /// 체크포인트
    /// </summary>
    [FirestoreData]
    public class Checkpoint
    {
        [FirestoreProperty] public string checkpointId { get; set; }

        [FirestoreProperty] public Timestamp timestamp { get; set; }

        [FirestoreProperty] public List<string> puzzlesCompleted { get; set; }

        [FirestoreProperty] public List<string> inventoryItems { get; set; }

        [FirestoreProperty] public List<string> unlockedAreas { get; set; }
    }

    /// <summary>
    /// 게임 상태
    /// </summary>
    [FirestoreData]
    public class GameState
    {
        [FirestoreProperty] public int health { get; set; }

        [FirestoreProperty] public int sanity { get; set; }

        [FirestoreProperty] public int stamina { get; set; }

        [FirestoreProperty] public List<string> inventory { get; set; }

        [FirestoreProperty] public List<string> discoveredClues { get; set; }

        [FirestoreProperty] public List<string> solvedPuzzles { get; set; }

        [FirestoreProperty] public List<string> triggeredEvents { get; set; }
    }

    #endregion

    #region 기타 모델

    /// <summary>
    /// 댓글/리뷰 데이터
    /// </summary>
    [FirestoreData]
    public class Comment
    {
        [FirestoreProperty] public string commentId { get; set; }

        [FirestoreProperty] public string roomId { get; set; }

        [FirestoreProperty] public string userId { get; set; }

        [FirestoreProperty] public string username { get; set; }

        [FirestoreProperty] public string content { get; set; }

        [FirestoreProperty] public int rating { get; set; }

        [FirestoreProperty] public Timestamp timestamp { get; set; }

        [FirestoreProperty] public int likes { get; set; }

        [FirestoreProperty] public int dislikes { get; set; }

        [FirestoreProperty] public List<Reply> replies { get; set; }

        [FirestoreProperty] public bool reported { get; set; }

        [FirestoreProperty] public bool edited { get; set; }
    }

    /// <summary>
    /// 댓글 답글
    /// </summary>
    [FirestoreData]
    public class Reply
    {
        [FirestoreProperty] public string replyId { get; set; }

        [FirestoreProperty] public string userId { get; set; }

        [FirestoreProperty] public string username { get; set; }

        [FirestoreProperty] public string content { get; set; }

        [FirestoreProperty] public Timestamp timestamp { get; set; }
    }

    /// <summary>
    /// 거래 데이터
    /// </summary>
    [FirestoreData]
    public class Transaction
    {
        [FirestoreProperty] public string transactionId { get; set; }

        [FirestoreProperty] public string userId { get; set; }

        [FirestoreProperty] public Timestamp timestamp { get; set; }

        [FirestoreProperty] public string type { get; set; }

        [FirestoreProperty] public string status { get; set; }

        [FirestoreProperty] public TransactionAmount amount { get; set; }

        [FirestoreProperty] public List<TransactionItem> items { get; set; }

        [FirestoreProperty] public string paymentMethod { get; set; }

        [FirestoreProperty] public Dictionary<string, object> paymentDetails { get; set; }

        [FirestoreProperty] public int bonusCredits { get; set; }

        [FirestoreProperty] public int totalCreditsReceived { get; set; }
    }

    [FirestoreData]
    public class TransactionAmount
    {
        [FirestoreProperty] public string currency { get; set; }

        [FirestoreProperty] public double value { get; set; }
    }

    [FirestoreData]
    public class TransactionItem
    {
        [FirestoreProperty] public string itemId { get; set; }

        [FirestoreProperty] public string itemName { get; set; }

        [FirestoreProperty] public int quantity { get; set; }

        [FirestoreProperty] public double unitPrice { get; set; }
    }

    /// <summary>
    /// 서버 로그 데이터
    /// </summary>
    [FirestoreData]
    public class ServerLog
    {
        [FirestoreProperty] public string logId { get; set; }

        [FirestoreProperty] public Timestamp timestamp { get; set; }

        [FirestoreProperty] public string logLevel { get; set; }

        [FirestoreProperty] public string eventType { get; set; }

        [FirestoreProperty] public string userId { get; set; }

        [FirestoreProperty] public string sessionId { get; set; }

        [FirestoreProperty] public string ipAddress { get; set; }

        [FirestoreProperty] public string userAgent { get; set; }

        [FirestoreProperty] public string action { get; set; }

        [FirestoreProperty] public Dictionary<string, object> details { get; set; }

        [FirestoreProperty] public Dictionary<string, object> errorInfo { get; set; }

        [FirestoreProperty] public ServerInfo serverInfo { get; set; }
    }

    [FirestoreData]
    public class ServerInfo
    {
        [FirestoreProperty] public string serverId { get; set; }

        [FirestoreProperty] public string region { get; set; }

        [FirestoreProperty] public string version { get; set; }
    }

    #endregion
}