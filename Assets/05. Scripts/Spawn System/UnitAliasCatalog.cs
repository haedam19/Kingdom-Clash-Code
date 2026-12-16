using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class UnitAliasCatalog: MonoBehaviour
{
    #region Singleton
    private static UnitAliasCatalog instance;
    public static UnitAliasCatalog Instance { get { return instance; } }

    internal static void ResetSessionState()
    {
        instance = null;
    }
    #endregion  

    [SerializeField] string unitAliasFileName = "unit_name_aliases.json"; // Resources/Json 기준 파일명
    Dictionary<string, UnitId> aliasMap;
        
    public void SpawnSysInit()
    {
        // 초기화가 타 클래스에 종속적이므로 Awake, Start가 아닌 별도 Init 함수로 초기화

        if (instance == null)
        {
            instance = this;
            LoadAliases();
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }

    }

    void LoadAliases()
    {
        string resourcePath = $"Json/{Path.ChangeExtension(unitAliasFileName, null)}";
        TextAsset jsonAsset = Resources.Load<TextAsset>(resourcePath);
        if (jsonAsset == null)
        {
            Debug.LogError($"Alias JSON not found: {resourcePath}");
            return;
        }
        ParseAliasJson(jsonAsset.text);
    }

    void ParseAliasJson(string json)
    {
        aliasMap = new Dictionary<string, UnitId>();
        var root = JObject.Parse(json);
        var map = (JObject)root["map"];
        foreach (var property in map.Properties())
        {
            string key = property.Name.Trim(); // Key: alias
            string value = property.Value.Value<string>().Trim(); // Value: Standardized unit name
            if (Enum.TryParse(value, out UnitId unitId))
            {
                if (aliasMap.ContainsKey(key))
                {
                    Debug.LogWarning($"Duplicate alias key found: {key}. Overwriting previous value.");
                }
                aliasMap[key] = unitId;
            }
            else
            {
                Debug.LogError($"Invalid unit name found: {value}.");
            }
            
        }
    }

    public bool TryGetUnitId(string alias, out UnitId unitId)
    {
        if (aliasMap == null)
        {
            Debug.LogError("Alias map not initialized. Ensure LoadAliases() is called.");
            unitId = default;
            return false;
        }
        return aliasMap.TryGetValue(alias.Trim(), out unitId);
    }
}
