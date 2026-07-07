namespace EDataDoc.Modules.Search.Application;

/// <summary>
/// Le moteur / index de recherche est temporairement indisponible (US-080, scénario « État Erreur avec
/// retry »). La couche application NE renvoie aucun résultat partiel non filtré ; la couche HTTP mappe
/// vers un 503 et le front propose une reprise. Aucun contenu confidentiel n'est porté par le message.
/// </summary>
public sealed class SearchEngineUnavailableException : Exception
{
    public SearchEngineUnavailableException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}
