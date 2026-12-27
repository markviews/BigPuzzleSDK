using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BigPuzzleSDK {

// The Second Goodbye's printer. The game's own parts slide a card out and only let players take it once it is out;
// which card comes next is ours. A card that isn't printed yet simply isn't spawned (see PuzzleVanillaCopy.inPrinter).
public class PuzzleCueCardPrinter : PuzzleVanillaCopy {
    public PuzzleCueCardPrinter(IntPtr ptr) : base(ptr) { }

    // Set in the Inspector; the names must match the Unity-side fields
    private List<PuzzleVanillaItem> cards = new List<PuzzleVanillaItem>();
    private float autoPrintSeconds = 30f;   // 0 = only Print() prints the next one
    private PuzzleEvent onTake;       // passes the card's number (from 1)
    private PuzzleEvent onTakeLast;

    // The game's states of the printer (0 = card out)
    private const int Empty = 1, Printing = 2;

    private PropHome slot;
    private TrackedPeckState cycle;
    private readonly List<PuzzleVanillaItem> queue = new List<PuzzleVanillaItem>();
    private bool hadCard, firstTime;
    private int number;   // of the card in the slot
    private float nextPrint;
    private bool started;
    private float autoPrintAt = -1f;   // -1 = not waiting

    public bool HasCard => slot != null && slot.pinnedProp != null;

    // Called from SetupCopy, before anything wakes
    internal void SetupPrinter(GameObject copy) {
        Transform root = copy.transform;
        for (int i = root.childCount - 1; i >= 0; i--) {   // the game's spare cards and the switch that opens its curtain
            GameObject part = root.GetChild(i).gameObject;
            if (part.name != "CueCardPrinter" && part.name != "AnimatingParts" && part.name != "PrinterLogics") DestroyImmediate(part);
        }
        DestroyImmediate(root.Find("PrinterLogics/PrintingQueueSystem").gameObject);
        slot = copy.GetComponentInChildren(Il2CppType.Of<PropHome>(), true).Cast<PropHome>();
        Prop card = slot.GetComponentInChildren<Prop>(true);
        if (card != null) DestroyImmediate(card.gameObject);

        cycle = root.Find("PrinterLogics/PrintingCycleSystem").GetComponent<TrackedPeckState>();
        foreach (Component timer in cycle.GetComponentsInChildren(Il2CppType.Of<PeckEffectTimer>(), true)) DestroyImmediate(timer.gameObject);
        PeckContext start = cycle.currentPeckContext;
        start.state = Empty;
        cycle.currentPeckContext = start;
        cycle.peckContextForPrediction = start;

        foreach (PuzzleVanillaItem c in cards) if (c != null) c.inPrinter = true;
    }

    // Host only. Prints the next card that hasn't been printed. While a card is in the slot it waits until that is taken.
    public void Print() {
        foreach (PuzzleVanillaItem card in cards)
            if (InUse(card) && !card.Printed && !queue.Contains(card)) { Queue(card); return; }
    }

    // Host only. Prints a certain card (1 = the first in the list). One that was printed before comes back to the printer.
    public void PrintCard(int number) {
        if (number >= 1 && number <= cards.Count && cards[number - 1] != null) Queue(cards[number - 1]);
    }

    private static bool InUse(PuzzleVanillaItem card) { return card != null && card.isActiveAndEnabled; }   // a PuzzleHider can switch a card off

    private void Queue(PuzzleVanillaItem card) {
        if (PuzzleSDK.IsHost && !queue.Contains(card)) queue.Add(card);
    }

    // Called every frame by PuzzleVanillaCopy.Update
    internal void Watch() {
        if (!PuzzleSDK.IsHost || slot == null) return;
        if (!started) { started = true; Print(); }   // the first card is always waiting
        if (hadCard && !HasCard) {
            hadCard = false;
            nextPrint = Time.time + 1f;
            if (autoPrintSeconds > 0f) autoPrintAt = Time.time + autoPrintSeconds;
            onTake?.Invoke(number);
            if (firstTime && cards.TrueForAll(c => !InUse(c) || c.Printed)) onTakeLast?.Invoke();
        }
        if (autoPrintAt >= 0f && Time.time >= autoPrintAt) { autoPrintAt = -1f; if (queue.Count == 0) Print(); }
        if (HasCard || queue.Count == 0 || Time.time < nextPrint) return;
        PuzzleVanillaItem card = queue[0];
        if (card != null && card.isActiveAndEnabled && !all.Contains(card)) return;   // still loading
        queue.RemoveAt(0);
        if (card == null || !card.isActiveAndEnabled) return;
        firstTime = !card.Printed;
        if (!card.PutIn(slot)) return;
        number = cards.IndexOf(card) + 1;
        cycle.SetState(Printing);
        hadCard = true;
        autoPrintAt = -1f;
    }
}

} // namespace BigPuzzleSDK
