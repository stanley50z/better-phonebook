using System.Linq;
using HarmonyLib;
using UnityEngine;
using State = StorePhoneClient.PhoneState;

namespace BetterPhonebook;

// One game settings icon on the phone itself. Quick Dial keeps its existing layout and clicks.
[HarmonyPatch]
internal static class PhoneSettings
{
    private const string WindowId = "better_phonebook.contacts";
    private const string AutoHelp = "Auto books the biggest unlocked batch for each supplier.";
    private const float AutoWidth = 42;
    private static RectTransform gear;
    private static CustomUIWindow window;
    internal static bool ShowGear => ModEntry.Enabled && (ModEntry.EditContacts.Value || ModEntry.AutoOrders.Value);

    // Rebuild the gear and Quick Dial without interrupting an active phone call.
    internal static void Applied(string modId)
    {
        if (modId != ModEntry.EditContacts.Config.ModId) return;
        Detach();
        var phone = PhoneUIManager.Instance;
        if (phone == null || !phone.phonePanel.activeInHierarchy) return;
        Attach(phone);
        RefreshBook();
    }

    [HarmonyPostfix, HarmonyPatch(typeof(PhoneUIManager), nameof(PhoneUIManager.OpenUI))]
    private static void Attach(PhoneUIManager __instance)
    {
        if (!ShowGear || CustomUIManager.Instance == null) return;
        var panel = (RectTransform)__instance.phonePanel.transform;
        if (gear != null && gear.parent == panel) return;
        Detach();
        var manager = CustomUIManager.Instance;
        // BuildInto would put a layout group on the phone and move the keypad.
        var builder = new CustomUIBuilder(manager, new CustomUIWindow(), panel);
        builder.AddIconButton(manager.spriteSetting, 32, Toggle, manager.spriteSettingHL, WindowId)
            .WithTooltip(!ModEntry.EditContacts.Value ? "Manage auto-orders" :
                ModEntry.AutoOrders.Value ? "Edit contacts and auto-orders" : "Edit contacts");
        gear = builder.Last.Rect;
        gear.anchorMin = gear.anchorMax = gear.pivot = Vector2.one;
        gear.sizeDelta = new Vector2(32, 32);
        gear.anchoredPosition = new Vector2(-48, -10);
    }

    internal static void Detach()
    {
        Close();
        if (gear != null) RemoveGear();
        gear = null;
    }

    private static void RemoveGear() => Object.Destroy(gear.gameObject);

    [HarmonyPostfix, HarmonyPatch(typeof(PhoneUIManager), nameof(PhoneUIManager.CloseUI))]
    private static void Close()
    {
        window?.Close();
        window = null;
    }

    // The phone polls numpad keys separately from the game's normal text field handling.
    [HarmonyPrefix, HarmonyPatch(typeof(PhoneUIManager), "PressKeypad")]
    private static bool AllowKeypad() => window?.IsVisible != true || !StoreUIManager.IsTextFieldFocused();

    // A manual shortcut can be the only entry, including numbers handled by another mod.
    [HarmonyPostfix, HarmonyPatch(typeof(PhoneUIManager), nameof(PhoneUIManager.IsPhoneBookShown))]
    private static void IncludeManualBook(ref bool __result)
    {
        if (ModEntry.Enabled && !__result) __result = ManualRows().Any();
    }

    [HarmonyPostfix, HarmonyPatch(typeof(PhoneBookUIManager), nameof(PhoneBookUIManager.OpenUI))]
    private static void AppendManualContacts(PhoneBookUIManager __instance)
    {
        if (!ModEntry.Enabled) return;
        foreach (var contact in ManualRows())
        {
            var row = Object.Instantiate(__instance.contactElementPrefab, __instance.layoutGroup.transform);
            row.GetComponent<ContactElement>().OnInit(contact.Number);
        }
    }

    // Never re-add an undialed supplier just because it has a saved nickname or order.
    internal static System.Collections.Generic.IEnumerable<Contact> ManualRows()
    {
        if (!ModEntry.EditContacts.Value) yield break;
        foreach (var contact in Contacts.Saved())
        {
            var client = StorePhoneClient.GetPhoneClientByNumber(contact.Number);
            if (client == null || (!Contacts.Unlocked(client) && !client.ShownInPhoneBook())) yield return contact;
        }
    }

