using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using BetterPhonebook;
using HarmonyLib;
using State = StorePhoneClient.PhoneState;

string game = Environment.GetEnvironmentVariable("PROBABLY_STOLEN_DIR")!;
string managed = Path.Combine(game, "Probably Stolen_Data", "Managed");
string folder = Path.GetFullPath(args.FirstOrDefault() ?? Path.Combine(game, "Mods", "BetterPhonebook"));
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    string path = Path.Combine(name.Name == "BetterPhonebook" ? folder : managed, name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};
Checks.Run(folder, managed);

// Run the real phone registry, dialogue factories, save helpers and courier queue without a Unity scene.
static class Checks
{
    static readonly Harmony Hooks = new("better_phonebook.tests");
    static T Bare<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    static void Check(bool condition, string description)
    {
        if (!condition) throw new Exception(description);
        Console.WriteLine("PASS  " + description);
    }

    public static void Run(string folder, string managed)
    {
        var manifest = ModLoader.ParseManifestForTools(folder, out string issue);
        Check(manifest?.ID == "better_phonebook" && !ModGameVersion.NeedsWarning(manifest.GameVersions),
            $"Manifest on {ModGameVersion.Current} {issue}");
        var dll = Path.Combine(folder, manifest.Assemblies.Single());
        var names = System.IO.Directory.EnumerateFiles(managed, "*.dll", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension);
        var scan = ModScanner.Scan(new[] { dll }, names, folder, localFolder: true);
        Check(!scan.Refused && scan.MethodsScanned > 0 && scan.Capabilities.Count == 0 &&
            scan.Pending.Count == 0 && manifest.Capabilities.Count == 0,
            $"Scanner checked {scan.MethodsScanned} methods without flags or capabilities {scan.Error} {scan.FormatFindings()}");
        Check(Path.GetFullPath(typeof(ModEntry).Assembly.Location) == dll, "Loaded the scanned binary");
        CheckBindings();
        Hooks.CreateClassProcessor(typeof(Contacts)).Patch();
        Stub(typeof(LocHelper), "Get", nameof(Localize));
        Hooks.Patch(AccessTools.Method(typeof(Dialogue), "SetText", new[] { typeof(string), typeof(string) }),
            prefix: new HarmonyMethod(typeof(Checks), nameof(PlainText)));
        Hooks.Patch(AccessTools.Method(typeof(DirectoryMaster), "Item", new[] { typeof(string), typeof(bool) }),
            prefix: new HarmonyMethod(typeof(Checks), nameof(Item)));
        Stub(typeof(OverlayHelper), "TransformItemChoice", nameof(NoOp));
        Hooks.Patch(AccessTools.Method(typeof(UnityEngine.Debug), "Log", new[] { typeof(object) }),
            prefix: new HarmonyMethod(typeof(Checks), nameof(NoOp)));
        Hooks.Patch(AccessTools.Method(typeof(PlayerStore).Assembly.GetType("Debug"), "Log", new[] { typeof(object) }),
            prefix: new HarmonyMethod(typeof(Checks), nameof(NoOp)));
        Hooks.Patch(AccessTools.Method(typeof(UnityEngine.Debug), "LogError", new[] { typeof(object) }),
            prefix: new HarmonyMethod(typeof(Checks), nameof(Error)));
        Stub(typeof(PhoneUIManager), "OnPhoneDialogEnd", nameof(NoOp));
        // Unity's native file paths and JSON are unavailable outside the player.
        foreach (string method in new[] { "Load", "Save" })
            Hooks.Patch(AccessTools.Method(typeof(ModConfig), method), transpiler: new HarmonyMethod(typeof(Checks), nameof(SkipConfigIO)));
        AccessTools.PropertySetter(typeof(PhoneUIManager), "Instance").Invoke(null, new object[] { Bare<PhoneUIManager>() });
        var entry = new ModEntry();
        entry.Init(manifest);
        entry.OnEnable();
        Features(ModConfig.Find(manifest.ID));
        Timing();
        Registry();
        Editing();
        Supplier(8815, "RedImp", 400);
        Supplier(3319, "Chem", 400);
        Supplier(56371, "Mining", 350);
        Supplier(4615, "Pharma", 500);
        Choices();
        var store = NewStore();
        var client = store.PhoneClientDict[4615];
        client.phoneState = State.Regular;
        Contacts.Save(0, 4615, "Medicine", Batch.Small);
        entry.OnDisable();
        Sleep();
        Check(client.phoneState == State.Regular && store.futurStoreClientIdQueue.Count == 0,
            "Disabled mod stops orders and leaves the base registry intact");
        Check(!client.ShownInPhoneBook(), "Disabling restores original Quick Dial eligibility");
    }

