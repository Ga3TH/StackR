using System.Security.AccessControl;
using System.Security.Principal;

namespace StackR.Core.Paths;

// Arborescence d'installation de StackR (par défaut C:\StackR, voir design §5.1).
public sealed record StackRPaths(string Root)
{
    public string Bin => System.IO.Path.Combine(Root, "bin");

    public string Shims => System.IO.Path.Combine(Bin, "shims");

    public string Etc => System.IO.Path.Combine(Root, "etc");

    public string Data => System.IO.Path.Combine(Root, "data");

    public string MySqlData => System.IO.Path.Combine(Data, "mysql");

    public string Ssl => System.IO.Path.Combine(Data, "ssl");

    public string Secrets => System.IO.Path.Combine(Data, "secrets");

    public string Www => System.IO.Path.Combine(Root, "www");

    public string Logs => System.IO.Path.Combine(Root, "logs");

    public string Tmp => System.IO.Path.Combine(Root, "tmp");

    public string StateFile => System.IO.Path.Combine(Tmp, "state.json");

    // Dossier d'un composant installé : bin\<component>\<version>.
    public string ComponentDir(string component, string version) =>
        System.IO.Path.Combine(Bin, component, version);

    // Crée l'arborescence si elle n'existe pas encore (idempotent), puis restreint les droits
    // de la racine (voir HardenRootAcl).
    public void EnsureCreated()
    {
        Directory.CreateDirectory(Root);
        HardenRootAcl();
        foreach (var dir in new[] { Bin, Shims, Etc, MySqlData, Ssl, Secrets, Www, Logs, Tmp })
        {
            Directory.CreateDirectory(dir);
        }
    }

    // Restreint les droits de la racine : seuls l'utilisateur courant, les administrateurs et le
    // compte Système peuvent y écrire (héritage coupé). Sur un poste partagé, un autre compte
    // standard ne peut donc pas remplacer un binaire (php.exe, httpd.exe) que l'utilisateur
    // lancerait ensuite. Au mieux : un échec laisse l'installation fonctionnelle.
    internal void HardenRootAcl()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            var info = new DirectoryInfo(Root);
            var security = info.GetAccessControl();
            if (security.AreAccessRulesProtected)
            {
                return; // déjà durci lors d'un lancement précédent
            }

            using var identity = WindowsIdentity.GetCurrent();
            if (identity.User is not { } user)
            {
                return;
            }

            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            const FileSystemRights full = FileSystemRights.FullControl;
            const InheritanceFlags inherit = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;

            foreach (var id in new IdentityReference[]
            {
                user,
                new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
                new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            })
            {
                security.AddAccessRule(new FileSystemAccessRule(id, full, inherit, PropagationFlags.None, AccessControlType.Allow));
            }

            info.SetAccessControl(security);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or InvalidOperationException or PlatformNotSupportedException)
        {
            // Durcissement au mieux : l'installation reste utilisable même si l'ACL n'a pu être posée.
        }
    }
}
