using RestaurantHandler.Domain.Policies;
using RestaurantHandler.Models;

namespace RestaurantHandler.Tests.Policies;

public class CartPolicyTests
{
    private readonly CatalogFixture _c = new();

    private PricedCart Price(params CartLine[] lines) => CartPolicy.Price(lines, _c.Products, _c.Menus, _c.Replacements);

    private static CartLine Product(Guid id, int qty = 1, params CartModification[] mods) => new(id, null, qty, mods, []);

    private CartLine MenuLine(int qty, params CartMenuChoice[] choices) => new(null, _c.Menu.Id, qty, [], choices);

    [Fact]
    public void Produit_simple_au_prix_de_la_carte_avec_snapshots()
    {
        var cart = Price(Product(_c.Classic.Id, 2));

        Assert.True(cart.IsValid);
        Assert.Equal(1900, cart.TotalCents);
        var item = cart.Items.Single();
        Assert.Equal("Classic", item.NameSnapshot);
        Assert.Equal(950, item.UnitPriceCents);
        Assert.Equal(10m, item.VatRate);
    }

    [Theory]
    [InlineData("  Bien cuite  ", "Bien cuite")]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void La_note_de_ligne_est_recopiee_sans_changer_le_prix(string? note, string? attendue)
    {
        var cart = Price(Product(_c.Classic.Id, 2) with { Note = note });

        Assert.Equal(attendue, cart.Items.Single().Note);
        Assert.Equal(1900, cart.TotalCents);
    }

    [Fact]
    public void Remplacement_au_meme_prix_gratuit()
    {
        var cart = Price(Product(_c.Classic.Id, 2, new CartModification(ModificationType.Replace, _c.Tomate.Id, _c.Salade.Id)));

        Assert.Equal(1900, cart.TotalCents);
        Assert.Equal("Tomate → Salade", cart.Items[0].Modifications.Single().LabelSnapshot);
    }

    [Fact]
    public void Remplacement_par_plus_cher_facture_la_difference()
    {
        var cart = Price(Product(_c.Classic.Id, 2, new CartModification(ModificationType.Replace, _c.Tomate.Id, _c.Saumon.Id)));

        // (950 + (330 − 30)) × 2
        Assert.Equal(2500, cart.TotalCents);
        Assert.Equal(300, cart.Items[0].Modifications.Single().UnitPriceCents);
    }

    [Fact]
    public void Remplacement_par_moins_cher_ne_baisse_pas_le_prix()
    {
        _c.Salade.PriceCents = 10;

        var cart = Price(Product(_c.Classic.Id, 1, new CartModification(ModificationType.Replace, _c.Tomate.Id, _c.Salade.Id)));

        Assert.Equal(950, cart.TotalCents);
    }

    [Fact]
    public void Retrait_ne_baisse_jamais_le_prix()
    {
        var cart = Price(Product(_c.Classic.Id, 1, new CartModification(ModificationType.Remove, _c.Tomate.Id)));

        Assert.Equal(950, cart.TotalCents);
        Assert.Equal("Sans Tomate", cart.Items[0].Modifications.Single().LabelSnapshot);
    }

