#!/bin/bash
set -euo pipefail

cd "$(dirname "$0")"
if ! dotnet --list-sdks | grep -q '^10\.'; then
    echo "Install the .NET 10 SDK first (see README.md)." >&2
    exit 1
fi

sudo apt-get update
sudo apt-get install -y python3 git cmake clang ninja-build build-essential libssl-dev pkg-config \
    libboost-all-dev libsodium-dev libzmq3-dev libgmp-dev libc++-dev zlib1g-dev

cd src/Miningcore
dotnet publish -c Release --framework net10.0 -o "${1:-../../build}"
