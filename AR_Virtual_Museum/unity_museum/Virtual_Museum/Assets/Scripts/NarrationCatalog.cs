using System;
using System.Collections.Generic;
using UnityEngine;

namespace PharaohsTouch
{
    [Serializable]
    public sealed class NarrationEntry
    {
        public string id, name, period, description, significance;
    }

    public static class NarrationCatalog
    {
        [Serializable] private sealed class Catalog { public NarrationEntry[] entries; }
        private static Dictionary<string, NarrationEntry> entries;

        public static NarrationEntry Find(string name)
        {
            if (entries == null)
            {
                entries = new Dictionary<string, NarrationEntry>(StringComparer.Ordinal);
                var asset = Resources.Load<TextAsset>("Narration/catalog");
                if (asset != null)
                {
                    var catalog = JsonUtility.FromJson<Catalog>(asset.text);
                    if (catalog?.entries != null)
                        foreach (var item in catalog.entries)
                            if (item != null && !string.IsNullOrEmpty(item.name)) entries[item.name] = item;
                }
            }
            return name != null && entries.TryGetValue(name, out var entry) ? entry : null;
        }

        public static AudioClip Clip(NarrationEntry entry) =>
            entry == null ? null : Resources.Load<AudioClip>("Narration/" + entry.id);
    }
}
