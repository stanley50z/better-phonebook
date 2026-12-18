using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using State = StorePhoneClient.PhoneState;

namespace BetterPhonebook;

internal enum Repeat { Off, Auto, Small, Large, Visit }

// Keep each saved shortcut separate from the game's number-to-dialogue mapping.
internal readonly struct Contact
{
    internal readonly long Number;
    internal readonly string Name;
    internal readonly Repeat Order;
    internal readonly bool Hidden;

    internal Contact(long number, string name, Repeat order = Repeat.Off, bool hidden = false)
    {
        Number = number;
        Name = name;
        Order = order;
        Hidden = hidden;
    }
}

[HarmonyPatch]
internal static class Contacts
{
    private const string Id = "better_phonebook";

    // The phone stores a positive integer. Preserve longer registered numbers for direct dial.
    internal static bool Parse(string text, out long number) =>
        long.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out number) && number > 0;

    internal static bool Unlocked(StorePhoneClient client) =>
        client?.phoneState is State.Responding or State.Introduction or State.Regular or State.Cooldown;

    // The game asks the same question for the whole book and each individual row.
    [HarmonyPostfix, HarmonyPatch(typeof(StorePhoneClient), nameof(StorePhoneClient.ShownInPhoneBook))]
    private static void IncludeUndialed(StorePhoneClient __instance, ref bool __result)
    {
        if (!ModEntry.ChangesBook) return;
        if (ModEntry.EarlyDial.Value && Unlocked(__instance)) __result = true;
        if (!__result || !ModEntry.EditContacts.Value) return;
        foreach (var pair in PlayerStore.Instance.PhoneClientDict)
            if (ReferenceEquals(pair.Value, __instance))
            {
                __result = !Read(pair.Key).Hidden;
                return;
            }
    }

    // Some modded contacts supply a literal display name without a localization key.
    [HarmonyPrefix, HarmonyPatch(typeof(StorePhoneClient), nameof(StorePhoneClient.GetLocalizedDisplayName))]
    private static bool UseLiteralName(StorePhoneClient __instance, ref string __result)
    {
        if (!ModEntry.ChangesBook || !string.IsNullOrEmpty(__instance.locID)) return true;
        __result = __instance.displayName ?? "";
        return false;
    }

    // Keep aliases local to the book. Dialogue and the game's client registry keep their names.
    internal static string Label(Contact contact)
    {
        if (ModEntry.EditContacts.Value && !string.IsNullOrEmpty(contact.Name)) return contact.Name;
        var client = StorePhoneClient.GetPhoneClientByNumber(contact.Number);
        string name = Unlocked(client) ? client.GetLocalizedDisplayName() : null;
        return string.IsNullOrWhiteSpace(name) ? contact.Number.ToString() : name;
    }

    // Reject collisions before retiring the old shortcut or changing another supplier's schedule.
    internal static string Edit(long original, string digits, string name, Repeat order)
    {
        if (!Parse(digits, out long number)) return "Enter a positive phone number using digits only.";
        if (number != original && Visible().Any(c => c.Number == number))
            return "That number is already in Quick Dial. Edit its existing entry.";
        if (number != original)
            order = Repeat.Off;
        else if (!ModEntry.AutoOrders.Value)
            order = Read(original).Order;
        else if (!Orders.Supports(number, StorePhoneClient.GetPhoneClientByNumber(number), order))
            order = Repeat.Off;
        Save(original, number, name, order);
        return null;
    }

    // Existing fixed batches keep their codes. Only A follows future unlocks.
    internal static Contact Read(long number)
    {
        string data = ModHelper.GetModData(Id, number.ToString());
        if (string.IsNullOrEmpty(data)) return new Contact(number, "");
        var order = data[0] switch { 'A' => Repeat.Auto, 'S' => Repeat.Small, 'L' => Repeat.Large, 'V' => Repeat.Visit, _ => Repeat.Off };
        return new Contact(number, data.Substring(1), order, data[0] == '-');
    }

    // Re-adding a removed number restores the shortcut without changing its unlock state.
    internal static void Save(long original, long number, string name, Repeat order)
    {
        if (original != 0 && original != number) Remove(original);
        string mode = order switch { Repeat.Auto => "A", Repeat.Small => "S", Repeat.Large => "L", Repeat.Visit => "V", _ => "+" };
        ModHelper.SetModData(Id, number.ToString(), mode + name.Trim());
    }

    internal static void Remove(long number) => ModHelper.SetModData(Id, number.ToString(), "-");

    internal static IEnumerable<Contact> Saved()
    {
        foreach (string key in ModHelper.GetModDataKeys(Id))
            if (Parse(key, out long number))
            {
                var contact = Read(number);
                if (!contact.Hidden) yield return contact;
            }
    }

    // Older versions let players save a locked batch. Keep the alias and prevent a hidden order at unlock.
    internal static void ClearLockedOrders()
    {
        foreach (var contact in Saved())
        {
            if (contact.Order != Repeat.Large) continue;
            var client = StorePhoneClient.GetPhoneClientByNumber(contact.Number);
            if (Orders.IsSupplier(contact.Number, client) && !Orders.LargeUnlocked(client))
                Save(contact.Number, contact.Number, contact.Name, Repeat.Off);
        }
    }

    // Rebuild from the live registry on open, including numbers registered after a save loaded.
    internal static IEnumerable<Contact> Visible()
    {
        var included = new HashSet<long>();
        foreach (var pair in PlayerStore.Instance.PhoneClientDict)
        {
            if (!Unlocked(pair.Value)) continue;
            if (!ModEntry.EditContacts.Value && !Orders.IsSupplier(pair.Key, pair.Value) &&
                !Orders.IsOdin(pair.Key, pair.Value)) continue;
            var contact = Read(pair.Key);
            if (contact.Hidden) continue;
            included.Add(pair.Key);
            yield return contact;
        }
        if (!ModEntry.EditContacts.Value) yield break;
        foreach (var contact in Saved())
            if (included.Add(contact.Number)) yield return contact;
    }
}
