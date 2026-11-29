using RestaurantHandler.Models;

namespace RestaurantHandler.Domain.Policies;

/// <summary>Disponibilité d'un produit : commandable ou non, et retraits imposés par une rupture.</summary>
public sealed record ProductAvailability(bool IsOrderable, IReadOnlyList<Guid> ForcedRemovalIngredientIds)
{
    public static readonly ProductAvailability Unavailable = new(false, []);
}

/// <summary>Groupe d'options tel qu'un produit le propose : bornes du produit, sinon du groupe.</summary>
public sealed record OfferedOptionGroup(OptionGroup Group, int MinChoices, int MaxChoices)
{
    public static OfferedOptionGroup From(ProductOptionGroup link)
    {
        var group = link.OptionGroup!;
        return link is { MinChoices: { } min, MaxChoices: { } max }
            ? new(group, min, max)
            : new(group, group.MinChoices, group.MaxChoices);
    }

    public static OfferedOptionGroup From(MenuOptionGroup link)
    {
        var group = link.OptionGroup!;
        return link is { MinChoices: { } min, MaxChoices: { } max }
            ? new(group, min, max)
            : new(group, group.MinChoices, group.MaxChoices);
    }

    /// <summary>Unités qu'on peut encore choisir : choix proposés × fois max par choix.</summary>
    public int OfferedUnits => Group.Choices.Count(AvailabilityPolicy.IsOptionChoiceOffered) * Group.MaxPerChoice;
}

/// <summary>
/// R6 (docs/20-regles-metier/01-regles-commande.md) sur un graphe de carte déjà chargé :
/// <c>Product.Category</c>, <c>Product.Ingredients[].Ingredient</c>,
/// <c>Product.OptionGroups[].OptionGroup.Choices[].Ingredient</c>,
/// <c>Menu.Slots[].Options[].Product</c> (et le graphe produit ci-dessus).
/// </summary>
public static class AvailabilityPolicy
{
    public static bool IsIngredientAvailable(Ingredient? ingredient) =>
        ingredient is { IsAvailable: true, ArchivedAt: null };

    /// <summary>Visible côté client : actif, non archivé, dans une catégorie active non archivée.</summary>
    public static bool IsListed(Product product) =>
        product is { IsActive: true, ArchivedAt: null }
        && product.Category is { IsActive: true, ArchivedAt: null };

    public static ProductAvailability ForProduct(Product product)
    {
        if (!IsListed(product) || !product.IsAvailable)
            return ProductAvailability.Unavailable;

        var forcedRemovals = new List<Guid>();
        foreach (var component in product.Ingredients)
        {
            if (IsIngredientAvailable(component.Ingredient))
                continue;
            if (!component.IsRemovable)
                return ProductAvailability.Unavailable;
            forcedRemovals.Add(component.IngredientId);
        }

        // Un groupe obligatoire sans assez de choix disponibles (plus de pain) rend le produit indisponible.
        if (ActiveOptionGroups(product).Any(g => g.OfferedUnits < g.MinChoices))
            return ProductAvailability.Unavailable;

        return new ProductAvailability(true, forcedRemovals);
    }

    /// <summary>Groupes non archivés proposés sur le produit, dans son ordre d'affichage.</summary>
    public static IEnumerable<OfferedOptionGroup> ActiveOptionGroups(Product product) =>
        product.OptionGroups
            .Where(l => l.OptionGroup is { ArchivedAt: null })
            .OrderBy(l => l.Position)
            .Select(OfferedOptionGroup.From);

    /// <summary>Groupes non archivés proposés sur le menu entier, dans son ordre d'affichage.</summary>
    public static IEnumerable<OfferedOptionGroup> ActiveOptionGroups(Menu menu) =>
        menu.OptionGroups
            .Where(l => l.OptionGroup is { ArchivedAt: null })
            .OrderBy(l => l.Position)
            .Select(OfferedOptionGroup.From);

    /// <summary>Non archivé et, s'il est lié à un ingrédient, celui-ci est disponible.</summary>
    public static bool IsOptionChoiceOffered(OptionChoice choice) =>
        choice.ArchivedAt is null && (choice.IngredientId is null || IsIngredientAvailable(choice.Ingredient));

    public static bool IsMenuListed(Menu menu) => menu is { IsActive: true, ArchivedAt: null };

    public static bool IsOptionOrderable(MenuSlotOption option) =>
        option.Product is not null && ForProduct(option.Product).IsOrderable;

    /// <summary>
    /// Commandable si listé, si chaque emplacement à minimum > 0 garde au moins une option
    /// commandable et si chaque groupe d'options du menu peut encore atteindre son minimum.
    /// </summary>
    public static bool IsMenuOrderable(Menu menu) =>
        IsMenuListed(menu)
        && menu.Slots
            .Where(s => s.ArchivedAt is null && s.MinChoices > 0)
            .All(s => s.Options.Any(IsOptionOrderable))
        && ActiveOptionGroups(menu).All(g => g.OfferedUnits >= g.MinChoices);
}