    [Theory]
    [InlineData("retrait-non-retirable")]
    [InlineData("retrait-et-remplacement")]
    [InlineData("remplacement-non-retirable")]
    [InlineData("remplacement-par-lui-meme")]
    [InlineData("remplacement-inconnu")]
    [InlineData("remplacement-non-propose")]
    [InlineData("remplacement-archive")]
    [InlineData("ajout-non-propose")]
    [InlineData("ajout-inconnu")]
    [InlineData("ajout-en-double")]
    [InlineData("ajout-en-rupture")]
    public void Personnalisation_invalide_R4_refusee(string cas)
    {
        _c.Cheddar.ArchivedAt = cas == "remplacement-archive" ? DateTimeOffset.UtcNow : null;
        _c.Saumon.IsAvailable = cas != "ajout-en-rupture";
        CartModification[] mods = cas switch
        {
            "retrait-non-retirable" => [new(ModificationType.Remove, _c.Steak.Id)],
            "retrait-et-remplacement" => [new(ModificationType.Remove, _c.Tomate.Id), new(ModificationType.Replace, _c.Tomate.Id, _c.Salade.Id)],
            "remplacement-non-retirable" => [new(ModificationType.Replace, _c.Steak.Id, _c.Saumon.Id)],
            "remplacement-par-lui-meme" => [new(ModificationType.Replace, _c.Tomate.Id, _c.Tomate.Id)],
            "remplacement-inconnu" => [new(ModificationType.Replace, _c.Tomate.Id, Guid.NewGuid())],
            "remplacement-non-propose" => [new(ModificationType.Replace, _c.Tomate.Id, _c.Pate.Id)],
            "remplacement-archive" => [new(ModificationType.Replace, _c.Tomate.Id, _c.Cheddar.Id)],
            "ajout-non-propose" => [new(ModificationType.Supplement, _c.Pate.Id)],
            "ajout-inconnu" => [new(ModificationType.Supplement, Guid.NewGuid())],
            "ajout-en-double" => [new(ModificationType.Supplement, _c.Cheddar.Id), new(ModificationType.Supplement, _c.Cheddar.Id)],
            _ => [new(ModificationType.Supplement, _c.Saumon.Id)],
        };

        var cart = Price(Product(_c.Classic.Id, 1, mods));

        Assert.False(cart.IsValid);
        Assert.Empty(cart.Items);
        Assert.Equal(0, cart.Issues.Single().LineIndex);
    }

    [Fact]
    public void Ajout_d_un_ingredient_propose_facture_son_prix()
    {
        var cart = Price(Product(_c.Classic.Id, 2, new CartModification(ModificationType.Supplement, _c.Cheddar.Id)));

        Assert.True(cart.IsValid);
        // (950 + 80) × 2
        Assert.Equal(2060, cart.TotalCents);
        var mod = cart.Items[0].Modifications.Single();
        Assert.Equal(ModificationType.Supplement, mod.Type);
        Assert.Equal("+ Cheddar", mod.LabelSnapshot);
    }

    [Fact]
    public void Un_ingredient_de_base_se_double_meme_s_il_n_est_pas_propose()
    {
        _c.Tomate.IsOfferedAsReplacement = false;

        var cart = Price(Product(_c.Classic.Id, 1, new CartModification(ModificationType.Supplement, _c.Tomate.Id)));

        Assert.True(cart.IsValid);
        Assert.Equal(980, cart.TotalCents);
        Assert.Equal("+ Tomate", cart.Items[0].Modifications.Single().LabelSnapshot);
    }

    [Fact]
    public void Echange_au_surcout_global_des_ajouts_moins_les_retraits()
    {
        var cart = Price(Product(_c.Classic.Id, 1,
            new CartModification(ModificationType.Remove, _c.Tomate.Id),
            new CartModification(ModificationType.Supplement, _c.Cheddar.Id),
            new CartModification(ModificationType.Supplement, _c.Salade.Id)));

        // 950 + max(0, 80 + 30 − 30)
        Assert.True(cart.IsValid);
        Assert.Equal(1030, cart.TotalCents);
        Assert.Equal([0, 50, 30], cart.Items[0].Modifications.Select(m => m.UnitPriceCents));
    }

    [Fact]
    public void Echange_contre_moins_cher_ne_baisse_pas_le_prix()
    {
        _c.Tomate.PriceCents = 500;

        var cart = Price(Product(_c.Classic.Id, 1,
            new CartModification(ModificationType.Remove, _c.Tomate.Id),
            new CartModification(ModificationType.Supplement, _c.Cheddar.Id)));

        Assert.Equal(950, cart.TotalCents);
    }

    [Fact]
    public void Un_retrait_impose_par_une_rupture_compte_dans_l_echange()
    {
        _c.Tomate.IsAvailable = false;

        var cart = Price(Product(_c.Classic.Id, 1,
            new CartModification(ModificationType.Remove, _c.Tomate.Id),
            new CartModification(ModificationType.Supplement, _c.Salade.Id)));

        Assert.True(cart.IsValid);
        Assert.Equal(950, cart.TotalCents);
    }