    // Unity's native UI methods cannot be JIT-compiled outside the player.
    static void CheckBindings()
    {
        int count = 0;
        foreach (var type in typeof(ModEntry).Assembly.GetTypes())
        foreach (var patch in type.GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
        foreach (var attribute in patch.GetCustomAttributes<HarmonyPatch>())
        {
            var owner = attribute.info.declaringType;
            var target = AccessTools.DeclaredMethod(owner, attribute.info.methodName);
            if (target == null) throw new Exception("Missing method " + attribute.info.methodName);
            foreach (var p in patch.GetParameters())
            {
                var expected = p.Name switch
                {
                    "__instance" => owner,
                    "__result" => target.ReturnType,
                    string field when field.StartsWith("___") => AccessTools.Field(owner, field[3..]).FieldType,
                    _ => target.GetParameters().Single(x => x.Name == p.Name).ParameterType
                };
                if ((p.ParameterType.GetElementType() ?? p.ParameterType) != expected)
                    throw new Exception($"Binding mismatch on {target.Name} {p.Name}");
            }
            count++;
        }
        Check(count > 0, $"Resolved {count} phone patches and their parameters");
    }

    static void Stub(Type type, string method, string stub) =>
        Hooks.Patch(AccessTools.Method(type, method), prefix: new HarmonyMethod(typeof(Checks), stub));
    static bool NoOp() => false;
    static IEnumerable<CodeInstruction> SkipConfigIO(IEnumerable<CodeInstruction> instructions) =>
        new[] { new CodeInstruction(System.Reflection.Emit.OpCodes.Ret) };
    static bool Error(object message) { Console.Error.WriteLine(message); return false; }
    static bool PlainText(Dialogue __instance, string title, string text, ref Dialogue __result)
    {
        __instance.title = title;
        __instance.plainText = text;
        __result = __instance;
        return false;
    }
    static bool Item(ref GameItem __result) { __result = Bare<GameItemElement>(); return false; }
    static bool Localize(string key, object[] arguments, ref string __result)
    {
        __result = key + string.Join("/", arguments ?? Array.Empty<object>());
        return false;
    }

    static PlayerStore NewStore()
    {
        var store = Bare<PlayerStore>();
        AccessTools.Field(typeof(PlayerStore), "instance").SetValue(null, store);
        store.PhoneClientDict = StorePhoneClient.InitPhoneClientDict();
        store.storeState = PlayerStore.StoreState.MORNING;
        store.futurStoreClientIdQueue = new();
        store.futurStoreClientDayQueue = new();
        store.nightLogs = new();
        store.storeReputations = new();
        store.startingPerks = new();
        return store;
    }

    static void Sleep() => AccessTools.Method(typeof(ModHook), "FireOnGoingSleepLate").Invoke(null, null);

    // Exercise overlapping settings against the real supplier registry and overnight hook.
    static void Features(ModConfig config)
    {
        Check(config.Entries.Count == 4 && config.Sections.Single() == "Features" &&
            config.Entries.All(e => e is ConfigEntry<bool> { Value: true } && !e.RequiresRestart),
            "Four enabled feature switches in one Mods menu list");
        var store = NewStore();
        var miner = store.PhoneClientDict[56371];
        miner.phoneState = State.Regular;
        Contacts.Save(0, 56371, "Ore", Batch.Small);
        Contacts.Save(0, 1234, "Custom", Batch.Off);
        ModEntry.EarlyDial.Set(false);
        Check(!miner.ShownInPhoneBook() && PhoneSettings.ManualRows().Single().Number == 1234,
            "A saved alias and batch cannot bypass the first call when early dialing is off");
        miner.dialedBefore = true;
        Check(miner.ShownInPhoneBook(), "Ordinary dialed contacts remain available");
        ModEntry.EarlyDial.Set(true);
        ModEntry.FasterCalls.Set(false);
        var delay = new object[] { 1.5f };
        foreach (var method in new[] { "SkipRinging", "SkipPickup", "SkipPause" })
            AccessTools.Method(typeof(ModEntry), method).Invoke(null, delay);
        var phone = Bare<DialoguePhoneUIManager>();
        bool ended = false;
        phone.currentDialog = new Dialogue().SetEndAction(() => ended = true);
        AccessTools.Method(typeof(ModEntry), "FinishLine").Invoke(null, new object[] { phone });
        Check((float)delay[0] == 1.5f && !ended, "Normal call timing leaves end actions to the game");
        ModEntry.AutoOrders.Set(false);
        Contacts.Edit(56371, "56371", "New name", Batch.Off);
        Sleep();
        Check(store.futurStoreClientIdQueue.Count == 0 && store.nightLogs.Count == 0 &&
            Contacts.Read(56371).Order == Batch.Small, "Pausing orders preserves schedules across renames");
        Contacts.Remove(56371);
        Check(PhoneSettings.ShowGear && !miner.ShownInPhoneBook(), "Hiding a shortcut still works while orders are paused");
        ModEntry.EditContacts.Set(false);
        Check(!PhoneSettings.ShowGear && miner.ShownInPhoneBook() && !PhoneSettings.ManualRows().Any(),
            "Disabling edits and orders hides the gear and restores game contacts");
        ModEntry.EditContacts.Set(true);
        Check(!miner.ShownInPhoneBook() && PhoneSettings.ManualRows().Single().Number == 1234,
            "Re-enabling edits restores hidden and added shortcuts");
        Contacts.Save(0, 56371, "Ore", Batch.Small);
        ModEntry.EditContacts.Set(false);
        ModEntry.AutoOrders.Set(true);
        Check(PhoneSettings.ShowGear && Contacts.Visible().Single().Number == 56371 && Contacts.Label(Contacts.Read(56371)) != "Ore",
            "Orders-only gear shows suppliers without nicknames");
        Sleep();
        Check(store.futurStoreClientIdQueue.Single() == "courrierMining" && Contacts.Read(56371).Name == "Ore",
            "Orders resume independently of contact editing and faster calls");
        config.ResetToDefaults();
    }

    // Simulate the countdown values supplied by the phone without rendering its bubbles.
    static void Timing()
    {
        var delay = new object[] { 1.5f };
        AccessTools.Method(typeof(ModEntry), "SkipPickup").Invoke(null, delay);
        Check((float)delay[0] > 0 && (float)delay[0] < 1f / 240, "Pickup on next update");
        AccessTools.Method(typeof(ModEntry), "SkipRinging").Invoke(null, delay);
        Check((float)delay[0] == 0, "No ringing wait");
        var timer = new object[] { 2.25f, 0L };
        AccessTools.Method(typeof(ModEntry), "SkipRedialWait").Invoke(null, timer);
        Check((float)timer[0] < 0, "Synchronous hang-up does not redial");
        var flow = new object[] { 0.85f };
        AccessTools.Method(typeof(ModEntry), "SkipPause").Invoke(null, flow);
        Check((float)flow[0] == 0, "Choice delay removed");
        var phone = Bare<DialoguePhoneUIManager>();
        int count = 0;
        var line = new Dialogue().SetEndAction(() => count++);
        phone.currentDialog = line;
        line.choices.Add((null, new Dialogue(), () => throw new Exception("Unrequested choice")));
        AccessTools.Method(typeof(ModEntry), "FinishLine").Invoke(null, new object[] { phone });
        Check(count == 1 && phone.IsChoice(), "End action runs immediately without picking a reply");
        line.ExecuteEndAction();
        Check(count == 1, "Delayed completion does not replay the action");
    }

    static void Registry()
    {
        var store = NewStore();
        Check(!Contacts.Visible().Any(), "Locked numbers stay hidden");
        var miner = store.PhoneClientDict[56371];
        miner.phoneState = State.Introduction;
        store.PhoneClientDict[8376].phoneState = State.Regular;
        store.PhoneClientDict[777] = new StorePhoneClient { phoneState = State.Responding, displayName = "Exchange" };
        Check(miner.ShownInPhoneBook() && store.PhoneClientDict[8376].ShownInPhoneBook() &&
            store.PhoneClientDict[777].GetLocalizedDisplayName() == "Exchange" &&
            !store.PhoneClientDict[4615].ShownInPhoneBook(), "Game Quick Dial respects live unlocks and literal mod names");
        Check(Contacts.Visible().Count() == 3 && !miner.dialedBefore,
            "Joe, introductions and late mod registrations appear without faking a call");
        Contacts.Save(0, 777, "矿石", Batch.Off);
        Contacts.Save(0, 1234, "Custom", Batch.Off);
        Check(Contacts.Visible().Count() == 4 && Contacts.Read(777).Name == "矿石",
            "Rename without duplicates and add a manual number");
        Contacts.Save(777, 888, "New", Batch.Off);
        Contacts.Remove(1234);
        Check(!store.PhoneClientDict[777].ShownInPhoneBook(), "Hidden shortcuts stay out of the native book");
        Check(!Contacts.Visible().Any(c => c.Number is 777 or 1234) && Contacts.Read(888).Name == "New" &&
            store.PhoneClientDict.ContainsKey(777) && !store.PhoneClientDict.ContainsKey(888),
            "Changing and deleting shortcuts leaves mod registrations alone");
        var saved = new Dictionary<string,string>(store.modData);
        var other = NewStore();
        Check(!Contacts.Visible().Any(), "Settings isolated by run");
        other.modData = saved;
        Check(Contacts.Visible().Single().Number == 888, "Restored saved edits");
        Check(!Contacts.Parse("0", out _) && !Contacts.Parse("-1", out _) && !Contacts.Parse("abc", out _) &&
            Contacts.Parse(" 1234 ", out var number) && number == 1234, "Phone number validation");
    }

    // Exercise the editor's save path against the same registry Quick Dial reads.
    static void Editing()
    {
        var store = NewStore();
        var miner = store.PhoneClientDict[56371];
        miner.phoneState = State.Regular;
        Check(Contacts.Edit(56371, "56371", " Ore ", Batch.Small) == null &&
            Contacts.Label(Contacts.Read(56371)) == "Ore" && Contacts.Read(56371).Order == Batch.Small,
            "Editing a supplier saves its alias and chosen batch");
        Check(Contacts.Edit(0, "4567", "Custom", Batch.Off) == null &&
            PhoneSettings.ManualRows().Single().Number == 4567, "Only unregistered shortcuts need new rows");
        Check(Contacts.Edit(4567, "56371", "Collision", Batch.Off) != null &&
            Contacts.Read(56371).Order == Batch.Small && Contacts.Read(4567).Name == "Custom",
            "Duplicate number leaves both entries and schedules untouched");
        Check(Contacts.Edit(4567, "", "", Batch.Off) != null && Contacts.Read(4567).Name == "Custom",
            "Invalid number keeps original entry");
        store.PhoneClientDict[4567] = new StorePhoneClient { displayName = "Shop", phoneState = State.Regular };
        Check(!PhoneSettings.ManualRows().Any() && Contacts.Visible().Count() == 2 &&
            Contacts.Label(Contacts.Read(4567)) == "Custom", "A late registration adopts its shortcut without a second row");
        Check(Contacts.Edit(4567, "4567", "", Batch.Off) == null &&
            Contacts.Label(Contacts.Read(4567)) == "Shop", "Clearing alias restores provider name");
        Check(Contacts.Edit(56371, "9876", "Other", Batch.Small) == null &&
            Contacts.Read(9876).Order == Batch.Off && !miner.ShownInPhoneBook(),
            "Changing numbers never transfers auto-order");
        Contacts.Save(0, 56371, "", Batch.Off);
        Sleep();
        Check(miner.ShownInPhoneBook() && store.futurStoreClientIdQueue.Count == 0, "Restoring a contact leaves auto-order off");
        Contacts.Edit(56371, "56371", "", Batch.Small);
        Contacts.Edit(56371, "56371", "", Batch.Off);
        Sleep();
        Check(store.futurStoreClientIdQueue.Count == 0 && miner.ShownInPhoneBook(),
            "Turning off a repeat preserves Quick Dial");
        store = NewStore();
        Contacts.Edit(0, "123", "", Batch.Off);
        object[] shown = { false };
        AccessTools.Method(typeof(PhoneSettings), "IncludeManualBook").Invoke(null, shown);
        Check((bool)shown[0] && Contacts.Label(Contacts.Read(123)) == "123", "Manual number alone opens Quick Dial");
    }

    static void Supplier(long number, string name, int threshold)
    {
        var store = NewStore();
        var client = store.PhoneClientDict[number];
        client.phoneState = State.Introduction;
        Contacts.Save(0, number, name, Batch.Small);
        Sleep();
        Check(store.futurStoreClientIdQueue.Count == 0, name + " introduction cannot be bypassed");
        var line = client.GetCallDialog();
        while (line.nextDialogue != null) line = line.nextDialogue;
        var phone = Bare<DialoguePhoneUIManager>();
        phone.currentDialog = line;
        AccessTools.Method(typeof(ModEntry), "FinishLine").Invoke(null, new object[] { phone });
        Check(client.phoneState == State.Cooldown, name + " immediate introduction completion");
        line.ExecuteEndAction();
        Check(store.futurStoreClientIdQueue.Single() == "courrier" + name + "Free" &&
            client.phoneState == State.Cooldown, name + " first call queues one sample");
        int days = client.currentCooldown;
        for (int i = 1; i < days; i++) { StorePhoneClient.OnEndDay(); Sleep(); }
        Check(store.futurStoreClientIdQueue.Count == 1, name + " waits through cooldown");
        StorePhoneClient.OnEndDay();
        Sleep();
        Sleep();
        Check(store.futurStoreClientIdQueue.Count == 2 && store.futurStoreClientIdQueue.Last() == "courrier" + name &&
            client.stockType == 0 && client.currentCooldown == days && store.futurStoreClientDayQueue.Last() == 2 &&
            store.nightLogs.Last().Contains("Auto-ordered"), name + " one small order at expiry");
        client.phoneState = State.Regular;
        client.currentCooldown = 0;
        Contacts.Save(number, number, name, Batch.Large);
        client.amountSpent = threshold - 1;
        Sleep();
        Check(store.futurStoreClientIdQueue.Count == 2, name + " locked large batch stays unplaced");
        client.amountSpent++;
        store.startingPerks.Add(new StartingPerk { id = "supplier_connection" });
        store.storeReputations.Add(new StoreReputation
        {
            perks = new() { new StoreReputationPerk { perkId = "LLAVOIDED", isUnlocked = true } }
        });
        Sleep();
        Check(store.futurStoreClientIdQueue.Count == 2, name + " blocked calls wait");
        store.storeReputations.Clear();
        Sleep();
        Check(store.futurStoreClientIdQueue.Count == 3 && client.stockType == 1 &&
            store.futurStoreClientDayQueue.Last() == 2, name + " large batch respects the delivery perk");
        Contacts.Remove(number);
        client.phoneState = State.Regular;
        Sleep();
        Check(store.futurStoreClientIdQueue.Count == 3, name + " removing contact stops repeats");
    }

    static void Choices()
    {
        var greeting = new Dialogue();
        var menu = greeting.NextDialogue();
        bool selected = false;
        menu.choices.Add((null, new Dialogue { plainText = "Hang up" }, () => throw new Exception()));
        var order = new Dialogue { plainText = "Ore" };
        menu.choices.Add((null, order, () => selected = true));
        Orders.FindOrder(greeting, "Ore")();
        Check(selected, "Reordered choices matched by label");
        order.ForceDisable();
        Check(Orders.FindOrder(greeting, "Ore") == null, "Disabled choice respected");
        order.RemoveForceDisable();
        greeting.SetStartAction(() => { });
        Check(Orders.FindOrder(greeting, "Ore") == null, "Story actions never skipped for auto-order");
    }
}
