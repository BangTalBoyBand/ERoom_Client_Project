using System.Collections.Generic;
using Firebase.Firestore;
using Newtonsoft.Json;


namespace Manager
{
    [FirestoreData]
    public class JsonRoom
    {
        [JsonProperty("uuid")]
        [FirestoreProperty] public string Uuid { get; set; }

        [JsonProperty("ruid")]
        [FirestoreProperty] public string Ruid { get; set; }

        [JsonProperty("theme")]
        [FirestoreProperty] public string Theme { get; set; }

        [JsonProperty("difficulty")]
        [FirestoreProperty] public string Difficulty { get; set; }

        [JsonProperty("success")]
        [FirestoreProperty] public bool Success { get; set; }

        [JsonProperty("timestamp")]
        [FirestoreProperty] public string Timestamp { get; set; }

        [JsonProperty("keywords")]
        [FirestoreProperty] public List<string> Keywords { get; set; }

        [JsonProperty("scenario")]
        [FirestoreProperty] public Scenario Scenario { get; set; }

        [JsonProperty("scripts")]
        [FirestoreProperty] public Dictionary<string, string> Scripts { get; set; }

        [JsonProperty("model_tracking")]
        [FirestoreProperty] public Dictionary<string, string> ModelTracking { get; set; }

        [JsonProperty("objects")]
        [FirestoreProperty] public Dictionary<string, ObjectData> Objects { get; set; }
    }

    [FirestoreData]
    public class Scenario
    {
        [JsonProperty("model_scales")]
        [FirestoreProperty] public Dictionary<string, string> ModelScales { get; set; }

        [JsonProperty("object_instructions")]
        [FirestoreProperty] public List<ObjectInstruction> ObjectInstructions { get; set; }
    }

    [FirestoreData]
    public class ObjectInstruction
    {
        [JsonProperty("type")]
        [FirestoreProperty] public string Type { get; set; }

        [JsonProperty("name")]
        [FirestoreProperty] public string Name { get; set; }

        [JsonProperty("id")]
        [FirestoreProperty] public string Id { get; set; }
    }

    [FirestoreData]
    public class ObjectData
    {
        [JsonProperty("transform")]
        [FirestoreProperty] public TransformData Transform { get; set; }

        [JsonProperty("meshBase64")]
        [FirestoreProperty] public string MeshBase64 { get; set; }

        [JsonProperty("materialsBase64")]
        [FirestoreProperty] public string MaterialsBase64 { get; set; }

        [JsonProperty("attachedScripts")]
        [FirestoreProperty] public List<AttachedScript> AttachedScripts { get; set; }
    }

    [FirestoreData]
    public class TransformData
    {
        [JsonProperty("position")]
        [FirestoreProperty] public List<float> Position { get; set; }

        [JsonProperty("rotation")]
        [FirestoreProperty] public List<float> Rotation { get; set; }

        [JsonProperty("scale")]
        [FirestoreProperty] public List<float> Scale { get; set; }
    }

    [FirestoreData]
    public class AttachedScript
    {
        [JsonProperty("scriptName")]
        [FirestoreProperty] public string ScriptName { get; set; }

        [JsonProperty("sourceCode")]
        [FirestoreProperty] public string SourceCode { get; set; }
    }
}
