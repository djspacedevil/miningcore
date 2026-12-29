#!/bin/bash

set -e
OutDir=$1
scratch=$(mktemp -d)
trap 'rm -rf -- "$scratch"' EXIT

export UNAME_S=$(uname -s)
export UNAME_P=$(uname -m || uname -p)

AES=$(sh ../Native/check_cpu.sh aes && echo -maes || echo)
SSE2=$(sh ../Native/check_cpu.sh sse2 && echo -msse2 || echo)
SSE3=$(sh ../Native/check_cpu.sh sse3 && echo -msse3 || echo)
SSSE3=$(sh ../Native/check_cpu.sh ssse3 && echo -mssse3 || echo)
PCLMUL=$(sh ../Native/check_cpu.sh pclmul && echo -mpclmul || echo)
AVX=$(sh ../Native/check_cpu.sh avx && echo -mavx || echo)
AVX2=$(sh ../Native/check_cpu.sh avx2 && echo -mavx2 || echo)
AVX512F=$(sh ../Native/check_cpu.sh avx512f && echo -mavx512f || echo)

export CPU_FLAGS="$AES $SSE2 $SSE3 $SSSE3 $PCLMUL $AVX $AVX2 $AVX512F"

HAVE_AES=$(sh ../Native/check_cpu.sh aes && echo -D__AES__ || echo)
HAVE_SSE2=$(sh ../Native/check_cpu.sh sse2 && echo -DHAVE_SSE2 || echo)
HAVE_SSE3=$(sh ../Native/check_cpu.sh sse3 && echo -DHAVE_SSE3 || echo)
HAVE_SSSE3=$(sh ../Native/check_cpu.sh ssse3 && echo -DHAVE_SSSE3 || echo)
HAVE_PCLMUL=$(sh ../Native/check_cpu.sh pclmul && echo -DHAVE_PCLMUL || echo)
HAVE_AVX=$(sh ../Native/check_cpu.sh avx && echo -DHAVE_AVX || echo)
HAVE_AVX2=$(sh ../Native/check_cpu.sh avx2 && echo -DHAVE_AVX2 || echo)
HAVE_AVX512F=$(sh ../Native/check_cpu.sh avx512f && echo -DHAVE_AVX512F || echo)

export HAVE_FEATURE="$HAVE_AES $HAVE_SSE2 $HAVE_SSE3 $HAVE_SSSE3 $HAVE_PCLMUL $HAVE_AVX $HAVE_AVX2 $HAVE_AVX512F"

build_library() {
    (cd "../Native/$1" && make clean && make)
    mv "../Native/$1/$1.so" "$OutDir"
}

for lib in libmultihash libbeamhash libetchash libethhash libethhashb3 libubqhash \
    libcryptonote libcryptonight libverushash libfiropow libkawpow libmeowpow \
    libdero libcortexcuckoocycle libprogpowz libzanonote; do
    build_library "$lib"
done

# Keep upstream build scripts LF-terminated even with a Windows Git configuration.
checkout_source() {
    git clone -c core.autocrlf=false "https://github.com/$1" "$scratch/$2"
    git -C "$scratch/$2" checkout --detach "$3"
}

checkout_source bitcoin-ABC/secp256k1 secp256k1 04fabb44590c10a19e35f044d11eb5058aac65b2
cmake -S "$scratch/secp256k1" -B "$scratch/secp256k1/build" -GNinja \
    -DCMAKE_C_FLAGS=-fPIC -DSECP256K1_ENABLE_MODULE_RECOVERY=OFF \
    -DSECP256K1_ENABLE_COVERAGE=OFF -DSECP256K1_ENABLE_MODULE_SCHNORR=ON
cmake --build "$scratch/secp256k1/build"
cp "$scratch/secp256k1/build/libsecp256k1.a" ../Native/libnexapow/
build_library libnexapow

build_randomx() {
    checkout_source "$1" "$2" "$3"
    cmake -S "$scratch/$2" -B "$scratch/$2/build" -DARCH=native \
        -DCMAKE_C_FLAGS=-Wa,--noexecstack -DCMAKE_CXX_FLAGS="-Wa,--noexecstack -include cstdint"
    cmake --build "$scratch/$2/build"
    cp "$scratch/$2/build/librandomx.a" "../Native/$2/"
    build_library "$2"
}

build_randomx tevador/RandomX librandomx tags/v1.2.1
build_randomx arqma/RandomARQ librandomarq 3bcb6bafe63d70f8e6f78a0d431e71be2b638083
