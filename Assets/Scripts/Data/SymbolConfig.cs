using System;
using UnityEngine;

namespace RetroJackpotSlots.Data
{
    [Serializable]
    public class SymbolConfig
    {
        [SerializeField] private SymbolId id;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite sprite;
        [SerializeField, Min(1)] private int weight = 10;
        [SerializeField, Min(1)] private int threeOfAKindMultiplier = 4;

        public SymbolId Id => id;
        public string DisplayName => displayName;
        public Sprite Sprite => sprite;
        public int Weight => weight;
        public int ThreeOfAKindMultiplier => threeOfAKindMultiplier;

        public SymbolConfig(SymbolId id, string displayName, Sprite sprite, int weight, int multiplier)
        {
            this.id = id;
            this.displayName = displayName;
            this.sprite = sprite;
            this.weight = weight;
            this.threeOfAKindMultiplier = multiplier;
        }
    }
}
