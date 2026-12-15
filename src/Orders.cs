using System;
using State = StorePhoneClient.PhoneState;

namespace BetterPhonebook;

// Only the supplier's own order action should set the stock, cooldown and delivery date.
internal static class Orders
{
    internal static bool IsSupplier(long number, StorePhoneClient client) =>
        client?.phoneClientType == StorePhoneClient.PhoneClientType.Supplier &&
        (number, client.dialogFuncId) is
            (StorePhoneClient.RED_IMP_REP_NUMBER, "RedImp") or
            (StorePhoneClient.CHEM_NUMBER, "Chem") or
            (StorePhoneClient.MINING_NUMBER, "Mining") or
            (StorePhoneClient.PHARMA_NUMBER, "Pharma");

    // Match by the current language's order text. A mod may reorder choices or add its own.
    private static string OrderText(long number, Batch order)
    {
        var (key, small, large) = number switch
        {
            StorePhoneClient.MINING_NUMBER => ("mining", 6, 12),
            StorePhoneClient.PHARMA_NUMBER => ("pharma", 5, 9),
            StorePhoneClient.CHEM_NUMBER => ("chem", 8, 16),
            _ => ("red_imp", 8, 16)
        };
        return order == Batch.Large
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

    // Recheck availability at the time of the order, including reputation and shop visits.
    internal static bool Place(Contact contact)
    {
        var client = StorePhoneClient.GetPhoneClientByNumber(contact.Number);
        if (contact.Order == Batch.Off || !IsSupplier(contact.Number, client) ||
            client.phoneState != State.Regular || !PhoneUIManager.WillAnswerCall(contact.Number)) return false;
        var action = FindOrder(client.GetCallDialog(), OrderText(contact.Number, contact.Order));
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
            if (contact.Order == Batch.Off) continue;
            try
            {
                var client = StorePhoneClient.GetPhoneClientByNumber(contact.Number);
                if (client?.phoneState != State.Regular) continue;
                bool placed = Place(contact);
                string result = placed ? "Auto-ordered" : "Could not auto-order";
                PlayerStore.Instance.AddNightLog($"{result} ({contact.Order}): {client.displayName}",
                    placed ? "5c6f46" : "a04d33");
            }
            catch (Exception error)
            {
                ModEntry.Log.Error(error);
            }
        }
    }
}
