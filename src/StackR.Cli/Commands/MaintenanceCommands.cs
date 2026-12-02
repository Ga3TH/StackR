using System.CommandLine;

namespace StackR.Cli.Commands;

/// <summary><c>cleanup</c> : désintègre StackR du système (appelé par le désinstalleur).</summary>
internal static class MaintenanceCommands
{
    public static Command Cleanup(CliContext ctx)
    {
        var command = new Command(
            "cleanup",
            "Retire StackR du système : CA locale, PATH utilisateur, démarrage avec Windows et bloc StackR du "
            + "fichier hosts (demande les droits administrateur pour le fichier hosts). N'efface ni les composants "
            + "ni les données de la racine. Utilisé automatiquement par le désinstalleur.");
        command.SetAction(CliApp.Guarded(ctx, (_, _) => CleanupAsync(ctx)));
        return command;
    }

    private static async Task<int> CleanupAsync(CliContext ctx)
    {
        var result = await ctx.Engine.CleanupSystemIntegrationAsync().ConfigureAwait(false);

        ctx.Out.WriteLine(result.CertificatesRemoved > 0
            ? $"CA locale de StackR retirée du magasin de l'utilisateur ({result.CertificatesRemoved})."
            : "CA locale : rien à retirer du magasin de l'utilisateur.");
        ctx.Out.WriteLine(result.HostsCleared
            ? "Bloc StackR du fichier hosts vidé."
            : "Fichier hosts : bloc StackR déjà absent.");
        ctx.Out.WriteLine("PATH utilisateur et démarrage avec Windows nettoyés.");
        foreach (var warning in result.Warnings)
        {
            ctx.Out.WriteLine(warning);
        }

        return ExitCodes.Ok;
    }
}
