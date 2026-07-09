using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Tests.Tests;

/// <summary>
/// US-046 / DEC-0109 — Validateur de schéma de lien PARTAGÉ (kernel BC-08), réutilisé par BC-03 et BC-04.
/// Unité pure : liste blanche https, gating file:/UNC par la politique du composition root, rejet des
/// schémas dangereux (javascript/data/vbscript) et hors liste, bornage de longueur, stockage tel quel.
/// </summary>
public static class Us046LinkValidatorTests
{
    private static readonly ILinkSchemePolicy Prod = new FixedLinkSchemePolicy(allowLocalFileScheme: false);
    private static readonly ILinkSchemePolicy Dev = new FixedLinkSchemePolicy(allowLocalFileScheme: true);

    public static void Run(TestRunner t)
    {
        t.Section("US-046 — Validateur de schéma de lien partagé");

        // https accepté, valeur retenue TELLE QUELLE (aucune réécriture).
        {
            const string url = "https://contoso.sharepoint.com/sites/SG/x.docx?web=1#frag";
            var r = SourceFileLinkValidator.Validate(url, Prod);
            t.Check("https accepté", r.Accepted);
            t.Check("valeur stockée telle quelle (canonique)", r.Value == url);
        }

        // Vide / null → accepté sans valeur (champ optionnel).
        t.Check("null → accepté, aucune valeur", SourceFileLinkValidator.Validate(null, Prod) is { Accepted: true, Value: null });
        t.Check("vide → accepté, aucune valeur", SourceFileLinkValidator.Validate("   ", Prod) is { Accepted: true, Value: null });

        // Schémas dangereux TOUJOURS rejetés (même casse/espaces).
        foreach (var bad in new[] { "javascript:alert(1)", "JavaScript:alert(1)", "  javascript:alert(1)  ",
                                     "data:text/html,<script>", "vbscript:msgbox(1)", "http://insecure/x", "ftp://h/x" })
            t.Check($"schéma dangereux/hors-liste rejeté : {bad.Trim()}", !SourceFileLinkValidator.Validate(bad, Dev).Accepted);

        // Sans schéma explicite (chemin relatif / drive letter) → rejeté.
        t.Check("chemin relatif sans schéma rejeté", !SourceFileLinkValidator.Validate("../secret/brief.docx", Dev).Accepted);
        t.Check("drive letter (C:\\...) sans file: rejeté", !SourceFileLinkValidator.Validate(@"C:\Users\x\brief.docx", Dev).Accepted);

        // file:/UNC : gating par la politique.
        t.Check("file: refusé en Production", !SourceFileLinkValidator.Validate("file:///C:/x.docx", Prod).Accepted);
        t.Check("file: accepté en NonProduction", SourceFileLinkValidator.Validate("file:///C:/x.docx", Dev).Accepted);
        t.Check("UNC refusé en Production", !SourceFileLinkValidator.Validate(@"\\srv\part\x.docx", Prod).Accepted);
        t.Check("UNC accepté en NonProduction", SourceFileLinkValidator.Validate(@"\\srv\part\x.docx", Dev).Accepted);

        // Bornage de longueur.
        var tooLong = "https://x/" + new string('a', SourceFileLinkValidator.MaxLength);
        t.Check("longueur > MaxLength rejetée", !SourceFileLinkValidator.Validate(tooLong, Prod).Accepted);
        var justOk = "https://x/" + new string('a', SourceFileLinkValidator.MaxLength - "https://x/".Length);
        t.Check("longueur == MaxLength acceptée", SourceFileLinkValidator.Validate(justOk, Prod).Accepted);

        // Caractère de contrôle (BEL) rejeté (défense en profondeur ; l'échappement reste au sink de sortie).
        var withControl = "https://x/" + (char)7 + "evil";
        t.Check("caractère de contrôle rejeté", !SourceFileLinkValidator.Validate(withControl, Prod).Accepted);
    }
}
