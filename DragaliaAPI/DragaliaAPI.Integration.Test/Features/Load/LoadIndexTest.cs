using DragaliaAPI.Features.Shared.Options;
using DragaliaAPI.Infrastructure.Results;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DragaliaAPI.Integration.Test.Features.Load;

public class LoadIndexTest : TestFixture
{
    public LoadIndexTest(CustomWebApplicationFactory factory, ITestOutputHelper testOutputHelper)
        : base(factory, testOutputHelper) { }

    [Fact]
    public async Task LoadIndex_ReturnsPartyUnitsInSortedOrder()
    {
        DragaliaResponse<LoadIndexResponse> resp = await this.Client.PostMsgpack<LoadIndexResponse>(
            "/load/index",
            cancellationToken: TestContext.Current.CancellationToken
        );

        resp.Data.PartyList.Should()
            .AllSatisfy(x => x.PartySettingList.Should().BeInAscendingOrder(y => y.UnitNo));
    }

    [Fact]
    public async Task LoadIndex_DefaultSettings_ReturnsDefaultPhotonServer()
    {
        PhotonOptions options = this.Services.GetRequiredService<IOptions<PhotonOptions>>().Value;

        DragaliaResponse<LoadIndexResponse> resp = await this.Client.PostMsgpack<LoadIndexResponse>(
            "/load/index",
            cancellationToken: TestContext.Current.CancellationToken
        );

        resp.Data.MultiServer!.Host.Should().Be(options.ServerUrl);
    }

    [Fact]
    public async Task LoadIndex_UseBetaCoOpServer_ReturnsBetaPhotonServer()
    {
        PhotonOptions options = this.Services.GetRequiredService<IOptions<PhotonOptions>>().Value;
        options.BetaServerUrl.Should().NotBeNullOrEmpty().And.NotBe(options.ServerUrl);

        this.ApiContext.PlayerSettings.Add(
            new()
            {
                ViewerId = this.ViewerId,
                SettingsJson = new() { UseBetaCoOpServer = true },
            }
        );
        await this.ApiContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        DragaliaResponse<LoadIndexResponse> resp = await this.Client.PostMsgpack<LoadIndexResponse>(
            "/load/index",
            cancellationToken: TestContext.Current.CancellationToken
        );

        resp.Data.MultiServer!.Host.Should().Be(options.BetaServerUrl);
    }
}
