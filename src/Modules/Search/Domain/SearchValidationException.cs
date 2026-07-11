namespace EDataDoc.Modules.Search.Domain;

/// <summary>
/// La requête de recherche viole une borne serveur (longueur, caractères, pagination — R-INP / US-080
/// exigence de validation). Levée par le domaine avant toute exécution ; la couche HTTP la mappe vers
/// un 400 neutre. Aucun contenu confidentiel n'est porté par le message.
/// </summary>
public sealed class SearchValidationException : Exception
{
    public SearchValidationException(string message) : base(message)
    {
    }
}
