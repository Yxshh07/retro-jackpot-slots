using System;
using System.Collections.Generic;
using RetroJackpotSlots.Core;
using RetroJackpotSlots.Data;
using UnityEngine;

namespace RetroJackpotSlots.Reels
{
    public class ReelColumn : MonoBehaviour
    {
        private enum ReelState
        {
            Idle,
            Accelerating,
            Spinning,
            Decelerating,
            Settling
        }

        [Header("Reel Geometry")]
        [SerializeField] private float cellHeight = 70f;
        [SerializeField] private RectTransform stripContainer;
        [SerializeField] private ReelSymbolView[] slots = new ReelSymbolView[5];

        [Header("Motion Tuning")]
        [SerializeField] private float maxSpeed = 1650f;
        [SerializeField] private float accelerationDuration = 0.14f;
        [SerializeField] private float decelerationDuration = 0.55f;
        [SerializeField] private float settleDuration = 0.16f;
        [SerializeField] private float settleOvershootPx = 9f;

        private PaytableConfig paytable;
        private IRngProvider rng;
        private ReelState state = ReelState.Idle;

        private float currentSpeed;
        private float stateTimer;
        private float offsetInCell;

        // Deceleration interpolation state
        private float decelTotalDistance;
        private float decelTraveled;
        private float activeDecelDuration;
        private readonly Queue<SymbolId> stopQueue = new Queue<SymbolId>();

        public bool IsBusy => state != ReelState.Idle;
        public SymbolId CenterSymbol => slots != null && slots.Length > 2 && slots[2] != null
            ? slots[2].CurrentSymbol
            : SymbolId.Cherry;

        public event Action OnCellStepped;
        public event Action<ReelColumn> OnReelStopped;

        public void Configure(PaytableConfig config, IRngProvider rngProvider, RectTransform container, ReelSymbolView[] slotViews)
        {
            paytable = config;
            rng = rngProvider;
            stripContainer = container;
            slots = slotViews;
            SeedInitialSymbols();
        }

        public void Initialize(PaytableConfig config, IRngProvider rngProvider)
        {
            paytable = config;
            rng = rngProvider;
            SeedInitialSymbols();
        }

        private void SeedInitialSymbols()
        {
            if (paytable == null || rng == null || slots == null)
                return;

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                    continue;

                SymbolId picked = paytable.PickWeightedSymbol(rng);
                ApplySymbolToSlot(i, picked);
            }

            offsetInCell = 0f;
            LayoutSlots();
        }

        public void StartSpin()
        {
            StopAllWinPulses();
            stopQueue.Clear();
            currentSpeed = 0f;
            stateTimer = 0f;
            state = ReelState.Accelerating;
        }

        public void StopAt(SymbolId targetCenter, int extraFillerCells)
        {
            if (paytable == null || rng == null)
                return;

            // Pick decorative neighbor symbols for top and bottom rows while keeping center exact.
            SymbolId topNeighbor = paytable.PickWeightedSymbol(rng);
            SymbolId bottomNeighbor = paytable.PickWeightedSymbol(rng);
            SymbolId topBuffer = paytable.PickWeightedSymbol(rng);

            stopQueue.Clear();
            int fillerCount = Mathf.Max(2, extraFillerCells);
            for (int i = 0; i < fillerCount; i++)
                stopQueue.Enqueue(paytable.PickWeightedSymbol(rng));

            // Enqueued in arrival order into slot[0] so after all shifts:
            // slot[1]=topNeighbor, slot[2]=targetCenter, slot[3]=bottomNeighbor.
            stopQueue.Enqueue(bottomNeighbor);
            stopQueue.Enqueue(targetCenter);
            stopQueue.Enqueue(topNeighbor);
            stopQueue.Enqueue(topBuffer);

            int totalShifts = stopQueue.Count;
            decelTotalDistance = totalShifts * cellHeight - offsetInCell;
            decelTraveled = 0f;
            activeDecelDuration = Mathf.Max(0.32f, decelerationDuration + extraFillerCells * 0.04f);
            stateTimer = 0f;
            state = ReelState.Decelerating;
        }

