using System.Collections.Generic;
using UnityEngine;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Ayar ve ilerleme verisinin yazildigi yer. Testler PlayerPrefs dosyasini
    /// kirletmesin diye arayuz uzerinden gecilir; oyunda PlayerPrefs kullanilir.
    /// </summary>
    public interface IMenuStore
    {
        bool HasKey(string key);
        int GetInt(string key, int fallback);
        void SetInt(string key, int value);
        float GetFloat(string key, float fallback);
        void SetFloat(string key, float value);
        string GetString(string key, string fallback);
        void SetString(string key, string value);
        void DeleteKey(string key);
        void Save();
    }

    public sealed class PlayerPrefsMenuStore : IMenuStore
    {
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);
        public int GetInt(string key, int fallback) => PlayerPrefs.GetInt(key, fallback);
        public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
        public float GetFloat(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);
        public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
        public string GetString(string key, string fallback) => PlayerPrefs.GetString(key, fallback);
        public void SetString(string key, string value) => PlayerPrefs.SetString(key, value);
        public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);
        public void Save() => PlayerPrefs.Save();
    }

    /// <summary>Testler icin diske dokunmayan depo.</summary>
    public sealed class MemoryMenuStore : IMenuStore
    {
        private readonly Dictionary<string, object> values = new();

        public bool HasKey(string key) => values.ContainsKey(key);

        public int GetInt(string key, int fallback) =>
            values.TryGetValue(key, out object value) && value is float number ? Mathf.RoundToInt(number) : fallback;

        public void SetInt(string key, int value) => values[key] = (float)value;

        public float GetFloat(string key, float fallback) =>
            values.TryGetValue(key, out object value) && value is float number ? number : fallback;

        public void SetFloat(string key, float value) => values[key] = value;

        public string GetString(string key, string fallback) =>
            values.TryGetValue(key, out object value) && value is string text ? text : fallback;

        public void SetString(string key, string value) => values[key] = value;

        public void DeleteKey(string key) => values.Remove(key);
        public void Save() { }
    }
}
