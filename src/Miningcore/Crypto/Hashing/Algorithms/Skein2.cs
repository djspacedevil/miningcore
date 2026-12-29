using Miningcore.Contracts;
using Miningcore.Native;
using Org.BouncyCastle.Crypto.Digests;

namespace Miningcore.Crypto.Hashing.Algorithms;

[Identifier("skein2")]
public unsafe class Skein2 : IHashAlgorithm
{
    public void Digest(ReadOnlySpan<byte> data, Span<byte> result, params object[] extra)
    {
        Contract.Requires<ArgumentException>(result.Length >= 32);

        // The bundled Windows library does not export skein2.
        if(OperatingSystem.IsWindows())
        {
            DigestManaged(data, result);
            return;
        }

        // Older libmultihash builds write the entire 512-bit digest.
        Span<byte> digest = stackalloc byte[64];
        fixed (byte* input = data)
        fixed (byte* output = digest)
            Multihash.skein2(input, output, (uint) data.Length);

        digest[..32].CopyTo(result);
    }

    internal static void DigestManaged(ReadOnlySpan<byte> data, Span<byte> result)
    {
        var skein = new SkeinDigest(512, 512);
        Span<byte> digest = stackalloc byte[64];
        skein.BlockUpdate(data);
        skein.DoFinal(digest);
        skein.BlockUpdate(digest);
        skein.DoFinal(digest);
        digest[..32].CopyTo(result);
    }
}
