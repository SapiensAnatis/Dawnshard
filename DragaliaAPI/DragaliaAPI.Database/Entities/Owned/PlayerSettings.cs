namespace DragaliaAPI.Database.Entities.Owned;

/// <summary>
/// Owned entity for user settings.
/// </summary>
public class PlayerSettings
{
    /// <summary>
    /// Gets or sets a value indicating whether the player would like to receive daily material gifts.
    /// </summary>
    public bool DailyGifts { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the player would like to use the old static helper system.
    /// </summary>
    /// <remarks>
    /// The legacy system allows choosing from a static list of meta helpers, instead of a list drawn from your friends
    /// plus an assortment of random players.
    /// </remarks>
    public bool UseLegacyHelpers { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the player would like to use the beta co-op server.
    /// </summary>
    /// <remarks>
    /// Temporary setting for testing a new co-op server implementation. Changes the Photon server and state manager
    /// URLs used for this player.
    /// </remarks>
    public bool UseBetaCoOpServer { get; init; }
}
