using MindMoney;
public partial class Parcours
{
    [Fact]
    public void Decisions()
    {
        var s = Faire(o => o.Sauver(Salaire()));
        var a = new Achat(0, "Chaussures", 600, "Facultatif", DateTime.UtcNow, null, "En réflexion", null, cat, null);
        Assert.Contains("Chaussures", s.Simuler(a, jour));
        Assert.Empty(service.Lire().Achats);
        Assert.Equal(3000, service.Lire().Disponible);
        a = Faire(o => o.Sauver(a)).Achats.Single();
        Assert.Equal("Terminé", Situation.Delai(a, a.DateAjout.AddHours(48)));
        Assert.NotEqual("Terminé", Situation.Delai(a, a.DateAjout.AddHours(47)));
        Faire(o => o.Decider(a, "Reporté"));
        s = Faire(o => o.Decider(a, "Abandonné"));
        Assert.Equal(600, s.Evite);
        Assert.Equal(3000, s.Disponible);
        Refus(o => o.ConfirmerAchat(a, jour, "Espèces"));
        var autre = Faire(o => o.Sauver(a with { IdAchat = 0 })).Achats.First();
        s = Faire(o => o.ConfirmerAchat(autre, jour, "Carte bancaire"));
        Assert.Equal(2400, s.Disponible);
        Refus(o => o.ConfirmerAchat(autre, jour, "Carte bancaire"));
        Refus(o => o.Sauver(autre, true));
        Refus(o => o.Sauver(s.Depenses.Single(), true));
        Assert.Single(service.Lire().Depenses);
    }
}
