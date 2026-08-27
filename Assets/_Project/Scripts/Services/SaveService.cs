using System;
using System.IO;
using TapTheFrog.Data;
using UnityEngine;

namespace TapTheFrog.Services
{
    public class SaveService
    {
        const string FileName = "player_save.json";

        public PlayerSave Data { get; private set; }

        string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var json = File.ReadAllText(FilePath);
                    Data = JsonUtility.FromJson<PlayerSave>(json) ?? new PlayerSave();
                }
                else
                {
                    Data = new PlayerSave();
                    Save();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Save load failed: {e.Message}");
                Data = new PlayerSave();
            }
        }

        public void Save()
        {
            try
            {
                var json = JsonUtility.ToJson(Data, true);
                File.WriteAllText(FilePath, json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Save write failed: {e.Message}");
            }
        }
    }
}
