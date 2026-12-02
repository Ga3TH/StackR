using StackR.Core.Config;
using StackR.Core.Hosts;
using StackR.Core.Settings;

namespace StackR.Core.Sites;

// Génère le fichier vhost Apache d'un site (HTTP, plus HTTPS si certificat fourni).
public static class VhostBuilder
{
    public static string Build(Site site, StackRSettings s, string? certPath, string? keyPath)
    {
        ArgumentNullException.ThrowIfNull(site);
        ArgumentNullException.ThrowIfNull(s);

        if (!HostsBlock.IsValidHost(site.Name.Host))
        {
            throw new ArgumentException($"Nom d'hôte invalide « {site.Name.Host} ».", nameof(site));
        }

        if (SiteScanner.HasGlobCharacters(site.DocumentRoot))
        {
            throw new ArgumentException(
                $"Le dossier « {site.DocumentRoot} » contient un caractère générique Apache ([ ] * ?).", nameof(site));
        }

        return Render(site.Name.Host, site.DocumentRoot, s, certPath, keyPath);
    }

    /// <summary>
    /// Vhost de l'hôte par défaut (<c>localhost</c> et toute requête sans site correspondant) servant la racine
    /// <c>www</c>. Sans lui, Apache servirait <c>http://localhost</c> avec le premier site <c>.test</c> défini.
    /// Écrit dans un fichier trié en tête (ex. <c>00-localhost.conf</c>) pour être le vhost par défaut d'Apache.
    /// </summary>
    public static string BuildDefault(StackRSettings s, string wwwDocumentRoot, string? certPath, string? keyPath)
    {
        ArgumentNullException.ThrowIfNull(s);
        ArgumentException.ThrowIfNullOrEmpty(wwwDocumentRoot);
        if (SiteScanner.HasGlobCharacters(wwwDocumentRoot))
        {
            throw new ArgumentException(
                $"Le dossier « {wwwDocumentRoot} » contient un caractère générique Apache ([ ] * ?).", nameof(wwwDocumentRoot));
        }

        return Render("localhost", wwwDocumentRoot, s, certPath, keyPath);
    }

    private static string Render(string serverName, string documentRoot, StackRSettings s, string? certPath, string? keyPath)
    {
        var values = new Dictionary<string, string>
        {
            ["ServerName"] = serverName,
            ["DocumentRoot"] = TemplateRenderer.ConfPath(documentRoot),
            ["HttpPort"] = s.HttpPort.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["HttpsPort"] = s.HttpsPort.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["CertFile"] = certPath is null ? "" : TemplateRenderer.ConfPath(certPath),
            ["KeyFile"] = keyPath is null ? "" : TemplateRenderer.ConfPath(keyPath),
        };

        var conf = TemplateRenderer.Render(TemplateRenderer.LoadEmbedded("vhost.conf.tpl"), values);
        if (certPath is not null && keyPath is not null && s.HttpsEnabled)
        {
            conf = conf.TrimEnd() + Environment.NewLine + Environment.NewLine
                + TemplateRenderer.Render(TemplateRenderer.LoadEmbedded("vhost-ssl.conf.tpl"), values);
        }

        return conf;
    }
}
