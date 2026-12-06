using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    public enum GameLanguage { English, Vietnamese }

    public static class GameLocalization
    {
        public const string PreferenceKey = "RecycleKnight.Language";

        [Serializable] private sealed class Entry
        {
            public string id, en, vi;
            public bool template;
        }

        [Serializable] private sealed class Catalog
        {
            public Entry[] entries;
        }

        private static Dictionary<string, Entry> byId, byEnglish;
        private static List<(Regex pattern, Entry entry, int count)> templates;
        private static readonly Dictionary<string, string> rendered = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Regex Slots = new Regex(@"\{(\d+)\}");
        private static GameLanguage? language;

        public static GameLanguage Language => language ??= PlayerPrefs.GetInt(PreferenceKey) == 1
            ? GameLanguage.Vietnamese : GameLanguage.English;

        public static void SetLanguage(GameLanguage next)
        {
            if (next != GameLanguage.English && next != GameLanguage.Vietnamese) return;
            if (Language == next) return;
            language = next;
            PlayerPrefs.SetInt(PreferenceKey, (int)next);
            PlayerPrefs.Save();
            rendered.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            language = null;
            byId = byEnglish = null;
            templates = null;
            rendered.Clear();
        }

        private static void Load()
        {
            if (byId != null) return;
            var asset = Resources.Load<TextAsset>("Localization/GameText");
            var catalog = asset != null ? JsonUtility.FromJson<Catalog>(asset.text) : null;
            if (catalog?.entries == null) return;

            byId = new Dictionary<string, Entry>(StringComparer.Ordinal);
            byEnglish = new Dictionary<string, Entry>(StringComparer.Ordinal);
            templates = new List<(Regex, Entry, int)>();
            foreach (var entry in catalog.entries)
            {
                byId.Add(entry.id, entry);
                if (!entry.template)
                {
                    byEnglish.Add(entry.en, entry);
                    continue;
                }
                int count = 0, start = 0;
                var pattern = new System.Text.StringBuilder("\\A");
                foreach (Match slot in Slots.Matches(entry.en))
                {
                    int index = int.Parse(slot.Groups[1].Value, CultureInfo.InvariantCulture);
                    pattern.Append(Regex.Escape(entry.en.Substring(start, slot.Index - start)));
                    pattern.Append("(?<arg").Append(index).Append(">.+?)");
                    count = Math.Max(count, index + 1);
                    start = slot.Index + slot.Length;
                }
                pattern.Append(Regex.Escape(entry.en.Substring(start))).Append("\\z");
                templates.Add((new Regex(pattern.ToString(), RegexOptions.Singleline | RegexOptions.CultureInvariant), entry, count));
            }
        }

        public static string Text(string id, string fallback)
        {
            Load();
            if (byId == null || !byId.TryGetValue(id, out var entry)) return fallback;
            return Language == GameLanguage.Vietnamese && !string.IsNullOrEmpty(entry.vi) ? entry.vi : entry.en;
        }

        // Resolve at presentation time so old saves, shared item names and queued notices
        // retain their original data when the user switches language.
        public static string Resolve(string text)
        {
            if (string.IsNullOrEmpty(text) || Language != GameLanguage.Vietnamese || !ContainsLetters(text)) return text;
            Load();
            if (byEnglish == null) return text;
            if (byEnglish.TryGetValue(text, out var entry)) return string.IsNullOrEmpty(entry.vi) ? text : entry.vi;
            if (rendered.TryGetValue(text, out var value)) return value;
            value = text;
            foreach (var rule in templates)
            {
                var match = rule.pattern.Match(text);
                if (!match.Success || string.IsNullOrEmpty(rule.entry.vi)) continue;
                var args = new object[rule.count];
                for (int index = 0; index < args.Length; index++)
                {
                    string arg = match.Groups["arg" + index].Value;
                    args[index] = arg.Length < text.Length ? Resolve(arg) : arg;
                }
                value = string.Format(CultureInfo.InvariantCulture, rule.entry.vi, args);
                break;
            }
            if (rendered.Count >= 256) rendered.Clear();
            rendered[text] = value;
            return value;
        }

        private static bool ContainsLetters(string text)
        {
            foreach (char character in text)
                if (char.IsLetter(character)) return true;
            return false;
        }

        public static void Label(Rect rect, string text, GUIStyle style) => GUI.Label(rect, Resolve(text), style);
    }
}
