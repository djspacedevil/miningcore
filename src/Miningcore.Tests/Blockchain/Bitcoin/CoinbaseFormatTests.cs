using System;
using System.Collections.Generic;
using Miningcore.Blockchain.Bitcoin;
using Miningcore.Blockchain.Bitcoin.Configuration;
using Miningcore.Blockchain.Bitcoin.DaemonResponses;
using Miningcore.Configuration;
using Miningcore.Tests.Util;
using NBitcoin;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Miningcore.Tests.Blockchain.Bitcoin;

public class CoinbaseFormatTests : TestBase
{
    [Theory]
    [InlineData("verge-blake", "0100000000f15365")]
    [InlineData("verge-scrypt", "0100000000f15365")]
    [InlineData("bolivarcoin", "01000000")]
    [InlineData("axe", "02000000")]
    [InlineData("woodcoin", "01000000")]
    public void Unsupported_Comment_Does_Not_Change_Coinbase(string id, string prefix)
    {
        var baseline = CreateCoinbase(id, null);
        var configured = CreateCoinbase(id, "legacy pool comment");
        Assert.StartsWith(prefix, baseline.Initial);
        Assert.EndsWith("00000000", baseline.Final);
        Assert.Equal(baseline, configured);
    }

    [Fact]
    public void Emark_Preserves_Timestamp_And_Comment_Override()
    {
        var tx = CreateCoinbase("emark", "DEM");
        Assert.StartsWith("0200000000f15365", tx.Initial);
        Assert.EndsWith("000000000344454d", tx.Final);
    }

    [Theory]
    [InlineData("verge-blake", "blake", "blake2s")]
    [InlineData("verge-scrypt", "scrypt", "scrypt")]
    public void Verge_Uses_Requested_Proof_And_Scrypt_Block_Id(string id, string algorithm, string proof)
    {
        var coin = (BitcoinTemplate) ModuleInitializer.CoinTemplates[id];
        Assert.Equal(algorithm, (string) Assert.Single(coin.BlockTemplateRpcExtraParams));
        Assert.Equal(proof, (string) coin.HeaderHasher["hash"]);
        Assert.Equal("reverse", (string) coin.BlockHasher["hash"]);
        Assert.Equal("scrypt", (string) coin.BlockHasher.SelectToken("args[0].hash"));
    }

    [Theory]
    [InlineData("axe", "03000500", "0000000002abcd")]
    [InlineData("bolivarcoin", "01000000", "00000000")]
    public void Masternode_Output_And_Payload_Survive_Comment_Override(string id, string prefix, string suffix)
    {
        var payee = new JObject { ["payee"] = "1BoatSLRHtKNngkdXEeobR76b53LETtpyT", ["amount"] = 1000 };
        var extra = new Dictionary<string, object> { ["masternode"] = payee };
        if(id == "axe")
        {
            extra["masternode"] = new JArray(payee);
            extra["coinbase_payload"] = "abcd";
        }

        var tx = CreateCoinbase(id, "legacy pool comment", extra);
        Assert.StartsWith(prefix, tx.Initial);
        Assert.Contains("02e80300000000000019", tx.Final);
        Assert.Contains("282300000000000019", tx.Final);
        Assert.EndsWith(suffix, tx.Final);
    }

    private static (string Initial, string Final) CreateCoinbase(string id, string comment,
        Dictionary<string, object> extra = null)
    {
        var coin = (BitcoinTemplate) ModuleInitializer.CoinTemplates[id];
        var template = new BlockTemplate
        {
            PreviousBlockhash = new string('0', 64),
            Target = "7" + new string('f', 63),
            Height = 123456,
            Bits = "207fffff",
            CurTime = 1700000000,
            CoinbaseValue = 10000,
            Transactions = Array.Empty<BitcoinBlockTransaction>(),
            Extra = extra ?? new Dictionary<string, object> { ["masternode"] = new JObject() }
        };
        var job = new BitcoinJob();
        job.Init(template, "1", new PoolConfig { Template = coin },
            new BitcoinPoolConfigExtra { CoinbaseTxComment = comment }, new ClusterConfig(),
            MockMasterClock.FromTicks(638010200200475015), new KeyId(new byte[20]), Network.Main,
            coin.IsPseudoPoS, coin.ShareMultiplier, coin.CoinbaseHasherValue, coin.HeaderHasherValue, coin.BlockHasherValue);

        var fields = (object[]) job.GetJobParams(true);
        return ((string) fields[2], (string) fields[3]);
    }
}
