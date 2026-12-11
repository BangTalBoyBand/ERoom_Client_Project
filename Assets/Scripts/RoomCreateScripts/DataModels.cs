using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RoomCreation.Data
{
    [Serializable]
    public class Instruction_Net
    {
        public string type { get; set; }
        public string name { get; set; }
        public string id { get; set; }
    }

    [Serializable]
    public class Scenario_Net
    {
        public Dictionary<string, string> model_scales { get; set; }
        
        [JsonProperty("object_instructions")]
        public List<Instruction_Net> object_instructions { get; set; }
    }

    [Serializable]
    public class ModelTracking_Net
    {
        [JsonExtensionData]
        public Dictionary<string, JToken> urlModels { get; set; }

        [JsonProperty("failed_models")]
        public Dictionary<string, string> failed_models { get; set; }
    }

    [Serializable]
    public class RootObject_Net
    {
        public Scenario_Net scenario { get; set; }
        public ModelTracking_Net model_tracking { get; set; }
        public Dictionary<string, string> scripts { get; set; }
    }
}
