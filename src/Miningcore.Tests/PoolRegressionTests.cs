using System;
using System.Data;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Miningcore.Api.Responses;
using Miningcore.Configuration;
using Miningcore.Payments;
using Miningcore.Persistence.Model;
using Miningcore.Persistence.Repositories;
using Newtonsoft.Json.Linq;
using NSubstitute;
using Xunit;

namespace Miningcore.Tests;

public class PoolRegressionTests
{
    private readonly IMapper mapper = new MapperConfiguration(cfg =>
        cfg.AddProfile(new AutoMapperProfile()), Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();

    [Fact]
    public void Fractional_Stats_Survive_Database_And_Api_Mapping()
    {
        var pool = new Mining.PoolStats { PoolHashrate = 123456789.125, SharesPerSecond = 0.125 };
        var model = mapper.Map<PoolStats>(pool);
        var row = mapper.Map<Persistence.Postgres.Entities.PoolStats>(model);
        var api = mapper.Map<AggregatedPoolStats>(mapper.Map<PoolStats>(row));
        Assert.Equal(123456789.125, api.PoolHashrate);
        Assert.Equal(0.125, api.ValidSharesPerSecond);
    }

    [Fact]
    public async Task Finder_Effort_Starts_At_Previous_Pool_Block()
    {
        var con = Substitute.For<IDbConnection>();
        var blocks = Substitute.For<IBlockRepository>();
        var shares = Substitute.For<IShareRepository>();
        var end = DateTime.UtcNow;
        var start = end.AddMinutes(-10);
        var block = new Persistence.Model.Block { Created = end, Miner = "A", Effort = 0.9 };
        blocks.GetBlockBeforeAsync(con, "dem", Arg.Any<BlockStatus[]>(), end)
            .Returns(new Persistence.Model.Block { Miner = "B", Created = start });
        shares.GetMinerShareDifficultyBetweenAsync(con, "dem", "A", start, end, CancellationToken.None)
            .Returns(0.25);
        await PayoutManager.CalculateEffortsAsync(con, blocks, shares, "dem", block, x => x * 2, CancellationToken.None);
        Assert.Equal(0.5, block.MinerEffort);
        Assert.Equal(0.9, block.Effort);
    }

    [Fact]
    public void Api_Only_Publishes_Supported_Scheme_Fields()
    {
        var config = new PoolPaymentProcessingConfig
        {
            PayoutScheme = PayoutScheme.PPLNS,
            PayoutSchemeConfig = JObject.Parse("{'factor':2,'blockFinderPercentage':20,'privateSetting':'secret'}")
        };
        var api = mapper.Map<ApiPoolPaymentProcessingConfig>(config);
        var result = JObject.Parse(JsonSerializer.Serialize(api, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        var fields = Assert.IsType<JObject>(result["payoutSchemeConfig"]);
        Assert.Single(fields.Properties());
        Assert.Equal(2, (int) fields["factor"]);
        Assert.Equal(3, ((JObject) config.PayoutSchemeConfig).Count);
    }

    [Theory]
    [InlineData(PayoutScheme.PPLNSBF, null, "5")]
    [InlineData(PayoutScheme.PPLNSBF, "{'factor':2}", "0")]
    [InlineData(PayoutScheme.PPLNSBF, "{'blockFinderPercentage':2.5}", "2.5")]
    [InlineData(PayoutScheme.PPLNS, "{'factor':2}", null)]
    public void Bonus_Matches_Payout(PayoutScheme scheme, string json, string expected)
    {
        var config = new PoolPaymentProcessingConfig
        {
            PayoutScheme = scheme,
            PayoutSchemeConfig = json == null ? null : JObject.Parse(json)
        };
        var api = mapper.Map<ApiPoolPaymentProcessingConfig>(config);
        var result = JObject.Parse(JsonSerializer.Serialize(api, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        var bonus = (decimal?) result.SelectToken("payoutSchemeConfig.blockFinderPercentage");
        Assert.Equal(expected == null ? (decimal?) null : decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), bonus);
        if(json?.Contains("factor") == true)
            Assert.Equal(2, (int) result.SelectToken("payoutSchemeConfig.factor"));
    }
}
