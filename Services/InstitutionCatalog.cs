using eGradjaninFBiH.Models;

namespace eGradjaninFBiH.Services;

public sealed record InstitutionInfo(string Slug, string Name, string Description, string Icon);

public static class InstitutionCatalog
{
    public static readonly InstitutionInfo[] All =
    [
        new("opstina", "Općina / Grad", "Matične evidencije, ovjere i opće upravne potvrde.", "⌂"),
        new("mup", "Ministarstvo unutrašnjih poslova (MUP)", "Prebivalište, lične evidencije i uvjerenja iz nadležnih evidencija.", "▣"),
        new("sud", "Sud", "Sudska uvjerenja i potvrde iz sudskih evidencija.", "⚖"),
        new("obrazovne-ustanove", "Obrazovne ustanove", "Potvrde o školovanju i zahtjevi povezani sa obrazovanjem.", "▤"),
        new("ostalo", "Drugi nadležni organi", "Usluge za koje nadležnost zavisi od vrste postupka ili mjesta.", "＋")
    ];

    public static string GetSlug(AdministrativeService service)
    {
        var text = $"{service.Category} {service.Name}".ToLowerInvariant();
        if (text.Contains("mup") || text.Contains("prebivali") || text.Contains("nekažnjavan")) return "mup";
        if (text.Contains("sud") || text.Contains("krivični postupak")) return "sud";
        if (text.Contains("obrazovn") || text.Contains("školovanj") || text.Contains("stipendij")) return "obrazovne-ustanove";
        if (text.Contains("općina") || text.Contains("opstina") || text.Contains("grad") || text.Contains("matičn") || text.Contains("ovjer") || text.Contains("službene evidencije")) return "opstina";
        return "ostalo";
    }

    public static InstitutionInfo? Find(string slug) => All.FirstOrDefault(x => x.Slug == slug);
}
