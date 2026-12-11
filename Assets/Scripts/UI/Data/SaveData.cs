using System;
using System.Collections.Generic;
using UnityEngine;

namespace UI.Data
{
    [Serializable]
    public class SaveData
    {
        public string theme;
        public List<GameObjectData> objects;
    }

    [Serializable]
    public class GameObjectData
    {
        public string path;
        public SerializableVector3 position;        // 변경
        public SerializableQuaternion rotation;     // 변경
        public SerializableVector3 scale;           // 변경

        public MeshData mesh;
        public MaterialData material;
        public List<ComponentData> components;
    }

    [Serializable]
    public class MeshData
    {
        public float[] vertices, normals, uv;
        public int[] triangles;
    }

    [Serializable]
    public class MaterialData
    {
        public SerializableColor baseColor;
        public byte[] texturePng;
        public float metallic;
        public float smoothness;
    }

    [Serializable]
    public class ComponentData
    {
        public string typeName;
        public string scriptBase64;
    }
    
    [Serializable]
    public struct SerializableVector3
    {
        public float x, y, z;
        public SerializableVector3(Vector3 v) { x = v.x; y = v.y; z = v.z; }
        public Vector3 ToVector3() => new Vector3(x, y, z);
    }

    [Serializable]
    public struct SerializableQuaternion
    {
        public float x, y, z, w;
        public SerializableQuaternion(Quaternion q) { x = q.x; y = q.y; z = q.z; w = q.w; }
        public Quaternion ToQuaternion() => new Quaternion(x, y, z, w);
    }
    
    [Serializable]
    public struct SerializableColor
    {
        public float r, g, b, a;
        public SerializableColor(Color c) { r = c.r; g = c.g; b = c.b; a = c.a; }
        public Color ToColor() => new Color(r, g, b, a);
    }
}
