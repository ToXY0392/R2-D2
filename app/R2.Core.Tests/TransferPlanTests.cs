using R2.Core;
using Xunit;
using static R2.Core.TransferPlan;

namespace R2.Core.Tests;

public sealed class TransferPlanTests : IDisposable
{
    private sealed class NoBin : IRecycleBin
    {
        public void Send(string path) { }
    }

    private readonly string _tmp = Directory.CreateTempSubdirectory("r2plan-").FullName;

    public void Dispose() => Directory.Delete(_tmp, recursive: true);

    private FileEngine Engine(int workers)
    {
        var guard = new PathGuard([_tmp], [], _tmp);
        return new FileEngine(guard, new Journal(Path.Combine(_tmp, "journal.json")), new NoBin(), _ => true) { Workers = (_, _) => workers };
    }

    private static TransferFile F(string folder, string name, long size) => new(Path.Combine(@"C:\s", folder, name), Path.Combine(@"C:\d", folder, name), size);

    [Fact]
    public void Big_files_come_first_then_small_ones_alternate_between_folders()
    {
        var order = Order([
            F("a", "1", 10), F("a", "2", 10), F("a", "3", 10),
            F("b", "1", 10), F("b", "2", 10),
            F("c", "big", BigFile + 1), F("c", "bigger", BigFile + 5),
        ]).Select(f => Path.GetFileName(Path.GetDirectoryName(f.From)) + "/" + Path.GetFileName(f.From)).ToList();
        Assert.Equal(["c/bigger", "c/big", "a/1", "b/1", "a/2", "b/2", "a/3"], order);
    }

    [Fact]
    public void A_file_of_exactly_eight_megabytes_counts_as_small()
    {
        var order = Order([F("a", "small", BigFile), F("a", "big", BigFile + 1)]);
        Assert.Equal(["big", "small"], order.Select(f => Path.GetFileName(f.From)));
    }

    [Theory]
    [InlineData(DiskKind.Nvme, DiskKind.Nvme, 16)]
    [InlineData(DiskKind.Nvme, DiskKind.Sata, 6)]
    [InlineData(DiskKind.Sata, DiskKind.Network, 2)]
    [InlineData(DiskKind.Nvme, DiskKind.Slow, 1)]
    [InlineData(DiskKind.Slow, DiskKind.Nvme, 1)]
    public void The_slower_disk_sets_the_number_of_copies(DiskKind from, DiskKind to, int expected) =>
        Assert.Equal(expected, Workers(from, to));

    [Fact]
    public void Probe_always_answers_even_for_an_odd_path()
    {
        Assert.True(Enum.IsDefined(DiskProbe.Of(_tmp)));
        Assert.Equal(DiskKind.Slow, DiskProbe.Of(@"Z:\nowhere\x"));
    }

    [Fact]
    public void Many_small_files_are_all_copied_in_parallel_with_every_byte_counted()
    {
        var from = Directory.CreateDirectory(Path.Combine(_tmp, "src")).FullName;
        for (var d = 0; d < 5; d++)
        {
            var sub = Directory.CreateDirectory(Path.Combine(from, "d" + d)).FullName;
            for (var i = 0; i < 40; i++) File.WriteAllText(Path.Combine(sub, i + ".txt"), new string('x', i + 1));
        }
        Directory.CreateDirectory(Path.Combine(from, "vide"));
        var total = 0L;
        var to = Engine(8).Copy(from, Path.Combine(_tmp, "dst"), n => total += n);
        Assert.Equal(FileEngine.SizeOf(from), total);
        Assert.Equal(200, Directory.GetFiles(to, "*", SearchOption.AllDirectories).Length);
        Assert.True(Directory.Exists(Path.Combine(to, "vide")));
    }

    [Fact]
    public void A_stop_in_the_middle_leaves_no_partial_copy()
    {
        var from = Directory.CreateDirectory(Path.Combine(_tmp, "src")).FullName;
        for (var i = 0; i < 60; i++) File.WriteAllBytes(Path.Combine(from, i + ".bin"), new byte[200_000]);
        using var stop = new CancellationTokenSource();
        var seen = 0;
        var to = Path.Combine(_tmp, "dst");
        Assert.ThrowsAny<OperationCanceledException>(() => Engine(4).Copy(from, to, _ => { if (Interlocked.Increment(ref seen) == 5) stop.Cancel(); }, stop.Token));
        Assert.False(Directory.Exists(to));
        Assert.Equal(60, Directory.GetFiles(from).Length);
    }

    [Fact]
    public void A_name_already_taken_is_refused_before_any_byte_moves()
    {
        var from = Directory.CreateDirectory(Path.Combine(_tmp, "src")).FullName;
        File.WriteAllText(Path.Combine(from, "a.txt"), "1");
        var to = Directory.CreateDirectory(Path.Combine(_tmp, "dst", "src")).FullName;
        Assert.Throws<FileRefusedException>(() => Engine(4).Copy(from, Path.Combine(_tmp, "dst")));
        Assert.Empty(Directory.GetFileSystemEntries(to));
    }
}

// Bench, run only when asked: R2_BENCH=1 dotnet test --filter Bench --logger "console;verbosity=detailed"
public sealed class TransferBench(Xunit.Abstractions.ITestOutputHelper output) : IDisposable
{
    private sealed class NoBin : IRecycleBin
    {
        public void Send(string path) { }
    }

    private readonly string _tmp = Directory.CreateTempSubdirectory("r2bench-").FullName;

    public void Dispose() => Directory.Delete(_tmp, recursive: true);

    [Fact]
    public void Bench_10000_small_files()
    {
        if (Environment.GetEnvironmentVariable("R2_BENCH") != "1") return;
        var from = Directory.CreateDirectory(Path.Combine(_tmp, "src")).FullName;
        for (var d = 0; d < 100; d++)
        {
            var sub = Directory.CreateDirectory(Path.Combine(from, "d" + d)).FullName;
            for (var i = 0; i < 100; i++) File.WriteAllText(Path.Combine(sub, i + ".txt"), new string('x', 2048));
        }
        var kind = DiskProbe.Of(_tmp);
        output.WriteLine($"disk: {kind} -> {TransferPlan.Workers(kind, kind)} copies at once");
        foreach (var (name, workers) in new[] { ("before, 1 at a time", 1), ("after, " + TransferPlan.Workers(kind, kind) + " at once", TransferPlan.Workers(kind, kind)) })
        {
            var engine = new FileEngine(new PathGuard([_tmp], [], _tmp), new Journal(Path.Combine(_tmp, "j" + workers + ".json")), new NoBin(), _ => true) { Workers = (_, _) => workers };
            var watch = System.Diagnostics.Stopwatch.StartNew();
            engine.Copy(from, Path.Combine(_tmp, "dst" + workers));
            output.WriteLine($"{name}: {watch.ElapsedMilliseconds} ms");
        }
    }
}
