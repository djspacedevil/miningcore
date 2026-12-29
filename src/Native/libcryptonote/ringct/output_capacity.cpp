#include <limits>
#include "include_base_utils.h"
#include "cryptonote_core/cryptonote_format_utils.h"

namespace rct
{
    // Serialization capacity for 64-bit amounts, with at most 16 per proof.
    // See monero-project/monero src/ringct/rctTypes.cpp.
    template<typename Proof>
    static size_t output_capacity(const std::vector<Proof>& proofs)
    {
        size_t total = 0;
        for(const auto& proof : proofs)
        {
            const auto rounds = proof.L.size();
            if(rounds != proof.R.size() || rounds < 6 || rounds > 10)
                return 0;

            const size_t count = size_t{1} << (rounds - 6);
            if(total >= std::numeric_limits<size_t>::max() - count)
                return 0;

            total += count;
        }
        return total;
    }

    size_t n_bulletproof_max_amounts(const std::vector<Bulletproof>& proofs)
    {
        return output_capacity(proofs);
    }

    size_t n_bulletproof_plus_max_amounts(const std::vector<BulletproofPlus>& proofs)
    {
        return output_capacity(proofs);
    }
}