    [Fact]
    public void Un_remplacement_par_paire_ne_sert_pas_de_credit()
    {
        var cart = Price(Product(_c.Classic.Id, 1,
            new CartModification(ModificationType.Replace, _c.Tomate.Id, _c.Salade.Id),
            new CartModification(ModificationType.Supplement, _c.Cheddar.Id)));

        Assert.Equal(1030, cart.TotalCents);
    }

    [Theory]
    [InlineData(new[] { 300, 50 }, new[] { 200, 100 }, new[] { 0, 0 })]
    [InlineData(new[] { 100 }, new[] { 200, 100 }, new[] { 100, 100 })]
    [InlineData(new int[0], new[] { 80 }, new[] { 80 })]
    [InlineData(new[] { 500 }, new int[0], new int[0])]
    public void SwapPolicy_repartit_le_surcout_global(int[] retires, int[] ajoutes, int[] attendus)
    {
        Assert.Equal(attendus, SwapPolicy.Surcharges(retires, ajoutes));
    }

    [Fact]
    public void Rupture_non_retirable_survenue_apres_ajout_au_panier_refuse()
    {
        _c.Steak.IsAvailable = false;

        var cart = Price(Product(_c.Cola.Id), Product(_c.Classic.Id));

        Assert.False(cart.IsValid);
        Assert.Equal(1, cart.Issues.Single().LineIndex);
    }

    [Fact]
    public void Rupture_retirable_exige_le_retrait_ou_un_remplacement()
    {
        _c.Tomate.IsAvailable = false;

        Assert.False(Price(Product(_c.Classic.Id)).IsValid);
        Assert.True(Price(Product(_c.Classic.Id, 1, new CartModification(ModificationType.Remove, _c.Tomate.Id))).IsValid);
        Assert.True(Price(Product(_c.Classic.Id, 1, new CartModification(ModificationType.Replace, _c.Tomate.Id, _c.Salade.Id))).IsValid);
    }

    [Fact]
    public void Remplacant_en_rupture_refuse()
    {
        _c.Salade.IsAvailable = false;

        var cart = Price(Product(_c.Classic.Id, 1, new CartModification(ModificationType.Replace, _c.Tomate.Id, _c.Salade.Id)));

        Assert.Contains(cart.Issues, i => i.Message == "Classic : Salade est en rupture.");
    }

    [Fact]
    public void Menu_R5_surcout_option_et_personnalisation_du_composant()
    {
        var cart = Price(MenuLine(2,
            new CartMenuChoice(_c.PlatSlot.Id, _c.Classic.Id, [new(ModificationType.Replace, _c.Tomate.Id, _c.Cheddar.Id)]),
            new CartMenuChoice(_c.BoissonSlot.Id, _c.GrandCola.Id, [])));

        Assert.True(cart.IsValid);
        // (1290 + (80 − 30) + 100) × 2
        Assert.Equal(2880, cart.TotalCents);
        var menu = cart.Items.Single();
        Assert.Equal(2, menu.Children.Count);
        Assert.All(menu.Children, c => Assert.Equal(10m, c.VatRate));
        Assert.Equal(100, menu.Children.Single(c => c.ProductId == _c.GrandCola.Id).UnitPriceCents);
    }

    [Fact]
    public void Menu_emplacement_obligatoire_manquant_ou_trop_de_choix_refuse()
    {
        Assert.False(Price(MenuLine(1, new CartMenuChoice(_c.PlatSlot.Id, _c.Classic.Id, []))).IsValid);
        Assert.False(Price(MenuLine(1,
            new CartMenuChoice(_c.PlatSlot.Id, _c.Classic.Id, []),
            new CartMenuChoice(_c.BoissonSlot.Id, _c.Cola.Id, []),
            new CartMenuChoice(_c.BoissonSlot.Id, _c.GrandCola.Id, []))).IsValid);
    }

