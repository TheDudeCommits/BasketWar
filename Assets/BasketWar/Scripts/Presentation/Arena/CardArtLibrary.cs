using System;
using System.Collections.Generic;
using UnityEngine;

namespace BasketWar.Presentation.Arena
{
    /// <summary>
    /// Build-time library that keeps generated card artwork out of Resources lookups by
    /// individual filename. The editor builder creates one compact, deterministic index.
    /// </summary>
    [CreateAssetMenu(
        fileName = "BasketWarCardArtLibrary",
        menuName = "BasketWar/Presentation/Card Art Library")]
    public sealed class CardArtLibrary : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public Entry(string contentId, Sprite artwork)
            {
                ContentId = contentId;
                Artwork = artwork;
            }

            [field: SerializeField] public string ContentId { get; private set; }

            [field: SerializeField] public Sprite Artwork { get; private set; }
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        private Dictionary<string, Sprite> _index;

        public IReadOnlyList<Entry> Entries
        {
            get { return entries; }
        }

        public bool TryGet(string contentId, out Sprite artwork)
        {
            EnsureIndex();
            if (string.IsNullOrEmpty(contentId))
            {
                artwork = null;
                return false;
            }

            return _index.TryGetValue(contentId, out artwork) && artwork != null;
        }

        public void ReplaceEntries(IEnumerable<Entry> replacement)
        {
            entries.Clear();
            if (replacement != null)
            {
                entries.AddRange(replacement);
            }

            entries.Sort((left, right) =>
                string.Compare(left.ContentId, right.ContentId, StringComparison.Ordinal));
            _index = null;
        }

        private void OnEnable()
        {
            _index = null;
        }

        private void OnValidate()
        {
            _index = null;
        }

        private void EnsureIndex()
        {
            if (_index != null)
            {
                return;
            }

            _index = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            for (int index = 0; index < entries.Count; index++)
            {
                Entry entry = entries[index];
                if (string.IsNullOrWhiteSpace(entry.ContentId) || entry.Artwork == null)
                {
                    continue;
                }

                _index[entry.ContentId] = entry.Artwork;
            }
        }
    }
}
