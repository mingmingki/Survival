using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Survival
{
    [Serializable]
    public class SlotData
    {
        public int index;
        public string item;
        public int count;
        public int durability;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int day = 1;
        public float hour = GameConfig.StartHour;
        public float playSeconds;
        public Vector3 playerPos;
        public float playerYaw;
        public float playerPitch;
        public float health = 100f;
        public float hunger = 100f;
        public float thirst = 100f;
        public bool flashlightOn;
        public List<SlotData> slots = new List<SlotData>();
        public int selectedSlot;
        public List<string> looted = new List<string>();
        public List<string> picked = new List<string>();
        public List<string> brokenDoors = new List<string>();
        public int kills;
        public string savedAt;
    }

    /// <summary>
    /// Saves to a JSON file in the app's own storage folder (on a phone: internal storage;
    /// on a Mac: ~/Library/Application Support/...). Written to a temp file first so a crash
    /// mid-save never corrupts the old save.
    /// </summary>
    public static class SaveSystem
    {
        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        public static bool Exists => File.Exists(FilePath);

        public static void Write(SaveData data)
        {
            try
            {
                data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                string json = JsonUtility.ToJson(data);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError("[Survival] 저장 실패: " + e.Message);
            }
        }

        public static SaveData Read()
        {
            try
            {
                if (!Exists) return null;
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                if (data == null) return null;
                if (data.slots == null) data.slots = new List<SlotData>();
                if (data.looted == null) data.looted = new List<string>();
                if (data.picked == null) data.picked = new List<string>();
                if (data.brokenDoors == null) data.brokenDoors = new List<string>();
                return data;
            }
            catch (Exception e)
            {
                Debug.LogError("[Survival] 세이브 읽기 실패: " + e.Message);
                return null;
            }
        }

        public static void Delete()
        {
            try { if (Exists) File.Delete(FilePath); }
            catch (Exception e) { Debug.LogError("[Survival] 세이브 삭제 실패: " + e.Message); }
        }
    }
}
