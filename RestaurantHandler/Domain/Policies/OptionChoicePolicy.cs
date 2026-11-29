using RestaurantHandler.Models;

namespace RestaurantHandler.Domain.Policies;

/// <summary>
/// Choix dans les groupes d'options d'un produit ou d'un menu entier (R4, R5, docs/20-regles-metier/01-regles-commande.md) :
/// chaque groupe actif reçoit entre son minimum et son maximum d'unités, chaque choix proposé au
/// plus <see cref="OptionGroup.MaxPerChoice"/> fois (double jambon = 2 unités).
/// Prix d'un groupe = Σ surcoût du choix × quantité.
/// </summary>
public static class OptionChoicePolicy
{
    /// <summary>
    /// Une modification par choix, groupes et choix dans l'ordre de la carte. Renvoie null après
    /// avoir signalé chaque écart.
    /// </summary>
    public static List<OrderItemModification>? Build(
        Product product,
        IReadOnlyCollection<CartOptionChoice> requested,
        Action<string> report
    ) => Build(product.Name, AvailabilityPolicy.ActiveOptionGroups(product), requested, report);

    /// <summary>Suppléments et options proposés sur le menu entier.</summary>
    public static List<OrderItemModification>? Build(
        Menu menu,
        IReadOnlyCollection<CartOptionChoice> requested,
        Action<string> report
    ) => Build(menu.Name, AvailabilityPolicy.ActiveOptionGroups(menu), requested, report);

    private static List<OrderItemModification>? Build(
        string ownerName,
        IEnumerable<OfferedOptionGroup> offeredGroups,
        IReadOnlyCollection<CartOptionChoice> requested,
        Action<string> report
    )
    {
        var groups = offeredGroups.ToList();
        var byId = groups
            .SelectMany(g => g.Group.Choices.Where(c => c.ArchivedAt is null))
            .ToDictionary(c => c.Id);

        var ok = true;
        if (requested.Select(c => c.ChoiceId).Distinct().Count() != requested.Count)
        {
            report($"{ownerName} : un choix ne figure qu'une fois (utilisez la quantité).");
            ok = false;
        }

        if (requested.Any(c => !byId.ContainsKey(c.ChoiceId)))
        {
            report($"{ownerName} : ce choix n'est pas proposé.");
            ok = false;
        }

        var wanted = requested
            .GroupBy(c => c.ChoiceId)
            .ToDictionary(g => g.Key, g => g.First().Quantity);
        var modifications = new List<OrderItemModification>();
        foreach (var offered in groups)
        {
            var group = offered.Group;
            var chosen = group.Choices
                .Where(c => c.ArchivedAt is null && wanted.ContainsKey(c.Id))
                .OrderBy(c => c.Position).ThenBy(c => c.Name)
                .Select(c => (Choice: c, Quantity: wanted[c.Id]))
                .ToList();

            var invalid = chosen.Where(c => c.Quantity < 1 || c.Quantity > group.MaxPerChoice).ToList();
            foreach (var (choice, _) in invalid)
                report(group.MaxPerChoice == 1
                    ? $"{ownerName} : {choice.Name} ne se prend qu'une fois."
                    : $"{ownerName} : {choice.Name} entre 1 et {group.MaxPerChoice} fois.");
            if (invalid.Count > 0)
            {
                ok = false;
                continue;
            }

            var units = chosen.Sum(c => c.Quantity);
            if (units < offered.MinChoices || units > offered.MaxChoices)
            {
                report(BoundsMessage(ownerName, offered));
                ok = false;
                continue;
            }

            foreach (var (choice, quantity) in chosen)
            {
                if (!AvailabilityPolicy.IsOptionChoiceOffered(choice))
                {
                    report($"{ownerName} : {choice.Name} est en rupture.");
                    ok = false;
                    continue;
                }

                modifications.Add(ChoiceModification(group, choice, quantity, choice.ExtraPriceCents));
            }
        }

        return ok ? modifications : null;
    }

    private static OrderItemModification ChoiceModification(OptionGroup group, OptionChoice choice, int quantity, int unitPriceCents) =>
        new()
        {
            Type = ModificationType.Choice,
            OptionChoiceId = choice.Id,
            IngredientId = choice.IngredientId,
            LabelSnapshot = $"{group.Label} : {choice.Name}",
            Quantity = quantity,
            UnitPriceCents = unitPriceCents,
        };

    private static string BoundsMessage(string ownerName, OfferedOptionGroup offered) =>
        (offered.MinChoices, offered.MaxChoices) switch
        {
            var (min, max) when min == max => $"{ownerName} : choisissez {min} « {offered.Group.Label} ».",
            (0, var max) => $"{ownerName} : au plus {max} « {offered.Group.Label} ».",
            var (min, max) => $"{ownerName} : entre {min} et {max} « {offered.Group.Label} ».",
        };
}
