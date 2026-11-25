using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


public class PlayerPrefsPermanentDataAdapter: IPermanentData
{
    public void LoadSingleData(string key, out string data)
    {
        if (!PlayerPrefs.HasKey(key))
        {
            data = null;
        }

        data = PlayerPrefs.GetString(key);
    }

    public void LoadSingleData(string key, out int data)
    {
        if (!PlayerPrefs.HasKey(key))
        {
            data = 0;
        }

        data = PlayerPrefs.GetInt(key);
    }

    public void SaveSingleData(string key, string data)
    {
    }

    public void SaveStructuredData<T>(string key, T data) where T : class
    {
        if (key == null)
        {
            throw new ArgumentNullException(nameof(key));
        }

        if (data == null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        PlayerPrefs.SetString(key, JsonUtility.ToJson(data));
    }

    public bool TryLoadStructuredData<T>(string key, out T data) where T : class
    {
        if (key == null)
        {
            throw new ArgumentNullException(nameof(key));
        }

        data = null;
        if (!PlayerPrefs.HasKey(key))
        {
            return false;
        }

        try
        {
            data = JsonUtility.FromJson<T>(PlayerPrefs.GetString(key));
            return data != null;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"PlayerPrefsPermanentDataAdapter: structured data could not be read. {exception.Message}");
            return false;
        }
    }

    public bool TryLoadStructuredDataFromFile<T>(string fileName, string key, out T data) where T : class
    {
        data = null;
        throw new NotSupportedException(
            "PlayerPrefsPermanentDataAdapter cannot load structured data from a named file.");
    }

    public void SaveSingleData(string key, int data)
    {
        PlayerPrefs.SetInt(key, data);
    }

    public void LoadGroupOfData(Dictionary<string, string> data)
    {
    }

    public void LoadGroupOfData(Dictionary<string, int> data)
    {
        var listOfKeys = data.Keys.ToList();
        foreach (var key in listOfKeys)
        {
            if (!PlayerPrefs.HasKey(key))
            {
                continue;
            }
            
            data[key] = PlayerPrefs.GetInt(key);
        }
    }

    public void SaveGroupOfData(Dictionary<string, string> data)
    {
    }

    public void SaveGroupOfData(Dictionary<string, int> data)
    {
        
    }

    public void SaveAllData(Dictionary<string, string> data)
    {
    }

    public void DeleteSingleData(string key)
    {
    }

    public void DeleteGroupOfData(List<string> keys)
    {
    }

    public void DeleteAllData()
    {
        PlayerPrefs.DeleteAll();
    }
}
