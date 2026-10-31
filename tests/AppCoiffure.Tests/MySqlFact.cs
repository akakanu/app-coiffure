namespace AppCoiffure.Tests;

/// <summary>Tests partageant une seule application (et une seule base) pour toute l'exécution.</summary>
[CollectionDefinition(Name)]
public class MySqlCollection : ICollectionFixture<AppFactory>
{
    public const string Name = "MySQL";
}

/// <summary>Test ignoré (et non en échec) quand aucun MySQL n'est disponible, par exemple sur un poste sans Docker.</summary>
public sealed class MySqlFactAttribute : FactAttribute
{
    public MySqlFactAttribute()
    {
        if (string.IsNullOrEmpty(AppFactory.ServerConnection))
        {
            Skip = "MYSQL_TEST_CONNECTION absent : test d'intégration ignoré (exécuté dans la CI).";
        }
    }
}

public sealed class MySqlTheoryAttribute : TheoryAttribute
{
    public MySqlTheoryAttribute()
    {
        if (string.IsNullOrEmpty(AppFactory.ServerConnection))
        {
            Skip = "MYSQL_TEST_CONNECTION absent : test d'intégration ignoré (exécuté dans la CI).";
        }
    }
}
