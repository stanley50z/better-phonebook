using HarmonyLib;

namespace BetterPhonebook;

[HarmonyPatch]
public sealed class ModEntry : IMod
{
    internal static ModLog Log;
    internal static bool Enabled;

    internal static ConfigEntry<bool> EarlyDial, FasterCalls, EditContacts, AutoOrders;
    internal static bool ChangesBook => Enabled && (EarlyDial.Value || EditContacts.Value);
    private static bool Fast => Enabled && FasterCalls.Value;

    // The global order switch pauses each run's schedules without rewriting them.
    public void Init(ModManifest manifest)
    {
        Log = new ModLog(manifest);
        var config = ModHelper.GetConfig(manifest.ID);
        EarlyDial = config.Define("early_dial", true, "Features", () => "Quick Dial before the first call",
            () => "Show unlocked contacts on Quick Dial before you dial them yourself.");
        FasterCalls = config.Define("faster_calls", true, "Features", () => "Speed up calls",
            () => "Skip ringing, pickup delays and typing. Calls still wait for your choices.");
        EditContacts = config.Define("edit_contacts", true, "Features", () => "Edit contacts",
            () => "Add, rename or hide shortcuts. Turning this off sets your edits aside until you turn it back on.");
        AutoOrders = config.Define("auto_orders", true, "Features", () => "Allow auto-orders",
            () => "Repeat supplier orders and invite Odin by phone. Turning this off pauses both and keeps your choices.");
    }

    public void OnEnable()
    {
        Enabled = true;
        ModHook.OnModConfigApplied += PhoneSettings.Applied;
        ModHook.OnGameLoadedLate += Contacts.ClearLockedOrders;
        ModHook.OnGoingSleepLate += Orders.Overnight;
        Log.Log($"Enabled on {ModHelper.GetGameVersion()}");
    }

    public void OnDisable()
    {
        Enabled = false;
        ModHook.OnModConfigApplied -= PhoneSettings.Applied;
        ModHook.OnGameLoadedLate -= Contacts.ClearLockedOrders;
        ModHook.OnGoingSleepLate -= Orders.Overnight;
        PhoneSettings.Detach();
        Log.Log("Disabled");
    }

    // Keep the manual keypad's inter-digit window so longer numbers can share a prefix.
    [HarmonyPostfix, HarmonyPatch(typeof(PhoneUIManager), nameof(PhoneUIManager.StartCalling))]
    private static void SkipRinging(ref float ___callTimerRoll)
    {
        if (Fast) ___callTimerRoll = 0;
    }

    // Both countdowns must begin positive for the game's Update to consume them.
    [HarmonyPostfix, HarmonyPatch(typeof(PhoneUIManager), nameof(PhoneUIManager.StartPhoneDialogSequence))]
    private static void SkipPickup(ref float ___sequenceTimer)
    {
        if (Fast) ___sequenceTimer = 0.000001f;
    }

    // A one-line call can finish inside AutoCall. Don't dial again after its handler hangs up.
    [HarmonyPostfix, HarmonyPatch(typeof(PhoneUIManager), nameof(PhoneUIManager.AutoCall))]
    private static void SkipRedialWait(ref float ___clickTimer, long ___currentNumber)
    {
        if (Fast && ___clickTimer > 0) ___clickTimer = ___currentNumber == 0 ? -1 : 0.000001f;
    }

    // Let the phone own cancellation, choice handling and the sequence of dialogue actions.
    [HarmonyPrefix, HarmonyPatch(typeof(DialoguePhoneUIManager), "ScheduleFlow")]
    private static void SkipPause(ref float delay)
    {
        if (Fast) delay = 0;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(DialoguePhoneUIManager), nameof(DialoguePhoneUIManager.DisplayClientText))]
    private static void ShowCallerLine(DialoguePhoneUIManager __instance)
    {
        if (Fast) __instance.clientBubble.typewriter.SkipTypewriter();
    }

    [HarmonyPostfix, HarmonyPatch(typeof(DialoguePhoneUIManager), nameof(DialoguePhoneUIManager.DisplayerPlayerText))]
    private static void ShowPlayerLine(DialoguePhoneUIManager __instance)
    {
        if (Fast) __instance.playerBubble.typewriter.SkipTypewriter();
    }

    // ExecuteEndAction is idempotent. The game's delayed callback then has nothing left to do.
    [HarmonyPostfix, HarmonyPatch(typeof(DialoguePhoneUIManager), nameof(DialoguePhoneUIManager.OnCurrentTextDisplayed))]
    private static void FinishLine(DialoguePhoneUIManager __instance)
    {
        if (Fast) __instance.currentDialog?.ExecuteEndAction();
    }
}
