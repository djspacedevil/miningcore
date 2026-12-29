#!/usr/bin/env bash
set -euo pipefail
export LC_ALL=C

# Run in the runtime image's working directory, without the SDK or build dependencies.
expected=(
    libbeamhash libcortexcuckoocycle libcryptonight libcryptonote libdero
    libetchash libethhash libethhashb3 libfiropow libkawpow libmeowpow
    libmultihash libnexapow libprogpowz librandomarq librandomx libubqhash
    libverushash libzanonote
)

shopt -s nullglob
libraries=(./*.so)
for name in "${expected[@]}"; do
    if [[ ! -s "./$name.so" ]]; then
        echo "Missing or empty native library: $name.so" >&2
        exit 1
    fi
done

for library in "${libraries[@]}"; do
    if ! report=$(ldd -r "$library" 2>&1) || [[ $report == *"not found"* || $report == *"undefined symbol"* ]]; then
        printf 'Native linkage failed for %s\n%s\n' "$library" "$report" >&2
        exit 1
    fi
done

echo "Verified ${#libraries[@]} native libraries in $PWD"
