using System.Diagnostics;
using DragaliaAPI.Database;
using DragaliaAPI.Database.Entities;
using DragaliaAPI.Database.Entities.Owned;
using DragaliaAPI.Features.Fort;
using DragaliaAPI.Features.Missions;
using DragaliaAPI.Features.Player;
using DragaliaAPI.Features.Present;
using DragaliaAPI.Features.Shared.Options;
using DragaliaAPI.Features.Summoning;
using DragaliaAPI.Features.Trade;
using DragaliaAPI.Features.Web.Settings;
using DragaliaAPI.Models.Generated;
using DragaliaAPI.Shared.Definitions.Enums;
using DragaliaAPI.Shared.PlayerDetails;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Riok.Mapperly.Abstractions;

namespace DragaliaAPI.Features.Login.Savefile;

internal partial class LoadService(
    ApiContext apiContext,
    IBonusService bonusService,
    IOptionsMonitor<PhotonOptions> photonOptions,
    IMissionService missionService,
    IPresentService presentService,
    ITradeService tradeService,
    IUserService userService,
    TimeProvider timeProvider,
    IPlayerIdentityService playerIdentityService,
    SummonService summonService,
    SettingsService settingsService,
    ILogger<LoadService> logger
) : ILoadService
{
    private static readonly DateTimeOffset QuestBonusStackBaseTime = new(
        2021,
        04,
        07,
        06,
        00,
        00,
        TimeSpan.Zero
    );

    public async Task<LoadIndexResponse> BuildIndexData(
        CancellationToken cancellationToken = default
    )
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        Savefile savefile = await apiContext
            .Players.Where(x => x.ViewerId == playerIdentityService.ViewerId)
            .ProjectToSavefile()
            .AsSplitQuery()
            .AsNoTracking()
            .FirstAsync(cancellationToken);

        Log.MsLoadQueryComplete(logger, stopwatch.ElapsedMilliseconds);

        PlayerSettings settings = await settingsService.GetSettings(cancellationToken);
        // TODO/NOTE: special shop purchase list is not set here. maybe change once that fully works?
        // csharpier-ignore-start
        LoadIndexResponse data =
            new()
            {
                BuildList = savefile.BuildList,
                UserData = savefile.UserData,
                CharaList = savefile.CharaList,
                DragonList = savefile.DragonList,
                DragonReliabilityList = savefile.DragonReliabilityList,
                AbilityCrestList = savefile.AbilityCrestList,
                TalismanList = savefile.TalismanList,
                WeaponBodyList = savefile.WeaponBodyList,
                PartyList = savefile.PartyList,
                QuestList = savefile.QuestList,
                QuestEventList = savefile.QuestEvents,
                QuestTreasureList = savefile.QuestTreasureList,
                QuestWallList = savefile.QuestWalls,
                MaterialList = savefile.MaterialList,
                WeaponSkinList = savefile.WeaponSkinList,
                WeaponPassiveAbilityList = savefile.WeaponPassiveAbilityList,
                PartyPowerData = savefile.PartyPower,
                EquipStampList = savefile.EquippedStampList,
                SummonTicketList = savefile.SummonTickets,

                DragonGiftList = savefile
                    .DragonGiftList.Where(x => x.DragonGiftId >= DragonGifts.FourLeafClover),
                QuestStoryList = savefile
                    .StoryStates.Where(x => x.StoryType == StoryTypes.Quest)
                    .Select(x => x.MapToQuestStoryList()),
                UnitStoryList = savefile
                    .StoryStates.Where(x => x.StoryType is StoryTypes.Chara or StoryTypes.Dragon)
                    .Select(x => x.MapToUnitStoryList()),
                CastleStoryList = savefile
                    .StoryStates.Where(x => x.StoryType == StoryTypes.Castle)
                    .Select(x => x.MapToCastleStoryList()),
                UserTreasureTradeList = savefile
                    .Trades.Where(x => x.Type == TradeType.Treasure)
                    .Select(x => x.MapToUserTreasureTradeList()),
                UserSummonList = savefile
                    .BannerData
                    .Select(x => x.MapToUserSummonList()),

                FriendNotice = new(0, 0),
                ShopNotice = new(savefile.ShopInfo?.DailySummonCount == 0),
                GuildNotice = new(0, false, false, false, false),
                StaminaMultiSystemMax = userService.StaminaMultiMax,
                StaminaMultiUserMax = 12,
                QuestBonusStackBaseTime = QuestBonusStackBaseTime,
                QuestSkipPointSystemMax = userService.QuestSkipPointMax,
                QuestSkipPointUseLimitMax = 30,
                QuestEntryConditionList = await missionService.GetEntryConditions(),
                MultiServer = new()
                {
                    Host = photonOptions.CurrentValue.GetServerUrl(settings.UseBetaCoOpServer),
                    AppId = string.Empty
                },
                ServerTime = timeProvider.GetUtcNow(),
                TreasureTradeAllList = tradeService.GetCurrentTreasureTradeList(),
                MissionNotice = await missionService.GetMissionNotice(null),
                FortBonusList = await bonusService.GetBonusList(cancellationToken),
                PresentNotice = await presentService.GetPresentNotice(),
                SummonPointList = await summonService.GetSummonPointList(),
                FunctionalMaintenanceList = [],
            };
        // csharpier-ignore-end

        Log.MsProcessingComplete(logger, stopwatch.ElapsedMilliseconds);
        return data;
    }

    public LoadIndexResponse SanitizeIndexData(LoadIndexResponse original)
    {
        AbilityCrestId maxVanilllaId = (AbilityCrestId)50000000;

        // Remove custom wyrmprints
        original.AbilityCrestList = original
            .AbilityCrestList.Where(x => x.AbilityCrestId < maxVanilllaId)
            .ToList();

        foreach (
            PartySettingList partySettingList in original.PartyList.SelectMany(x =>
                x.PartySettingList
            )
        )
        {
            if (partySettingList.EquipCrestSlotType1CrestId1 >= maxVanilllaId)
            {
                partySettingList.EquipCrestSlotType1CrestId1 = 0;
            }

            if (partySettingList.EquipCrestSlotType1CrestId2 >= maxVanilllaId)
            {
                partySettingList.EquipCrestSlotType1CrestId2 = 0;
            }

            if (partySettingList.EquipCrestSlotType1CrestId3 >= maxVanilllaId)
            {
                partySettingList.EquipCrestSlotType1CrestId3 = 0;
            }
        }

        return original;
    }

    private static partial class Log
    {
        [LoggerMessage(LogLevel.Information, "{Time} ms: Load query complete")]
        public static partial void MsLoadQueryComplete(ILogger logger, long time);

        [LoggerMessage(LogLevel.Information, "{Time} ms: Processing complete")]
        public static partial void MsProcessingComplete(ILogger logger, long time);
    }
}