    [Fact]
    public void Menu_choix_hors_options_ou_indisponible_refuse()
    {
        Assert.False(Price(MenuLine(1,
            new CartMenuChoice(_c.PlatSlot.Id, _c.Cola.Id, []),
            new CartMenuChoice(_c.BoissonSlot.Id, _c.Cola.Id, []))).IsValid);

        _c.Cola.IsAvailable = false;
        Assert.False(Price(MenuLine(1,
            new CartMenuChoice(_c.PlatSlot.Id, _c.Classic.Id, []),
            new CartMenuChoice(_c.BoissonSlot.Id, _c.Cola.Id, []))).IsValid);
    }

    private CartLine MenuWithExtras(int qty, params CartOptionChoice[] extras) =>
        MenuLine(qty,
            new CartMenuChoice(_c.PlatSlot.Id, _c.Classic.Id, []),
            new CartMenuChoice(_c.BoissonSlot.Id, _c.Cola.Id, [])) with { OptionChoices = extras };

    [Fact]
    public void Menu_supplements_du_menu_factures_apres_les_produits()
    {
        var frites = _c.ChoiceOf(_c.SupplementsGroup, "Frites");
        var sauce = _c.ChoiceOf(_c.SupplementsGroup, "Sauce blanche");

        var cart = Price(MenuWithExtras(2, new CartOptionChoice(sauce.Id), new CartOptionChoice(frites.Id)));

        Assert.True(cart.IsValid);
        // (1290 + 150 + 50) × 2
        Assert.Equal(2980, cart.TotalCents);
        var menu = cart.Items.Single();
        Assert.Equal(["Suppléments : Frites", "Suppléments : Sauce blanche"], menu.Modifications.Select(m => m.LabelSnapshot));
        Assert.All(menu.Modifications, m => Assert.Equal(ModificationType.Choice, m.Type));
        Assert.Equal(2, menu.Children.Count);
    }

    [Fact]
    public void Menu_sans_supplement_reste_valide_si_le_groupe_est_facultatif() =>
        Assert.True(Price(MenuWithExtras(1)).IsValid);

    [Fact]
    public void Menu_supplement_hors_bornes_inconnu_ou_en_rupture_refuse()
    {
        var frites = _c.ChoiceOf(_c.SupplementsGroup, "Frites");
        var sauce = _c.ChoiceOf(_c.SupplementsGroup, "Sauce blanche");

        Assert.Contains(Price(MenuWithExtras(1, new CartOptionChoice(frites.Id, 2), new CartOptionChoice(sauce.Id))).Issues,
            i => i.Message == "Menu Classic : Frites ne se prend qu'une fois.");
        Assert.False(Price(MenuWithExtras(1, new CartOptionChoice(_c.ChoiceOf(_c.TailleGroup, "33 cm").Id))).IsValid);

        _c.SupplementsGroup.MaxPerChoice = 2;
        Assert.Contains(Price(MenuWithExtras(1, new CartOptionChoice(frites.Id, 2), new CartOptionChoice(sauce.Id))).Issues,
            i => i.Message == "Menu Classic : au plus 2 « Suppléments ».");

        _c.Blanche.IsAvailable = false;
        Assert.Contains(Price(MenuWithExtras(1, new CartOptionChoice(sauce.Id))).Issues,
            i => i.Message == "Menu Classic : Sauce blanche est en rupture.");
    }

    [Fact]
    public void Menu_modification_d_ingredient_sur_la_ligne_du_menu_refusee() =>
        Assert.False(Price(MenuWithExtras(1) with { Modifications = [new(ModificationType.Remove, _c.Tomate.Id)] }).IsValid);

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void Quantite_hors_bornes_refusee(int qty) => Assert.False(Price(Product(_c.Cola.Id, qty)).IsValid);

    [Fact]
    public void Panier_vide_ou_ligne_ambigue_refuse()
    {
        Assert.False(Price().IsValid);
        Assert.False(Price(new CartLine(_c.Cola.Id, _c.Menu.Id, 1, [], [])).IsValid);
    }

    [Fact]
    public void Snapshots_independants_de_la_carte_apres_validation()
    {
        var item = Price(Product(_c.Classic.Id)).Items.Single();

        _c.Classic.Name = "Classic v2";
        _c.Classic.PriceCents = 1200;

        Assert.Equal("Classic", item.NameSnapshot);
        Assert.Equal(950, OrderPricing.LineTotal(item));
    }
}
