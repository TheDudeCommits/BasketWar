using System;
using System.Collections.Generic;
using UnityEngine;

namespace BasketWar.Runtime.Combat
{
    [CreateAssetMenu(fileName = "FighterCatalog", menuName = "BasketWar/Combat/Fighter Catalog")]
    public sealed class FighterCatalog : ScriptableObject
    {
        [SerializeField] private List<FighterArchetypeDefinition> fighters = new List<FighterArchetypeDefinition>();

        private Dictionary<string, FighterArchetypeDefinition> _index;

        public IReadOnlyList<FighterArchetypeDefinition> Fighters
        {
            get { return fighters; }
        }

        public bool TryGet(string contentId, out FighterArchetypeDefinition definition)
        {
            EnsureIndex();
            return _index.TryGetValue(contentId, out definition);
        }

        public IReadOnlyDictionary<string, FighterArchetypeDefinition> BuildRuntimeIndex()
        {
            EnsureIndex();
            return _index;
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

            _index = new Dictionary<string, FighterArchetypeDefinition>(StringComparer.Ordinal);
            for (int index = 0; index < fighters.Count; index++)
            {
                FighterArchetypeDefinition fighter = fighters[index];
                if (fighter == null || string.IsNullOrWhiteSpace(fighter.ContentId))
                {
                    continue;
                }

                _index[fighter.ContentId] = fighter;
            }
        }
    }
}
