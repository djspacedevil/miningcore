FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS builder
WORKDIR /app
RUN apt-get update && \
    apt-get -y install python3 git cmake clang ninja-build build-essential libssl-dev pkg-config libboost-all-dev libsodium-dev libzmq5 libzmq3-dev golang-go libgmp-dev libc++-dev zlib1g-dev
COPY src ./src
COPY libs ./libs
WORKDIR /app/src/Miningcore
ARG MAKEFLAGS
RUN dotnet publish -c Release --framework net10.0 -p:DisableGitVersionTask=true -o ../../build

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble
WORKDIR /app
RUN apt-get update && \
    apt-get install -y --no-install-recommends \
        libzmq5 libsodium23 libgmp10 curl \
        libboost-locale1.83.0 libboost-serialization1.83.0 && \
    rm -rf /var/lib/apt/lists/*
EXPOSE  4000-4090
COPY --from=builder /app/build ./
CMD ["./Miningcore", "-c", "config.json" ]
