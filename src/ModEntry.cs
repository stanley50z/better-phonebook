using HarmonyLib;

namespace BetterPhonebook;

[HarmonyPatch]
public sealed class ModEntry : IMod
{
    internal static ModLog Log;
    internal static bool Enabled;

    public void Init(ModManifest manifest) => Log = new ModLog(manifest);

    public void OnEnable()
    {
        Enabled = true;
        ModHook.OnGoingSleepLate += Orders.Overnight;
        Log.Log($"Enabled on {ModHelper.GetGameVersion()}");
    }

    public void OnDisable()
    {
        Enabled = false;
        ModHook.OnGoingSleepLate -= Orders.Overnight;
        PhoneSettings.Detach();
        Log.Log("Disabled");
    }

    // Keep the manual keypad's inter-digit window so longer numbers can share a prefix.
    [HarmonyPostfix, HarmonyPatch(typeof(PhoneUIManager), nameof(PhoneUIManager.StartCalling))]
    private static void SkipRinging(ref float ___callTimerRoll)
    {
        if (Enabled) ___callTimerRoll = 0;
    }

    // Both countdowns must begin positive for the game's Update to consume them.
    [HarmonyPostfix, HarmonyPatch(typeof(PhoneUIManager), nameof(PhoneUIManager.StartPhoneDialogSequence))]
    private static void SkipPickup(ref float ___sequenceTimer)
    {
        if (Enabled) ___sequenceTimer = 0.000001f;
    }

    // A one-line call can finish inside AutoCall. Don't dial again after its handler hangs up.
    [HarmonyPostfix, HarmonyPatch(typeof(PhoneUIManager), nameof(PhoneUIManager.AutoCall))]
    private static void SkipRedialWait(ref float ___clickTimer, long ___currentNumber)
    {
        if (Enabled && ___clickTimer > 0) ___clickTimer = ___currentNumber == 0 ? -1 : 0.000001f;
    }

    // Let the phone own cancellation, choice handling and the sequence of dialogue actions.
    [HarmonyPrefix, HarmonyPatch(typeof(DialoguePhoneUIManager), "ScheduleFlow")]
    private static void SkipPause(ref float delay)
    {
        if (Enabled) delay = 0;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(DialoguePhoneUIManager), nameof(DialoguePhoneUIManager.DisplayClientText))]
    private static void ShowCallerLine(DialoguePhoneUIManager __instance)
    {
        if (Enabled) __instance.clientBubble.typewriter.SkipTypewriter();
    }

    [HarmonyPostfix, HarmonyPatch(typeof(DialoguePhoneUIManager), nameof(DialoguePhoneUIManager.DisplayerPlayerText))]
    private static void ShowPlayerLine(DialoguePhoneUIManager __instance)
    {
        if (Enabled) __instance.playerBubble.typewriter.SkipTypewriter();
    }

    // ExecuteEndAction is idempotent. The game's delayed callback then has nothing left to do.
    [HarmonyPostfix, HarmonyPatch(typeof(DialoguePhoneUIManager), nameof(DialoguePhoneUIManager.OnCurrentTextDisplayed))]
    private static void FinishLine(DialoguePhoneUIManager __instance)
    {
        if (Enabled) __instance.currentDialog?.ExecuteEndAction();
    }
}