    // Only touch the caption for a renamed or otherwise unnamed number.
    [HarmonyPostfix, HarmonyPatch(typeof(ContactElement), nameof(ContactElement.OnInit))]
    private static void Caption(ContactElement __instance, long targetNumber)
    {
        if (!ModEntry.ChangesBook) return;
        var client = StorePhoneClient.GetPhoneClientByNumber(targetNumber);
        if (ModEntry.EarlyDial.Value && client?.phoneState is State.Introduction or State.Responding)
            __instance.statusTMP.text = LocHelper.GetLocalizedMechanic("mech_contact_ready");
        if (!ModEntry.EditContacts.Value) return;
        var contact = Contacts.Read(targetNumber);
        if (contact.Name.Length == 0 && Contacts.Unlocked(client) && !string.IsNullOrWhiteSpace(__instance.titleTMP.text)) return;
        __instance.titleTMP.richText = false;
        __instance.titleTMP.text = Contacts.Label(contact);
        __instance.titleTMP.enableWordWrapping = false;
        __instance.titleTMP.overflowMode = TMPro.TextOverflowModes.Masking;
    }

    private static void Toggle()
    {
        if (window?.IsVisible == true) Close();
        else ListContacts();
    }

    // Use the same paper layer as the phone so dragging, focus and Escape work like other papers.
    private static CustomUIBuilder Page(string title)
    {
        var builder = CustomUIManager.Window(WindowId, title, CustomUIManager.LAYER_PAPER)
            .SetSize(520, 460).Center().SetDraggable(true).OnClose(() => window = null);
        window = builder.Handle;
        return builder;
    }

    // Only registered suppliers and Odin have a repeat action in the list.
    internal static Repeat ListAction(long number)
    {
        if (!ModEntry.AutoOrders.Value) return Repeat.Off;
        var client = StorePhoneClient.GetPhoneClientByNumber(number);
        if (!Contacts.Unlocked(client)) return Repeat.Off;
        if (Orders.IsOdin(number, client)) return Repeat.Visit;
        return Orders.IsSupplier(number, client) ? Repeat.Auto : Repeat.Off;
    }

    // Keep the list in place while toggling. Opening the editor must read the latest schedule.
    private static void ContactRow(CustomUIBuilder b, Contact contact, Repeat action, bool showColumn)
    {
        long number = contact.Number;
        string label = Contacts.Label(contact);
        if (label != number.ToString()) label += $"   {number}";
        bool fixedBatch = action == Repeat.Auto && contact.Order is Repeat.Small or Repeat.Large;
        if (showColumn) b.BeginRow(8, TextAnchor.MiddleLeft);
        b.AddButton(fixedBatch ? $"{label}   ({contact.Order} batch)" : label, () => Editor(Contacts.Read(number)));
        var button = b.Last.SetPreferredSize(-1, 36).SetFlexible(1, 0);
        button.text.richText = false;
        if (!showColumn) return;
        if (action == Repeat.Off)
            b.AddSpace(AutoWidth);
        else
        {
            b.AddToggle("", contact.Order == action, on =>
            {
                Contacts.Save(number, number, contact.Name, on ? action : Repeat.Off);
                button.SetText(label);
            }).WithTooltip(action == Repeat.Visit ? "Invite Odin when he's available." : AutoHelp);
            b.Last.SetFixedWidth(AutoWidth).SetPreferredSize(-1, 36);
        }
        b.End();
    }

    // Keep the heading aligned with the checkboxes inside the scroll view.
    private static void ListContacts()
    {
        bool editing = ModEntry.EditContacts.Value;
        var b = Page(editing ? "Better Phonebook" : "Auto-orders");
        if (editing)
        {
            b.AddButton("Add contact", () => Editor(new Contact(0, "")));
            b.Last.SetFlexible(1, 0);
        }
        b.BeginScrollFlexible();
        var rows = Contacts.Visible().Select(c => (Contact: c, Action: ListAction(c.Number))).ToList();
        bool showColumn = rows.Any(row => row.Action != Repeat.Off);
        if (showColumn)
        {
            b.BeginRow().AddFlexibleSpace().AddLabel("Auto");
            b.Last.SetFixedWidth(AutoWidth);
            b.End();
        }
        foreach (var row in rows) ContactRow(b, row.Contact, row.Action, showColumn);
        if (!editing && rows.Count == 0)
            b.AddLabel("Unlock a supplier or Odin, or restore a removed contact.");
        if (editing) AddRestoreButtons(b);
        b.End();
        if (showColumn)
        {
            if (rows.Any(row => row.Action == Repeat.Auto)) b.AddLabel(AutoHelp);
            if (rows.Any(row => row.Action == Repeat.Visit))
                b.AddLabel("For Odin, Auto invites him when he's available.");
        }
        b.Show();
    }

