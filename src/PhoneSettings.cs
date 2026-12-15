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
    private static RectTransform gear;
    private static CustomUIWindow window;

    [HarmonyPostfix, HarmonyPatch(typeof(PhoneUIManager), nameof(PhoneUIManager.OpenUI))]
    private static void Attach(PhoneUIManager __instance)
    {
        if (!ModEntry.Enabled || CustomUIManager.Instance == null) return;
        var panel = (RectTransform)__instance.phonePanel.transform;
        if (gear != null && gear.parent == panel) return;
        Detach();
        var manager = CustomUIManager.Instance;
        // BuildInto would put a layout group on the phone and move the keypad.
        var builder = new CustomUIBuilder(manager, new CustomUIWindow(), panel);
        builder.AddIconButton(manager.spriteSetting, 32, Toggle, manager.spriteSettingHL, WindowId)
            .WithTooltip("Edit contacts and auto-orders");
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
        if (ModEntry.Enabled && !__result) __result = Contacts.Saved().Any();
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

    // A manually entered number can move into the native list when its provider loads.
    internal static System.Collections.Generic.IEnumerable<Contact> ManualRows() =>
        Contacts.Saved().Where(c => StorePhoneClient.GetPhoneClientByNumber(c.Number)?.ShownInPhoneBook() != true);

    // Only touch the caption for a renamed or otherwise unnamed number.
    [HarmonyPostfix, HarmonyPatch(typeof(ContactElement), nameof(ContactElement.OnInit))]
    private static void Caption(ContactElement __instance, long targetNumber)
    {
        if (!ModEntry.Enabled) return;
        var contact = Contacts.Read(targetNumber);
        var client = StorePhoneClient.GetPhoneClientByNumber(targetNumber);
        if (client?.phoneState is State.Introduction or State.Responding)
            __instance.statusTMP.text = LocHelper.GetLocalizedMechanic("mech_contact_ready");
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

    // Keep the prefab's text layout. Ellipsis can discard the entire line on short buttons.
    private static void ListContacts()
    {
        var b = Page("Better Phonebook");
        b.AddButton("Add contact", () => Editor(new Contact(0, "")));
        b.Last.SetFlexible(1, 0);
        b.BeginScrollFlexible();
        foreach (var contact in Contacts.Visible())
        {
            string label = Contacts.Label(contact);
            if (label != contact.Number.ToString()) label += $"   {contact.Number}";
            if (contact.Order != Batch.Off) label += $"   (Auto: {contact.Order})";
            b.AddButton(label, () => Editor(contact));
            b.Last.text.richText = false;
            b.Last.SetPreferredSize(-1, 36).SetFlexible(1, 0);
        }
        foreach (var pair in PlayerStore.Instance.PhoneClientDict)
        {
            if (!Contacts.Unlocked(pair.Value) || !Contacts.Read(pair.Key).Hidden) continue;
            var removed = new Contact(pair.Key, "");
            b.AddButton("Restore " + Contacts.Label(removed), () =>
            {
                Contacts.Save(0, removed.Number, "", Batch.Off);
                Refresh();
            });
            b.Last.SetFlexible(1, 0);
        }
        b.End().Show();
    }

    private static void Editor(Contact contact)
    {
        long original = contact.Number;
        bool adding = original == 0;
        string digits = adding ? "" : original.ToString();
        var client = StorePhoneClient.GetPhoneClientByNumber(original);
        bool supplier = Orders.IsSupplier(original, client);
        var b = Page(adding ? "Add contact" : "Edit contact");
        b.AddLabel("Name").AddInput(adding ? "Contact name" : Contacts.Label(contact), contact.Name);
        var name = b.Last.SetFlexible(1, 0);
        name.input.richText = false;
        b.AddLabel("Phone number").AddInput("Digits only", digits);
        var number = b.Last.SetFlexible(1, 0);
        CustomUIElement order = null;
        if (supplier)
        {
            b.AddLabel("Auto-order").AddDropdown(new[] { "Off", "Small batch", "Large batch" }, (int)contact.Order);
            order = b.Last.SetFlexible(1, 0);
            number.OnInputChanged(value => order.SetInteractable(value.Trim() == digits));
            b.AddLabel(client.phoneState == State.Introduction
                ? "Call once for a free sample. Orders start after cooldown."
                : "Orders repeat overnight when the selected batch is available.");
        }
        b.AddWarning("");
        var feedback = b.Last.SetVisible(false);
        b.AddFlexibleSpace().BeginRow(8, TextAnchor.MiddleRight);
        if (!adding)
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
            var batch = order == null ? Batch.Off : (Batch)order.GetIndex();
            string error = Contacts.Edit(original, number.GetString(), name.GetString(), batch);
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
        if (ModEntry.Enabled && PhoneUIManager.Instance != null && PhoneUIManager.Instance.phonePanel.activeInHierarchy)
            RefreshBook();
    }

    private static void Refresh()
    {
        RefreshBook();
        ListContacts();
    }
}
