using System;
using State = StorePhoneClient.PhoneState;

namespace BetterPhonebook;

// Let each contact's own dialogue set stock, cooldowns and arrival dates.
internal static class Orders
{
    internal static bool IsOdin(long number, StorePhoneClient client) =>
        number == StorePhoneClient.REV_MERCHANT_NUMBER && client?.dialogFuncId == "RevMerchant";

    internal static bool IsSupplier(long number, StorePhoneClient client) =>
        client?.phoneClientType == StorePhoneClient.PhoneClientType.Supplier &&
        (number, client.dialogFuncId) is
            (StorePhoneClient.RED_IMP_REP_NUMBER, "RedImp") or
            (StorePhoneClient.CHEM_NUMBER, "Chem") or
            (StorePhoneClient.MINING_NUMBER, "Mining") or
            (StorePhoneClient.PHARMA_NUMBER, "Pharma");

    // Match PhoneDialogList's spending checks even during cooldown, when the call has no menu.
    internal static bool LargeUnlocked(StorePhoneClient client) => client?.dialogFuncId switch
    {
        "Mining" => client.amountSpent >= 350,
        "RedImp" or "Chem" => client.amountSpent >= 400,
        "Pharma" => client.amountSpent >= 500,
        _ => false
    };

    // Validate both edited and saved schedules against the current phone registry.
    internal static bool Supports(long number, StorePhoneClient client, Repeat order) => order switch
    {
        Repeat.Visit => IsOdin(number, client),
        Repeat.Auto or Repeat.Small => IsSupplier(number, client),
        Repeat.Large => IsSupplier(number, client) && LargeUnlocked(client),
        _ => false
    };

    // Match by the current language's order text. A mod may reorder choices or add its own.
    private static string OrderText(long number, Repeat order)
    {
        if (order == Repeat.Visit) return LocHelper.GetLocalizedDialoguePhone("odin_yes");
        var (key, small, large) = number switch
        {
            StorePhoneClient.MINING_NUMBER => ("mining", 6, 12),
            StorePhoneClient.PHARMA_NUMBER => ("pharma", 5, 9),
            StorePhoneClient.CHEM_NUMBER => ("chem", 8, 16),
            _ => ("red_imp", 8, 16)
        };
        return order == Repeat.Large
            ? LocHelper.GetLocalizedDialoguePhone(key + "_order2", large, 2)
            : LocHelper.GetLocalizedDialoguePhone(key + "_order1", small, 1);
    }

    // Never treat a missing large batch as the hang-up option or follow a story branch.
    internal static Action FindOrder(Dialogue line, string label)
    {
        if (string.IsNullOrEmpty(label)) return null;
        var seen = new System.Collections.Generic.HashSet<Dialogue>();
        while (line != null && seen.Add(line) && line.startAction == null && line.endAction == null)
        {
            if (line.choices.Count > 0)
            {
                for (int i = 0; i < line.choices.Count; i++)
                {
                    var choice = line.choices[i];
                    if (choice.Item2?.plainText == label && line.IsChoiceEnabledAt(i))
                        return choice.Item3;
                }
                break;
            }
            line = line.nextDialogue;
        }
        return null;
    }

    // Resolve Auto against tonight's enabled choices. Fixed orders never substitute a different size.
    private static bool Place(Contact contact, StorePhoneClient client, out Repeat order)
    {
        order = contact.Order;
        if (!PhoneUIManager.WillAnswerCall(contact.Number)) return false;
        var dialog = client.GetCallDialog();
        if (order == Repeat.Auto) order = LargeUnlocked(client) ? Repeat.Large : Repeat.Small;
        var action = FindOrder(dialog, OrderText(contact.Number, order));
        if (action == null && contact.Order == Repeat.Auto && order == Repeat.Large)
        {
            order = Repeat.Small;
            action = FindOrder(dialog, OrderText(contact.Number, order));
        }
        if (action == null) return false;
        action();
        client.dialedBefore = true;
        return client.phoneState == State.Cooldown;
    }

    // The late sleep hook runs after cooldowns tick and before the morning report is built.
    internal static void Overnight()
    {
        if (!ModEntry.AutoOrders.Value) return;
        foreach (var contact in Contacts.Saved())
        {
            if (contact.Order == Repeat.Off) continue;
            try
            {
                var client = StorePhoneClient.GetPhoneClientByNumber(contact.Number);
                if (client?.phoneState != State.Regular || !Supports(contact.Number, client, contact.Order)) continue;
                bool placed = Place(contact, client, out var order);
                string result = order == Repeat.Visit
                    ? (placed ? "Visit booked" : "Could not book visit")
                    : (placed ? "Auto-ordered" : "Could not auto-order") + $" ({order})";
                PlayerStore.Instance.AddNightLog($"{result}: {client.displayName}",
                    placed ? "5c6f46" : "a04d33");
            }
            catch (Exception error)
            {
                ModEntry.Log.Error(error);
            }
        }
    }
}
