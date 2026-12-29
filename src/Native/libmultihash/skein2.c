#include "skein2.h"
#include <string.h>

#include "sha3/sph_skein.h"

void skein2_hash(const char *input, char *output, uint32_t len)
{
    unsigned char digest[64];
    sph_skein512_context ctx;

    sph_skein512_init(&ctx);
    sph_skein512(&ctx, input, len);
    sph_skein512_close(&ctx, digest);

    sph_skein512_init(&ctx);
    sph_skein512(&ctx, digest, sizeof(digest));
    sph_skein512_close(&ctx, digest);

    // Woodcoin uses the first 256 bits of the second Skein-512 digest.
    memcpy(output, digest, 32);
}
