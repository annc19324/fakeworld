using System;
using System.Collections.Generic;
using UnityEngine;

namespace FakeWorld.Data
{
    [Serializable]
    public struct Vector2Dto
    {
        public float x;
        public float y;

        public Vector2 ToVector2() => new Vector2(x, y);
    }

    [Serializable]
    public struct Vector3Dto
    {
        public float x;
        public float y;
        public float z;

        public Vector3Dto(Vector3 v)
        {
            x = v.x;
            y = v.y;
            z = v.z;
        }

        public Vector3 ToVector3() => new Vector3(x, y, z);
    }

    [Serializable]
    public class CityData
    {
        public string id;
        public string displayName;
        public string regionLabel;
        public string sceneName;
        public bool isPlayable;
        public int releasePhase;
        public Vector2Dto mapPosition;
        public string themeColorHex;
        public string description;
        public List<string> landmarks = new List<string>();
        public List<string> activities = new List<string>();
    }

    [Serializable]
    public class CityCatalog
    {
        public string schemaVersion = "1.0.0";
        public List<CityData> cities = new List<CityData>();
    }

    /// <summary>
    /// ScriptableObject representation of a FAKEWORLD city for Unity Inspector authoring.
    /// </summary>
    [CreateAssetMenu(fileName = "CityDefinition", menuName = "FAKEWORLD/World/City Definition")]
    public class CityDefinitionSO : ScriptableObject
    {
        public CityData data = new CityData();
    }
}