    // Removed contacts can be restored without reactivating their previous orders.
    private static void AddRestoreButtons(CustomUIBuilder b)
    {
        foreach (var pair in PlayerStore.Instance.PhoneClientDict)
        {
            if (!Contacts.Unlocked(pair.Value) || !Contacts.Read(pair.Key).Hidden) continue;
            var removed = new Contact(pair.Key, "");
            b.AddButton("Restore " + Contacts.Label(removed), () =>
            {
                Contacts.Save(0, removed.Number, "", Repeat.Off);
                Refresh();
            });
            b.Last.SetFlexible(1, 0);
        }
    }

    // The supplier dropdown follows Repeat up to the largest unlocked size.
    internal static string[] BatchOptions(StorePhoneClient client) => Orders.LargeUnlocked(client)
        ? new[] { "Off", "Auto", "Small batch", "Large batch" }
        : new[] { "Off", "Auto", "Small batch" };

    private static void Editor(Contact contact)
    {
        long original = contact.Number;
        bool adding = original == 0;
        string digits = adding ? "" : original.ToString();
        var client = StorePhoneClient.GetPhoneClientByNumber(original);
        bool editing = ModEntry.EditContacts.Value;
        var b = Page(!editing ? Contacts.Label(contact) : adding ? "Add contact" : "Edit contact");
        CustomUIElement name = null, number = null;
        var selected = contact.Order;
        if (editing)
        {
            b.AddLabel("Name").AddInput(adding ? "Contact name" : Contacts.Label(contact), contact.Name);
            name = b.Last.SetFlexible(1, 0);
            name.input.richText = false;
            b.AddLabel("Phone number").AddInput("Digits only", digits);
            number = b.Last.SetFlexible(1, 0);
        }
        if (ModEntry.AutoOrders.Value && Orders.IsOdin(original, client))
        {
            b.AddToggle("Auto-call", selected == Repeat.Visit, on => selected = on ? Repeat.Visit : Repeat.Off);
            var toggle = b.Last.SetFlexible(1, 0);
            number?.OnInputChanged(value => toggle.SetInteractable(value.Trim() == digits));
            b.AddLabel("Invite Odin when he's available.");
        }
        else if (ModEntry.AutoOrders.Value && Orders.IsSupplier(original, client))
        {
            var options = BatchOptions(client);
            if ((int)selected >= options.Length) selected = Repeat.Off;
            b.AddLabel("Auto-order").AddDropdown(options, (int)selected, index => selected = (Repeat)index);
            var dropdown = b.Last.SetFlexible(1, 0);
            number?.OnInputChanged(value => dropdown.SetInteractable(value.Trim() == digits));
            b.AddLabel(AutoHelp);
            if (client.phoneState == State.Introduction)
                b.AddLabel("Call once for a free sample. Orders start after cooldown.");
        }
        b.AddWarning("");
        var feedback = b.Last.SetVisible(false);
        b.AddFlexibleSpace().BeginRow(8, TextAnchor.MiddleRight);
        if (editing && !adding)
        {
            b.AddButton("Remove", () =>
            {
                Contacts.Remove(original);
                Refresh();
            });
            b.Last.SetFixedWidth(126);
        }
        b.AddFlexibleSpace().AddButton("Cancel", ListContacts);
        b.Last.SetFixedWidth(110);
        b.AddButton("Save", () =>
        {
            string error = Contacts.Edit(original, number?.GetString() ?? digits, name?.GetString() ?? contact.Name, selected);
            if (error != null) feedback.SetText(error).SetVisible(true);
            else Refresh();
        });
        b.Last.SetFixedWidth(110);
        b.End().Show();
    }

    // Rebuild only the list, leaving the number display and any ongoing call alone.
    private static void RefreshBook()
    {
        var phone = PhoneUIManager.Instance;
        if (phone.IsPhoneBookShown()) phone.phoneBookUIManager.OpenUI();
        else phone.phoneBookUIManager.CloseUI();
    }

    // The first call switches to cooldown after hanging up. Reflect it while the phone stays open.
    [HarmonyPostfix, HarmonyPatch(typeof(StorePhoneClient), nameof(StorePhoneClient.UseService))]
    private static void RefreshCooldown()
    {
        if (ModEntry.ChangesBook && PhoneUIManager.Instance != null && PhoneUIManager.Instance.phonePanel.activeInHierarchy)
            RefreshBook();
    }

    private static void Refresh()
    {
        RefreshBook();
        ListContacts();
    }
}