public class Savefile
{
    public required UserData UserData { get; set; }

    public required PartyPowerData PartyPower { get; set; }

    public IEnumerable<PartyList> PartyList { get; set; } = [];

    public IEnumerable<CharaList> CharaList { get; set; } = [];

    public IEnumerable<DragonList> DragonList { get; set; } = [];

    public IEnumerable<QuestList> QuestList { get; set; } = [];

    public IEnumerable<QuestEventList> QuestEvents { get; set; } = [];

    public IEnumerable<MaterialList> MaterialList { get; set; } = [];

    public IEnumerable<WeaponSkinList> WeaponSkinList { get; set; } = [];

    public IEnumerable<WeaponBodyList> WeaponBodyList { get; set; } = [];

    public IEnumerable<WeaponPassiveAbilityList> WeaponPassiveAbilityList { get; set; } = [];

    public IEnumerable<AbilityCrestList> AbilityCrestList { get; set; } = [];

    public IEnumerable<TalismanList> TalismanList { get; set; } = [];

    public IEnumerable<DragonReliabilityList> DragonReliabilityList { get; set; } = [];

    public IEnumerable<DragonGiftList> DragonGiftList { get; set; } = [];

    public IEnumerable<EquipStampList> EquippedStampList { get; set; } = [];

    public IEnumerable<GenericStory> StoryStates { get; set; } = [];

    public IEnumerable<QuestTreasureList> QuestTreasureList { get; set; } = [];

    public IEnumerable<QuestWallList> QuestWalls { get; set; } = [];

    public IEnumerable<BuildList> BuildList { get; set; } = [];

    public IEnumerable<SummonTicketList> SummonTickets { get; set; } = [];