        public void PlayCenterWinPulse()
        {
            if (slots != null && slots.Length > 2 && slots[2] != null)
                slots[2].PlayWinPulse();
        }

        public void StopAllWinPulses()
        {
            if (slots == null)
                return;

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null)
                    slots[i].StopWinPulse();
            }
        }

        private void Update()
        {
            switch (state)
            {
                case ReelState.Accelerating:
                    stateTimer += Time.deltaTime;
                    float accelT = Mathf.Clamp01(stateTimer / Mathf.Max(0.01f, accelerationDuration));
                    currentSpeed = Mathf.Lerp(0f, maxSpeed, accelT * accelT);
                    AdvanceStrip(currentSpeed * Time.deltaTime, useQueue: false);
                    if (accelT >= 1f)
                        state = ReelState.Spinning;
                    break;

                case ReelState.Spinning:
                    AdvanceStrip(maxSpeed * Time.deltaTime, useQueue: false);
                    break;

                case ReelState.Decelerating:
                    stateTimer += Time.deltaTime;
                    float t = Mathf.Clamp01(stateTimer / activeDecelDuration);
                    // Cubic ease-out gives a smooth high-to-low velocity decay without crossing past target.
                    float eased = 1f - Mathf.Pow(1f - t, 3f);
                    float desiredTravel = decelTotalDistance * eased;
                    float delta = desiredTravel - decelTraveled;
                    decelTraveled = desiredTravel;
                    AdvanceStrip(delta, useQueue: true);

                    if (t >= 1f)
                    {
                        offsetInCell = 0f;
                        LayoutSlots();
                        stateTimer = 0f;
                        state = ReelState.Settling;
                    }
                    break;

                case ReelState.Settling:
                    stateTimer += Time.deltaTime;
                    float settleT = Mathf.Clamp01(stateTimer / Mathf.Max(0.01f, settleDuration));
                    // Half-sine dip downward then back to zero for a crisp mechanical stop feel.
                    float bounceY = -Mathf.Sin(settleT * Mathf.PI) * settleOvershootPx;
                    if (stripContainer != null)
                        stripContainer.anchoredPosition = new Vector2(0f, bounceY);

                    if (settleT >= 1f)
                    {
                        if (stripContainer != null)
                            stripContainer.anchoredPosition = Vector2.zero;
                        state = ReelState.Idle;
                        OnReelStopped?.Invoke(this);
                    }
                    break;
            }
        }

        private void AdvanceStrip(float deltaPx, bool useQueue)
        {
            if (deltaPx <= 0f)
                return;

            offsetInCell += deltaPx;
            while (offsetInCell >= cellHeight)
            {
                offsetInCell -= cellHeight;
                ShiftSlotsDown(useQueue);
                OnCellStepped?.Invoke();
            }

            LayoutSlots();
        }

        private void ShiftSlotsDown(bool useQueue)
        {
            if (slots == null || slots.Length == 0)
                return;

            for (int i = slots.Length - 1; i > 0; i--)
            {
                if (slots[i] != null && slots[i - 1] != null)
                    ApplySymbolToSlot(i, slots[i - 1].CurrentSymbol);
            }

            SymbolId nextSymbol;
            if (useQueue && stopQueue.Count > 0)
                nextSymbol = stopQueue.Dequeue();
            else
                nextSymbol = paytable.PickWeightedSymbol(rng);

            ApplySymbolToSlot(0, nextSymbol);
        }

        private void ApplySymbolToSlot(int index, SymbolId id)
        {
            if (slots[index] == null || paytable == null)
                return;

            SymbolConfig cfg = paytable.GetSymbol(id);
            slots[index].SetSymbol(id, cfg != null ? cfg.Sprite : null);
        }

        private void LayoutSlots()
        {
            if (slots == null)
                return;

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                    continue;

                float y = (2 - i) * cellHeight - offsetInCell;
                slots[i].SetAnchoredY(y);
            }
        }
    }
}
