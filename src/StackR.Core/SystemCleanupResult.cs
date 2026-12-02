namespace StackR.Core;

/// <summary>
/// Résultat de <see cref="StackREngine.CleanupSystemIntegrationAsync"/> : ce qui a été retiré du système
/// lors de la désinstallation, avec les éventuels problèmes non bloquants (en français).
/// </summary>
/// <param name="CertificatesRemoved">Nombre de CA locales StackR retirées du magasin racine de l'utilisateur.</param>
/// <param name="HostsCleared">Le bloc StackR du fichier hosts a été vidé.</param>
/// <param name="Warnings">Avertissements destinés à l'utilisateur (UAC refusée, droit manquant…).</param>
public sealed record SystemCleanupResult(int CertificatesRemoved, bool HostsCleared, IReadOnlyList<string> Warnings);
