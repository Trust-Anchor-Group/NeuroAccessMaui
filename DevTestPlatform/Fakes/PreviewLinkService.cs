using NeuroAccessMaui.Links;
using NeuroAccessMaui.Models;
using NeuroAccessMaui.Services;

namespace DevTestPlatform.Fakes;

/// <summary>Stands in for the production link service in visual previews: no link is read, fetched or opened.</summary>
public sealed class PreviewLinkService : ILinkService
{
    /// <inheritdoc/>
    public string[] GetAllowedSchemes() => [];

    /// <inheritdoc/>
    public Task<PreparationResult<PreparedLink>> PrepareAsync(string Text, IReadOnlyCollection<string>? AllowedSchemes,
        CancellationToken CancellationToken) => Task.FromResult(new PreparationResult<PreparedLink>(PreparationStatus.Unavailable));

    /// <inheritdoc/>
    public Task<PreparationResult<IdentityReference>> ReadIdentityAsync(string Text, CancellationToken CancellationToken) =>
        Task.FromResult(new PreparationResult<IdentityReference>(PreparationStatus.Unavailable));

    /// <inheritdoc/>
    public PreparationResult<IdentityReference> ParseIdentity(string Text) => new PreparationResult<IdentityReference>(PreparationStatus.Unavailable);

    /// <inheritdoc/>
    public Task<PreparationResult<ContractLinkData>> ReadContractAsync(string Text, CancellationToken CancellationToken) =>
        Task.FromResult(new PreparationResult<ContractLinkData>(PreparationStatus.Unavailable));

    /// <inheritdoc/>
    public Task<PreparationResult<Invitation>> ReadInvitationAsync(string Text, CancellationToken CancellationToken) =>
        Task.FromResult(new PreparationResult<Invitation>(PreparationStatus.Unavailable));

    /// <inheritdoc/>
    public Task<bool> OpenAsync(string Text, bool ShowErrorIfUnable, IReadOnlyCollection<string>? AllowedSchemes = null,
        bool IsTrustedSource = false) => Task.FromResult(false);

    /// <inheritdoc/>
    public Task<bool> ExecuteAsync(PreparedLink Link, bool ShowErrorIfUnable = true) => Task.FromResult(false);
}
