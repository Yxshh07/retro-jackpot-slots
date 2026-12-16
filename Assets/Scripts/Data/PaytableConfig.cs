using System;
using System.Collections.Generic;
using RetroJackpotSlots.Core;
using UnityEngine;

namespace RetroJackpotSlots.Data
{
    [CreateAssetMenu(fileName = "PaytableConfig", menuName = "RetroJackpot/Paytable Config")]
    public class PaytableConfig : ScriptableObject
    {
        [Header("Economy Settings")]
        [SerializeField, Min(10)] private int startingCredits = 500;
        [SerializeField, Min(10)] private int refillCreditsAmount = 500;
        [SerializeField] private int[] betSteps = { 10, 25, 50, 100 };

        [Header("Symbol Table")]
        [SerializeField] private List<SymbolConfig> symbols = new List<SymbolConfig>();

        public int StartingCredits => startingCredits;
        public int RefillCreditsAmount => refillCreditsAmount;
        public IReadOnlyList<int> BetSteps => betSteps;
        public IReadOnlyList<SymbolConfig> Symbols => symbols;

        public SymbolConfig GetSymbol(SymbolId id)
        {
            for (int i = 0; i < symbols.Count; i++)
            {
                if (symbols[i].Id == id)
                    return symbols[i];
            }

            return null;
        }

        public SymbolId PickWeightedSymbol(IRngProvider rng)
        {
            if (symbols == null || symbols.Count == 0)
                throw new InvalidOperationException("PaytableConfig has no configured symbols.");

            int totalWeight = 0;
            for (int i = 0; i < symbols.Count; i++)
                totalWeight += Mathf.Max(1, symbols[i].Weight);

            // Sample uniformly in [0, totalWeight) so higher-tier symbols stay rarer.
            int roll = rng.NextInt(0, totalWeight);
            int cumulative = 0;

            for (int i = 0; i < symbols.Count; i++)
            {
                cumulative += Mathf.Max(1, symbols[i].Weight);
                if (roll < cumulative)
                    return symbols[i].Id;
            }

            return symbols[symbols.Count - 1].Id;
        }

        public void SetSymbols(List<SymbolConfig> configuredSymbols)
        {
            symbols = configuredSymbols ?? new List<SymbolConfig>();
        }
    }
}
