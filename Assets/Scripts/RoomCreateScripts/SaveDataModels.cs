// 파일명: SaveDataModels.cs
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RoomCreation.Data
{
// 서버에 보낼 최종 JSON 구조 전체
    [System.Serializable]
    public class ServerPayload
    {
        public string uuid;
        public string ruid;
        public string theme;
        public string difficulty;
        public bool success;
        public string timestamp;
        public List<string> keywords;
        public Scenario_Net scenario;
        public Dictionary<string, string> scripts; // 원본 Base64 스크립트
        public Dictionary<string, JToken> model_tracking;

        // 런타임에 변경된 오브젝트들의 상태 정보
        public Dictionary<string, RuntimeObjectData> objects; 
    }

// 런타임에 상태가 변경된 각 오브젝트의 데이터
    [System.Serializable]
    public class RuntimeObjectData
    {
        public SerializableTransform transform;
        public string meshBase64;
        public string materialsBase64;
        public List<SavedScriptData> attachedScripts; // 디코딩된 스크립트 정보
    }

// Transform 정보를 직렬화하기 위한 간단한 클래스
    [System.Serializable]
    public class SerializableTransform
    {
        // Vector3 대신 float 배열로 데이터를 받습니다.
        public float[] position;
        public float[] rotation;
        public float[] scale;

        // 저장할 때 사용할 생성자
        public SerializableTransform(Transform t)
        {
            position = new float[] { t.localPosition.x, t.localPosition.y, t.localPosition.z };
            rotation = new float[] { t.localRotation.x, t.localRotation.y, t.localRotation.z, t.localRotation.w };
            scale = new float[] { t.localScale.x, t.localScale.y, t.localScale.z };
        }

        // JSON 역직렬화를 위한 기본 생성자
        public SerializableTransform() { }
    }

    [System.Serializable]
    public class SavedExistingObjectData
    {
        public string objectPathInMap; // 맵 안에서 찾기 위한 상대 경로
        public List<SavedScriptData> attachedScripts = new List<SavedScriptData>();
    }
    
// 스크립트 정보를 담는 최소 단위
    [System.Serializable]
    public class SavedScriptData
    {
        public string scriptName;
        public string sourceCode;
    }

// 씬에 있는 어떤 오브젝트에 어떤 스크립트들이 붙었는지에 대한 정보
    [System.Serializable]
    public class AttachedScriptInfo
    {
        // 씬에서 오브젝트를 찾기 위한 경로 (예: "map/rootGameObjects/Parrot")
        public string objectPath; 
        public List<SavedScriptData> scripts;
    }
}