    public IEnumerable<GenericTrade> Trades { get; set; } = [];

    public DbPlayerShopInfo? ShopInfo { get; set; }

    public IEnumerable<BannerData> BannerData { get; set; } = [];
}

public class GenericStory
{
    public int StoryId { get; set; }

    public StoryTypes StoryType { get; set; }

    public StoryState State { get; set; }
}

public class GenericTrade
{
    public TradeType Type { get; set; }

    public required int Id { get; set; }

    public int Count { get; set; }

    public DateTimeOffset LastTradeTime { get; set; } = DateTimeOffset.UnixEpoch;
}

public class BannerData
{
    public int SummonBannerId { get; set; }

    public int SummonCount { get; set; }

    public int SummonPoints { get; set; }

    public int ConsecutionSummonPoints { get; set; }

    public DateTimeOffset ConsecutionSummonPointsMinDate { get; set; }

    public DateTimeOffset ConsecutionSummonPointsMaxDate { get; set; }
}

[Mapper(
    RequiredMappingStrategy = RequiredMappingStrategy.Target,
    IgnoreObsoleteMembersStrategy = IgnoreObsoleteMembersStrategy.Target
)]
public static partial class LoadMapper
{
    public static partial IQueryable<Savefile> ProjectToSavefile(this IQueryable<DbPlayer> query);

    public static UnitStoryList MapToUnitStoryList(this GenericStory story) =>
        new() { UnitStoryId = story.StoryId, IsRead = story.State == StoryState.Read };

    public static QuestStoryList MapToQuestStoryList(this GenericStory story) =>
        new() { QuestStoryId = story.StoryId, State = story.State };

    public static CastleStoryList MapToCastleStoryList(this GenericStory story) =>
        new() { CastleStoryId = story.StoryId, IsRead = story.State == StoryState.Read };

    public static UserTreasureTradeList MapToUserTreasureTradeList(this GenericTrade trade) =>
        new()
        {
            TreasureTradeId = trade.Id,
            TradeCount = trade.Count,
            LastResetTime = trade.LastTradeTime,
        };

    public static UserSummonList MapToUserSummonList(this BannerData bannerData) =>
        new() { SummonId = bannerData.SummonBannerId, SummonCount = bannerData.SummonCount };

    [MapProperty(nameof(DbPlayerDragonData.Level), nameof(DragonReliabilityList.ReliabilityLevel))]
    [MapProperty(nameof(DbPlayerDragonData.Exp), nameof(DragonReliabilityList.ReliabilityTotalExp))]
    private static partial DragonReliabilityList Map(this DbPlayerDragonReliability dbEntity);

    [MapProperty(nameof(DbParty.Units), nameof(PartyList.PartySettingList))]
    private static partial PartyList Map(this DbParty dbEntity);

    private static partial PartySettingList Map(DbPartyUnit dbEntity);

    private static IEnumerable<PartySettingList?> MapOrderedUnitList(
        ICollection<DbPartyUnit> dbEntity
    )
    {
#pragma warning disable IDE0200 // Needs to be an expression or EF will complain
        return dbEntity.OrderBy(x => x.UnitNo).Select(x => Map(x));
#pragma warning restore IDE0200
    }

    [MapperIgnoreTarget(nameof(CharaList.StatusPlusCount))]
    private static partial CharaList Map(DbPlayerCharaData playerCharaData);

    [MapperIgnoreTarget(nameof(UserData.AgeGroup))]
    [MapperIgnoreTarget(nameof(UserData.IsOptin))]
    [MapperIgnoreTarget(nameof(UserData.PrologueEndTime))]
    private static partial UserData Map(DbPlayerUserData userData);

    [MapperIgnoreTarget(nameof(DragonList.StatusPlusCount))]
    private static partial DragonList Map(DbPlayerDragonData dragonData);

    [MapProperty(nameof(DbAbilityCrest.AbilityLevel), nameof(AbilityCrestList.Ability1Level))]
    [MapProperty(nameof(DbAbilityCrest.AbilityLevel), nameof(AbilityCrestList.Ability2Level))]
    private static partial AbilityCrestList Map(DbAbilityCrest abilityCrest);

    private static partial WeaponBodyList Map(DbWeaponBody weaponBody);
}
