using NeuroAccessMaui.Models;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.QR;

namespace DevTestPlatform.Fakes;

/// <summary>Stands in for the production QR service in visual previews: nothing is scanned, so every scan ends as cancelled,
/// and generated images are empty.</summary>
public sealed class PreviewQrService : IQrService
{
    /// <inheritdoc/>
    public Task<string?> ScanAsync(string? Title, string[] AllowedSchemes) => Task.FromResult<string?>(null);

    /// <inheritdoc/>
    public Task<T?> ScanAsync<T>(string? Title, string[] AllowedSchemes,
        Func<string, CancellationToken, Task<PreparationResult<T>>> PrepareAsync) where T : class => Task.FromResult<T?>(null);

    /// <inheritdoc/>
    public Task<IdentityReference?> ScanIdentityAsync(string Title, bool LookUpIdentity = true) => Task.FromResult<IdentityReference?>(null);

    /// <inheritdoc/>
    public Task<ContractLinkData?> ScanContractAsync(string Title) => Task.FromResult<ContractLinkData?>(null);

    /// <inheritdoc/>
    public Task<Invitation?> ScanInvitationAsync(string Title) => Task.FromResult<Invitation?>(null);

    /// <inheritdoc/>
    public Task ScanAndOpenAsync(string Title, string[]? AllowedSchemes = null) => Task.CompletedTask;

    /// <inheritdoc/>
    public byte[] GeneratePng(string Text, int Width, int Height) => [];

    /// <inheritdoc/>
    public byte[] GenerateJpg(string Text, int Width, int Height) => [];
}
