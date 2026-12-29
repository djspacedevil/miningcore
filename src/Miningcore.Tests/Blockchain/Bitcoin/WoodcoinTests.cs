using System;
using System.Linq;
using System.Runtime.InteropServices;
using Miningcore.Configuration;
using Miningcore.Crypto.Hashing.Algorithms;
using Miningcore.Extensions;
using Xunit;

namespace Miningcore.Tests.Blockchain.Bitcoin;

public class WoodcoinTests : TestBase
{
    // Mainnet fixture from https://github.com/funkshelper/woodcore/blob/master/src/chainparams.cpp
    private static readonly byte[] Header = Convert.FromHexString(
        "010000000000000000000000000000000000000000000000000000000000000000000000" +
        "d63183d52e0aa8bc1881f9ad685e2a39373bdc67c7e1f8c19505c06e91b708d5ec234554f0ff0f1e95471800");

    private const string ProofOfWork = "00000f36ceeabb4fa0e3915d9f9d5d0c56bf24c574a24ba25646309854b50201";

    private static BitcoinTemplate Coin => (BitcoinTemplate) ModuleInitializer.CoinTemplates["woodcoin"];

    [Fact]
    public void Genesis_Coinbase_And_Block_Id_Match_Woodcore()
    {
        var coinbase = Convert.FromHexString(
            "01000000010000000000000000000000000000000000000000000000000000000000000000" +
            "ffffffff3804ffff001d010430426172756b204b68617a61642e202042544320426c6f636b" +
            "20333236313733206e6f6e63653a20383738303136363536ffffffff0100000000000000000200ac00000000");

        var hash = new byte[64];
        Coin.CoinbaseHasherValue.Digest(coinbase, hash.AsSpan(0, 32));
        Assert.Equal(Header[36..68], hash[..32]);

        Coin.BlockHasherValue.Digest(Header, hash.AsSpan(0, 32));
        Assert.Equal("30758383eae55ae5c7752b73388c1c85bdfbe930ad25ad877252841ed1e734a4", hash[..32].ToHexString());
    }

    [Fact]
    public void Genesis_Proof_Of_Work_Writes_Only_32_Bytes()
    {
        var buffer = Enumerable.Repeat((byte) 0xa5, 64).ToArray();
        Coin.HeaderHasherValue.Digest(Header, buffer.AsSpan(0, 32));
        Assert.Equal(ProofOfWork, buffer[..32].Reverse().ToArray().ToHexString());
        Assert.All(buffer[32..], b => Assert.Equal((byte) 0xa5, b));
    }

    [DllImport("libmultihash", EntryPoint = "skein2_export", CallingConvention = CallingConvention.Cdecl)]
    private static extern void NativeSkein2(byte[] input, [In, Out] byte[] output, uint length);

    [Fact]
    public void Native_And_Managed_Results_Match_Without_Writing_Past_32_Bytes()
    {
        var managed = Enumerable.Repeat((byte) 0xa5, 64).ToArray();
        Skein2.DigestManaged(Header, managed.AsSpan(0, 32));
        Assert.Equal(ProofOfWork, managed[..32].Reverse().ToArray().ToHexString());
        Assert.All(managed[32..], b => Assert.Equal((byte) 0xa5, b));

        if(!OperatingSystem.IsWindows())
        {
            var native = Enumerable.Repeat((byte) 0xa5, 64).ToArray();
            NativeSkein2(Header, native, (uint) Header.Length);
            Assert.Equal(managed, native);
        }
    }

    [Fact]
    public void Skein2_Rejects_Short_Output()
    {
        Assert.Throws<ArgumentException>(() => new Skein2().Digest(Header, new byte[31]));
    }

    [Fact]
    public void GetBlockTemplate_Does_Not_Append_An_Algorithm()
    {
        Assert.Empty(Coin.BlockTemplateRpcExtraParams);
    }
}
