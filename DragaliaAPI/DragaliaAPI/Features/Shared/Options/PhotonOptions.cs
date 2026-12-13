namespace DragaliaAPI.Features.Shared.Options;

public class PhotonOptions
{
    public required string ServerUrl { get; init; }

    public required string StateManagerUrl { get; init; }

    public required string Token { get; init; }

    /// <summary>
    /// Gets the URL of the beta Photon server, used by players who have opted into the beta co-op server.
    /// </summary>
    /// <remarks>Temporary; remove once the beta co-op server becomes the default.</remarks>
    public string? BetaServerUrl { get; init; }

    /// <summary>
    /// Gets the URL of the beta Photon state manager, used by players who have opted into the beta co-op server.
    /// </summary>
    /// <remarks>Temporary; remove once the beta co-op server becomes the default.</remarks>
    public string? BetaStateManagerUrl { get; init; }

    public string GetServerUrl(bool useBeta) =>
        useBeta && !string.IsNullOrEmpty(this.BetaServerUrl) ? this.BetaServerUrl : this.ServerUrl;

    public string GetStateManagerUrl(bool useBeta) =>
        useBeta && !string.IsNullOrEmpty(this.BetaStateManagerUrl)
            ? this.BetaStateManagerUrl
            : this.StateManagerUrl;
}
