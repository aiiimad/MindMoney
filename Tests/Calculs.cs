using MindMoney;

public class Calculs
{
    [Theory]
    [InlineData(79, "Maîtrisé")]
    [InlineData(80, "Avertissement")]
    [InlineData(100, "Entièrement consommé")]
    [InlineData(101, "Dépassement")]
    public void Seuils(int montant, string attendu)
    {
        var s = new Situation();
        s.Categories.Add(new(1, "Transport", null));
        s.Depenses.Add(new(1, "Bus", montant, new(2026, 5, 1), "Espèces", null, 1));
        s.Depenses.Add(new(2, "Bus", 20, new(2025, 5, 1), "Espèces", null, 1));
        s.Depenses.Add(new(3, "Pain", 10, new(2026, 5, 1), "Espèces", null, 2));
        var suivi = s.Suivi(new(1, 5, 2026, 100, 1));
        Assert.Equal(attendu, suivi.Etat);
        Assert.Equal(100 - montant, suivi.Reste);
    }
    [Fact]
    public void RefusNegatif() => Assert.Throws<InvalidOperationException>(() => Operations.Montant(-1));
}

