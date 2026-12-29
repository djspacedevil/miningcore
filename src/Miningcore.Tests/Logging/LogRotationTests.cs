using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Miningcore.Configuration;
using NLog;
using NLog.Targets;
using NLog.Targets.Wrappers;
using Xunit;

namespace Miningcore.Tests.Logging;

public class LogRotationTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();
    private readonly ClusterConfig cluster;

    public LogRotationTests()
    {
        cluster = new ClusterConfig
        {
            Logging = new ClusterLoggingConfig
            {
                LogBaseDirectory = directory.FullName,
                LogFile = "logging.log",
                ApiLogFile = "api.log",
                PerPoolLogFile = true
            },
            Pools = new[] { new PoolConfig { Id = "emark1" } }
        };
    }

    [Fact]
    public void File_Queues_Are_Bounded_And_Nonblocking()
    {
        using var factory = new LogFactory();
        factory.Configuration = Program.BuildLoggingConfiguration(cluster, false);
        var queues = factory.Configuration.AllTargets.OfType<AsyncTargetWrapper>().ToArray();
        Assert.Equal(3, queues.Length);
        foreach(var queue in queues)
        {
            Assert.Equal(4096, queue.QueueLimit);
            Assert.Equal(AsyncTargetWrapperOverflowAction.Discard, queue.OverflowAction);
            var file = Assert.IsType<FileTarget>(queue.WrappedTarget);
            Assert.Equal(50L * 1024 * 1024, file.ArchiveAboveSize);
            Assert.Equal(FileArchivePeriod.Day, file.ArchiveEvery);
            Assert.Equal(5, file.MaxArchiveFiles);
            Assert.Equal(7, file.MaxArchiveDays);
        }
    }

    [Theory]
    [InlineData("Core", "logging.log")]
    [InlineData("Microsoft.AspNetCore.Server", "api.log")]
    [InlineData("emark1", "emark1.log")]
    public void Rotates_Existing_Oversized_File_And_Prunes_Only_Its_Archives(string name, string filename)
    {
        cluster.Logging.MaxLogFileSizeMb = 1;
        cluster.Logging.MaxArchiveFiles = 2;
        var path = Path.Combine(directory.FullName, filename);
        var unrelated = Path.Combine(directory.FullName, "other.log.archive-20200101.0");
        File.WriteAllText(unrelated, "keep");
        using(var stream = File.Create(path))
            stream.SetLength(2 * 1024 * 1024);

        using var factory = new LogFactory();
        factory.Configuration = Program.BuildLoggingConfiguration(cluster, false);
        var logger = factory.GetLogger(name);
        logger.Info("first");
        factory.Flush();
        Assert.Single(directory.GetFiles(filename + ".archive-*"));
        Assert.Contains("first", File.ReadAllText(path));

        var message = new string('a', 256 * 1024);
        for(var i = 0; i < 16; i++)
        {
            logger.Info(message);
            factory.Flush();
        }

        logger.Info("last");
        factory.Flush();
        var archives = directory.GetFiles(filename + ".archive-*");
        Assert.Equal(2, archives.Length);
        Assert.All(archives, file => Assert.True(file.Length < 2 * 1024 * 1024));
        Assert.Contains("last", File.ReadAllText(path));
        Assert.Equal("keep", File.ReadAllText(unrelated));
    }

    [Fact]
    public void Rotates_On_Day_Change_And_Removes_Expired_Archives()
    {
        var path = Path.Combine(directory.FullName, cluster.Logging.LogFile);
        File.WriteAllText(path, "yesterday");
        File.SetLastWriteTime(path, DateTime.Today.AddDays(-1));
        File.SetCreationTime(path, DateTime.Today.AddDays(-1));
        var expired = path + ".archive-20200101.0";
        File.WriteAllText(expired, "expired");
        File.SetLastWriteTime(expired, new DateTime(2020, 1, 1));

        using var factory = new LogFactory();
        factory.Configuration = Program.BuildLoggingConfiguration(cluster, false);
        factory.GetLogger("Core").Info("today");
        factory.Flush();
        Assert.False(File.Exists(expired));
        var archive = Assert.Single(directory.GetFiles("logging.log.archive-*"));
        Assert.Equal("yesterday", File.ReadAllText(archive.FullName));
        Assert.Contains("today", File.ReadAllText(path));
    }

    [Fact]
    public async Task Slow_Disk_Does_Not_Block_Producers_When_Queue_Fills()
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var factory = new LogFactory();
        var config = Program.BuildLoggingConfiguration(cluster, false);
        var queue = config.FindTargetByName<AsyncTargetWrapper>("file");
        queue.WrappedTarget = new MethodCallTarget("slow", (_, _) =>
        {
            started.Set();
            release.Wait(TimeSpan.FromSeconds(15));
        });
        factory.Configuration = config;
        var logger = factory.GetLogger("Core");
        try
        {
            logger.Info("start");
            Assert.True(started.Wait(TimeSpan.FromSeconds(5)));
            await Task.Run(() =>
            {
                for(var i = 0; i < queue.QueueLimit * 2; i++)
                    logger.Info("queued");
            }).WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            release.Set();
        }
    }

    public void Dispose() => directory.Delete(true);
}
