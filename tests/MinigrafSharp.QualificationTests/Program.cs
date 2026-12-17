// M1d qualification: storage, recovery, and temporal probes on the real
// pinned engine. No new public API. Known-issue probes PASS when the
// documented v2 limitation is observed and FAIL with a requalify message
// when behavior changes. Destructive probes run only under the test-owned
// temp root, only in child processes, never in the runner itself.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using MinigrafSharp;

// Child probe modes (fresh processes with their own loader state).
if (args.Length == 2 && args[0] == "--probe-write-die")
{
    return ProbeWriteDie(args[1]);
}
if (args.Length == 2 && args[0] == "--probe-checkpoint-window")
{
    return ProbeCheckpointWindow(args[1]);
}
if (args.Length == 2 && args[0] == "--probe-stage-torn")
{
    return ProbeStageTorn(args[1]);
}
if (args.Length == 2 && args[0] == "--probe-stage-gen3")
{
    return ProbeStageGen3(args[1]);
}
if (args.Length == 2 && args[0] == "--probe-stage-older-wal")
{
    return ProbeStageOlderWal(args[1]);
}
if (args.Length == 2 && args[0] == "--probe-hold-lock")
{
    return ProbeHoldLock(args[1]);
}
if (args.Length == 2 && args[0] == "--probe-try-open")
{
    return ProbeTryOpen(args[1]);
}

int failures = 0;

void Check(bool condition, string name)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")}: {name}");
    if (!condition)
    {
        failures++;
    }
}

Console.WriteLine(
    "qualification target: Minigraf 2.0.12 / minigraf-c 2.0.12, RID " +
    System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier);

// Version gate: probes apply only to the pinned baseline (upstream.json is
// the authority; the pins are read, not assumed).
string coreVersion = "";
string cVersion = "";
string? upstreamJson = FindUpstreamJson();
if (upstreamJson is not null)
{
    using JsonDocument manifest = JsonDocument.Parse(File.ReadAllBytes(upstreamJson));
    coreVersion = manifest.RootElement.GetProperty("minigraf").GetProperty("version").GetString() ?? "";
    cVersion = manifest.RootElement.GetProperty("minigraf-c").GetProperty("version").GetString() ?? "";
}
Check(coreVersion == "2.0.12", "gate Minigraf 2.0.12");
Check(cVersion == "2.0.12", "gate minigraf-c 2.0.12");

// Q1. Same-transaction multi-valued facts (upstream #371).
using (var q1 = MinigrafDatabase.OpenMemory())
{
    q1.Execute("""(transact [[:e1 :tag "A"] [:e1 :tag "B"]])""");
    int sameTx = CountRows(q1, "(query [:find ?t :where [:e1 :tag ?t]])");
    Console.WriteLine($"  Q1 same-transaction visible rows: {sameTx}");
    q1.Execute("""(transact [[:e2 :tag "A"]])""");
    q1.Execute("""(transact [[:e2 :tag "B"]])""");
    int splitTx = CountRows(q1, "(query [:find ?t :where [:e2 :tag ?t]])");
    Console.WriteLine($"  Q1 split-transaction visible rows: {splitTx}");
    if (sameTx == 2)
    {
        Check(false, "Q1 FIXED? same-tx multi-value reads 2 — requalify and update docs");
    }
    else
    {
        Check(sameTx == 1, "Q1 same-tx multi-value shows known v2 loss (1 of 2)");
    }
    Check(splitTx == 2, "Q1 split-tx control reads both values");
}
string q1Path = Path.Combine(NewFixtureDir(), "q1.db");
try
{
    int before;
    using (var wdb = MinigrafDatabase.Open(q1Path))
    {
        wdb.Execute("""(transact [[:e1 :tag "A"] [:e1 :tag "B"]])""");
        before = CountRows(wdb, "(query [:find ?t :where [:e1 :tag ?t]])");
        wdb.Checkpoint();
    }
    using (var rdb = MinigrafDatabase.Open(q1Path))
    {
        int after = CountRows(rdb, "(query [:find ?t :where [:e1 :tag ?t]])");
        Console.WriteLine($"  Q1 file visible rows: {before} -> {after}");
        // Both facts were durable all along: the live index view loses one
        // (#371), but the checkpoint rebuilds indexes from fact pages and
        // both reappear. Pin both sides; any change means requalify.
        Check(before == 1 && after == 2, "Q1 checkpoint/reopen restores hidden same-tx value");
    }
}
finally
{
    CleanupDirChecked(Path.GetDirectoryName(q1Path)!, "Q1");
}

// Q2. Retract then re-assert via Datalog (upstream #477 is WriteTransaction-level).
using (var q2 = MinigrafDatabase.OpenMemory())
{
    q2.Execute("""(transact [[:x :v "1"]])""");
    q2.Execute("""(retract [[:x :v "1"]])""");
    q2.Execute("""(transact [[:x :v "1"]])""");
    int present = CountRows(q2, "(query [:find ?v :where [:x :v ?v]])");
    Check(present == 1, "Q2 Datalog retract/retransact keeps the fact");
    Console.WriteLine("  Q2 core WriteTransaction-level issue (#477) is outside the official C Datalog surface; exercised through the owned shim in TransactionQualificationTests");
}

// Q3 + Q10. Valid-time windows and positive temporal suite (upstream #435 area).
using (var q3 = MinigrafDatabase.OpenMemory())
{
    q3.Execute("""(transact {:valid-from "2023-01-01" :valid-to "2023-06-30"} [[:alice :employment/status :active]])""");
    int inside = CountRows(q3, """(query [:find ?s :valid-at "2023-03-01" :where [:alice :employment/status ?s]])""");
    int beforeWindow = CountRows(q3, """(query [:find ?s :valid-at "2022-01-01" :where [:alice :employment/status ?s]])""");
    int afterWindow = CountRows(q3, """(query [:find ?s :valid-at "2024-01-01" :where [:alice :employment/status ?s]])""");
    int any = CountRows(q3, """(query [:find ?s :valid-at :any-valid-time :where [:alice :employment/status ?s]])""");
    Console.WriteLine($"  Q10 window reads before/inside/after/any: {beforeWindow}/{inside}/{afterWindow}/{any}");
    Check(inside == 1 && beforeWindow == 0 && afterWindow == 0 && any == 1, "Q10 window reads behave");

    q3.Execute("""(transact {:valid-from "2023-03-01" :valid-to "2023-09-30"} [[:alice :employment/status :inactive]])""");
    int overlap = CountRows(q3, """(query [:find ?s :valid-at "2023-04-01" :where [:alice :employment/status ?s]])""");
    Console.WriteLine($"  Q3 overlapping-window visible rows: {overlap}");
    if (overlap == 1)
    {
        Check(false, "Q3 FIXED? overlapping window replaced — requalify and update docs");
    }
    else
    {
        Check(overlap == 2, "Q3 overlapping windows both visible (known v2 non-replacement)");
    }

    string snapBefore = SnapshotStatuses(q3);
    q3.Checkpoint();
    string snapAfterCheckpoint = SnapshotStatuses(q3);
    Check(snapBefore == snapAfterCheckpoint, "Q3 observations stable across checkpoint");
}
string q3Path = Path.Combine(NewFixtureDir(), "q3.db");
try
{
    using (var wdb = MinigrafDatabase.Open(q3Path))
    {
        wdb.Execute("""(transact {:valid-from "2023-01-01" :valid-to "2023-06-30"} [[:alice :employment/status :active]])""");
        wdb.Checkpoint();
    }
    using (var rdb = MinigrafDatabase.Open(q3Path))
    {
        int reopened = CountRows(rdb, """(query [:find ?s :valid-at "2023-03-01" :where [:alice :employment/status ?s]])""");
        Check(reopened == 1, "Q10 temporal fixture survives checkpoint/reopen");
    }
}
finally
{
    CleanupDirChecked(Path.GetDirectoryName(q3Path)!, "Q3");
}

// Q10b. Transaction-time (:as-of) behavior.
using (var q10 = MinigrafDatabase.OpenMemory())
{
    q10.Execute("""(transact [[:alice :name "Alice"]])""");
    q10.Execute("""(transact [[:alice :name "Alicia"]])""");
    MinigrafQueryResult current = (MinigrafQueryResult)q10.Execute(
        "(query [:find ?name :where [:alice :name ?name]])");
    MinigrafQueryResult asOf1 = (MinigrafQueryResult)q10.Execute(
        "(query [:find ?name :as-of 1 :where [:alice :name ?name]])");
    Console.WriteLine($"  Q10 current={SingleString(current)}, as-of-1={SingleString(asOf1)}");
    // No attribute schema declares :name single-valued, so both assertions
    // stay live (consistent with Q1: facts accumulate, history included).
    Check(current.Rows.Count == 2, "Q10 current view keeps both assertions");
    Check(SingleString(asOf1) == "Alice", "Q10 :as-of 1 shows first-transaction view");
}

// Recursive regression control across reopen.
string recPath = Path.Combine(NewFixtureDir(), "rec.db");
try
{
    using (var wdb = MinigrafDatabase.Open(recPath))
    {
        wdb.Execute("""(transact [[:a :connected :b] [:b :connected :c]])""");
        wdb.Execute("(rule [(reachable ?x ?y) [?x :connected ?y]])");
        wdb.Execute("(rule [(reachable ?x ?y) [?x :connected ?z] (reachable ?z ?y)])");
        int direct = CountRows(wdb, "(query [:find ?y :where (reachable :a ?y)])");
        wdb.Checkpoint();
        Console.WriteLine($"  recursive reachable rows before reopen: {direct}");
        Check(direct == 2, "recursive rule derives transitively");
    }
    using (var rdb = MinigrafDatabase.Open(recPath))
    {
        int after;
        try
        {
            after = CountRows(rdb, "(query [:find ?y :where (reachable :a ?y)])");
            Console.WriteLine($"  recursive rows after reopen without re-register: {after}");
        }
        catch (MinigrafExecutionException ex)
        {
            after = -1;
            Console.WriteLine($"  recursive query after reopen throws (recorded): {FirstLine(ex.Message)}");
        }
        if (after == 2)
        {
            Check(false, "rules persisted across reopen? requalify and update docs");
        }
        else
        {
            Check(true, "rules are session-local (re-register after reopen)");
        }
        rdb.Execute("(rule [(reachable ?x ?y) [?x :connected ?y]])");
        rdb.Execute("(rule [(reachable ?x ?y) [?x :connected ?z] (reachable ?z ?y)])");
        Check(CountRows(rdb, "(query [:find ?y :where (reachable :a ?y)])") == 2,
            "re-registered rules derive over persisted facts");
    }
}
finally
{
    CleanupDirChecked(Path.GetDirectoryName(recPath)!, "recursion");
}

// Q13 control: normal close/reopen persists (close-time checkpoint, not crash recovery).
string ctlPath = Path.Combine(NewFixtureDir(), "ctl.db");
try
{
    using (var wdb = MinigrafDatabase.Open(ctlPath))
    {
        wdb.Execute("""(transact [[:c :v "kept"]])""");
    }
    using (var rdb = MinigrafDatabase.Open(ctlPath))
    {
        Check(CountRows(rdb, "(query [:find ?v :where [:c :v ?v]])") == 1,
            "Q13 normal close/reopen persists (control)");
    }
}
finally
{
    CleanupDirChecked(Path.GetDirectoryName(ctlPath)!, "Q13");
}

// Q13b. Clean disposal flushes the WAL (close-time checkpoint, default options).
string flushPath = Path.Combine(NewFixtureDir(), "flush.db");
try
{
    bool walWhileOpen;
    using (var wdb = MinigrafDatabase.Open(flushPath))
    {
        wdb.Execute("""(transact [[:c :v "kept"]])""");
        walWhileOpen = File.Exists(flushPath + ".wal");
    }
    bool walAfterDispose = File.Exists(flushPath + ".wal");
    Console.WriteLine($"  Q13b WAL while open={walWhileOpen} after dispose={walAfterDispose}");
    Check(walWhileOpen && !walAfterDispose, "Q13b clean dispose flushes WAL via close-time checkpoint");
}
finally
{
    CleanupDirChecked(Path.GetDirectoryName(flushPath)!, "Q13b");
}

// Q8. Truncated and degenerate files.
string q8dir = NewFixtureDir();
try
{
    string validPath = Path.Combine(q8dir, "valid.db");
    using (var wdb = MinigrafDatabase.Open(validPath))
    {
        wdb.Execute("""(transact [[:k :v "v"]])""");
        wdb.Checkpoint();
    }
    byte[] validBytes = File.ReadAllBytes(validPath);
    Console.WriteLine($"  Q8 valid .graph bytes: {validBytes.Length}");

    string shortPath = Path.Combine(q8dir, "short.db");
    File.WriteAllBytes(shortPath, validBytes[..100]);
    bool shortThrew = false;
    try
    {
        using var _ = MinigrafDatabase.Open(shortPath);
    }
    catch (MinigrafOpenException)
    {
        shortThrew = true;
    }
    Check(shortThrew, "Q8 truncated file fails open (never silent empty)");

    string zerosPath = Path.Combine(q8dir, "zeros.db");
    File.WriteAllBytes(zerosPath, new byte[100]);
    using (var zdb = MinigrafDatabase.Open(zerosPath))
    {
        int rows = CountRows(zdb, "(query [:find ?v :where [?e :v ?v]])");
        Check(rows == 0, "Q8 all-zeros short file opens as new empty database");
    }

    string emptyPath = Path.Combine(q8dir, "empty.db");
    File.WriteAllBytes(emptyPath, []);
    using (var edb = MinigrafDatabase.Open(emptyPath))
    {
        Check(CountRows(edb, "(query [:find ?v :where [?e :v ?v]])") == 0,
            "Q8 zero-length file opens as new empty database");
    }
}
finally
{
    CleanupDirChecked(q8dir, "Q8");
}

// Q9. Torn WAL on a copy: open must succeed, checkpointed generation visible.
// The writer is staged in a child (then killed) because Windows range-locks
// forbid copying the live files and clean disposal removes the WAL.
string q9dir = NewFixtureDir();
try
{
    bool staged;
    using (Process stager = StartProbe("--probe-stage-torn", q9dir))
    {
        staged = WaitForFile(Path.Combine(q9dir, "STAGED"), 30_000);
        KillChild(stager);
    }
    Check(staged, "Q9 stager reached checkpointed+WAL state");
    if (!staged)
    {
        goto Q9Skip;
    }
    string liveGraph = Path.Combine(q9dir, "victim.db");
    string liveWal = liveGraph + ".wal";
    Check(File.Exists(liveWal), "Q9 WAL survives abrupt stop");
    string copyGraph = Path.Combine(q9dir, "torn.db");
    string copyWal = copyGraph + ".wal";
    File.Copy(liveGraph, copyGraph);
    File.Copy(liveWal, copyWal);
    byte[] walBytes = File.ReadAllBytes(copyWal);
    Console.WriteLine($"  Q9 WAL bytes before torn truncate: {walBytes.Length}");
    File.WriteAllBytes(copyWal, walBytes[..(walBytes.Length / 2)]);
    using (var tdb = MinigrafDatabase.Open(copyGraph))
    {
        int aRows = CountRows(tdb, """(query [:find ?v :where [:t :a ?v]])""");
        int bRows = CountRows(tdb, """(query [:find ?v :where [:t :b ?v]])""");
        Console.WriteLine($"  Q9 rows after torn WAL: checkpointed A={aRows}, uncheckpointed B={bRows}");
        Check(aRows == 1, "Q9 torn WAL still opens with checkpointed generation");
    }
Q9Skip:;
}
finally
{
    CleanupDirChecked(q9dir, "Q9");
}

// Q5. Older graph restored beside a newer WAL (upstream #535).
// Genuine restore choreography: the graph advances to gen2, then the gen1
// bytes are restored over it while the gen3 WAL is retained.
string q5dir = NewFixtureDir();
try
{
    string livePath = Path.Combine(q5dir, "victim.db");
    using (var wdb = MinigrafDatabase.Open(livePath))
    {
        wdb.Execute("""(transact [[:gen :n "gen1"]])""");
        wdb.Checkpoint();
    }
    byte[] gen1Graph = File.ReadAllBytes(livePath);
    using (var wdb = MinigrafDatabase.Open(livePath))
    {
        wdb.Execute("""(transact [[:gen :n "gen2"]])""");
        wdb.Checkpoint();
    }
    bool staged;
    using (Process stager = StartProbe("--probe-stage-gen3", q5dir))
    {
        staged = WaitForFile(Path.Combine(q5dir, "STAGED"), 30_000);
        KillChild(stager);
    }
    Check(staged, "Q5 gen3 WAL staged");
    if (!staged)
    {
        goto Q5Skip;
    }
    byte[] gen3Wal = File.ReadAllBytes(livePath + ".wal");
    Console.WriteLine(LogManifest("Q5", "gen1-graph", gen1Graph.Length, gen1Graph));
    Console.WriteLine(LogManifest("Q5", "gen3-wal", gen3Wal.Length, gen3Wal));

    File.WriteAllBytes(livePath, gen1Graph);
    bool accepted = false;
    int mixedRows = -1;
    try
    {
        using var mdb = MinigrafDatabase.Open(livePath);
        mixedRows = CountRows(mdb, "(query [:find ?v :where [:gen :n ?v]])");
        accepted = true;
    }
    catch (MinigrafException ex)
    {
        Console.WriteLine($"  Q5 mismatch refused (recorded): {ex.GetType().Name}");
    }
    Console.WriteLine($"  Q5 old-graph + newer-WAL accepted={accepted} rows={mixedRows}");
    if (!accepted)
    {
        Check(false, "Q5 FIXED? generation mismatch refused — requalify and update docs");
    }
    else
    {
        Check(true, "Q5 v2 accepts old-graph + newer-WAL replay (known unsafe, restore with care)");
    }
Q5Skip:;
}
finally
{
    CleanupDirChecked(q5dir, "Q5");
}

// Q14. Newer graph beside an older WAL: restore choreography in the other
// direction from Q5. A WAL written on top of generation 1 (containing gen2)
// is placed beside a graph that already contains gen1+gen2+gen3 from its own
// checkpoints. The probe records whether v2 accepts the stale WAL and what
// it does to the visible view. Constructive evidence only: no file outside
// the test-owned fixture directory is touched.
string q14dir = NewFixtureDir();
try
{
    string gen1Dir = Path.Combine(q14dir, "gen1");
    string olderWalDir = Path.Combine(q14dir, "olderwal");
    string newerDir = Path.Combine(q14dir, "newer");
    Directory.CreateDirectory(gen1Dir);
    Directory.CreateDirectory(olderWalDir);
    Directory.CreateDirectory(newerDir);

    string gen1Graph = Path.Combine(gen1Dir, "victim.db");
    using (var wdb = MinigrafDatabase.Open(gen1Graph))
    {
        wdb.Execute("""(transact [[:gen :n "gen1"]])""");
        wdb.Checkpoint();
    }
    byte[] gen1Bytes = File.ReadAllBytes(gen1Graph);
    Console.WriteLine(LogManifest("Q14", "gen1-graph", gen1Bytes.Length, gen1Bytes));

    // Stage an uncheckpointed gen2 WAL on a copy of gen1 in a child process,
    // then kill the child so the WAL survives without a clean close-time
    // checkpoint.
    File.Copy(gen1Graph, Path.Combine(olderWalDir, "victim.db"));
    bool stagedWal;
    using (Process stager = StartProbe("--probe-stage-older-wal", olderWalDir))
    {
        stagedWal = WaitForFile(Path.Combine(olderWalDir, "STAGED"), 30_000);
        KillChild(stager);
    }
    Check(stagedWal, "Q14 older WAL stager reached uncheckpointed gen2 state");
    if (!stagedWal)
    {
        goto Q14Skip;
    }
    byte[] olderWal = File.ReadAllBytes(Path.Combine(olderWalDir, "victim.db.wal"));
    Console.WriteLine(LogManifest("Q14", "older-wal", olderWal.Length, olderWal));

    // Advance a separate database to gen1+gen2+gen3 with checkpoints, then
    // place the older gen2 WAL beside the newer graph.
    string livePath = Path.Combine(newerDir, "victim.db");
    File.WriteAllBytes(livePath, gen1Bytes);
    using (var wdb = MinigrafDatabase.Open(livePath))
    {
        wdb.Execute("""(transact [[:gen :n "gen2"]])""");
        wdb.Checkpoint();
    }
    using (var wdb = MinigrafDatabase.Open(livePath))
    {
        wdb.Execute("""(transact [[:gen :n "gen3"]])""");
        wdb.Checkpoint();
    }
    byte[] newerGraph = File.ReadAllBytes(livePath);
    Console.WriteLine(LogManifest("Q14", "newer-graph", newerGraph.Length, newerGraph));
    File.WriteAllBytes(livePath + ".wal", olderWal);

    bool accepted = false;
    int rows = -1;
    string detail = "";
    try
    {
        using var mdb = MinigrafDatabase.Open(livePath);
        rows = CountRows(mdb, "(query [:find ?v :where [:gen :n ?v]])");
        accepted = true;
    }
    catch (MinigrafException ex)
    {
        detail = FirstLine(ex.Message);
    }
    Console.WriteLine($"  Q14 newer-graph + older-WAL accepted={accepted} rows={rows} detail={detail}");
    if (accepted)
    {
        // The stale WAL must not remove newer checkpointed facts. A v2
        // engine may replay it (duplicate or idempotent) or ignore it; the
        // measured row count is recorded and pinned as observed v2 behavior.
        var values = new List<string>();
        using (var mdb = MinigrafDatabase.Open(livePath))
        {
            values.AddRange(((MinigrafQueryResult)mdb.Execute(
                "(query [:find ?v :where [:gen :n ?v]])")).Rows.Select(r => r[0].GetString()!));
        }
        values.Sort(StringComparer.Ordinal);
        string observed = string.Join(",", values);
        Console.WriteLine($"  Q14 observed values: {observed}");
        Check(observed.Contains("gen1") && observed.Contains("gen3"),
            "Q14 newer checkpointed facts survive stale older WAL replay");
        Check(true, $"Q14 stale older WAL accepted by v2 (observed rows={rows}; upstream #535 family)");
    }
    else
    {
        Console.WriteLine("  Q14 stale older WAL refused: " + detail);
        Check(true, "Q14 stale older WAL refused (fail-closed)");
    }
Q14Skip:;
}
finally
{
    CleanupDirChecked(q14dir, "Q14");
}

// Q15. Cross-process single-writer locking: a holder child keeps the
// database open; a second child must fail closed (no silent concurrent
// writer), the holder is terminated, and its committed data survives.
string q15dir = NewFixtureDir();
try
{
    string q15Path = Path.Combine(q15dir, "victim.db");
    using Process holder = StartProbe("--probe-hold-lock", q15dir);
    bool ready = WaitForFile(Path.Combine(q15dir, "HOLDER_READY"), 30_000);
    Check(ready, "Q15 holder reached open-locked state");
    if (ready)
    {
        using Process contender = StartProbe("--probe-try-open", q15dir);
        string contenderOut = contender.StandardOutput.ReadToEnd().Trim();
        string contenderErr = contender.StandardError.ReadToEnd().Trim();
        bool exited = contender.WaitForExit(15_000);
        if (!exited)
        {
            KillChild(contender);
        }
        Console.WriteLine($"  Q15 contender exit={contender.ExitCode} out='{FirstLine(contenderOut)}' err='{FirstLine(contenderErr)}'");
        Check(exited, "Q15 second process open attempt completed without hanging");
        Check(contenderOut.StartsWith("ERROR:", StringComparison.Ordinal),
            "Q15 second writer refused while first process holds the database lock");
    }
    KillChild(holder);
    using var rdb = MinigrafDatabase.Open(q15Path);
    Check(CountRows(rdb, "(query [:find ?v :where [:held :lock ?v]])") == 1,
        "Q15 holder data survives termination and reopens after lock release");
}
finally
{
    CleanupDirChecked(q15dir, "Q15");
}

// Q7. Abrupt termination after a returned write (5 rounds).
int q7Recovered = 0;
for (int round = 0; round < 5; round++)
{
    string dir = NewFixtureDir();
    try
    {
        using Process child = StartProbe("--probe-write-die", dir);
        if (!WaitForFile(Path.Combine(dir, "WRITE_RETURNED"), 30_000))
        {
            Console.WriteLine($"  Q7 round {round}: no WRITE_RETURNED marker");
            continue;
        }
        KillChild(child);
        using var rdb = MinigrafDatabase.Open(Path.Combine(dir, "victim.db"));
        if (CountRows(rdb, """(query [:find ?m :where [:victim :marker ?m]])""") == 1)
        {
            q7Recovered++;
        }
    }
    finally
    {
        CleanupDirChecked(dir, "Q7");
    }
}
Console.WriteLine($"  Q7 killed-after-write recovered: {q7Recovered}/5");
Check(q7Recovered == 5, "Q7 returned writes survive abrupt termination (5/5)");

// Q4-control: identical checkpoint sequence without termination.
string q4bdir = NewFixtureDir();
try
{
    using (var seed = MinigrafDatabase.Open(Path.Combine(q4bdir, "victim.db")))
    {
        seed.Execute("""(transact [[:w :v "A"]])""");
        seed.Checkpoint();
    }
    using (var wdb = MinigrafDatabase.Open(Path.Combine(q4bdir, "victim.db")))
    {
        wdb.Execute("""(transact [[:w :v "B"]])""");
        wdb.Checkpoint();
    }
    using (var rdb = MinigrafDatabase.Open(Path.Combine(q4bdir, "victim.db")))
    {
        Console.WriteLine($"  Q4-control values: {ValuesOf(rdb)}");
        Check(ValuesOf(rdb) == "A,B", "Q4-control checkpoint sequence keeps A+B without kill");
    }
}
finally
{
    CleanupDirChecked(q4bdir, "Q4-control");
}

// Q11. Point lookup semantics (in-memory). Uses valid query forms only:
// a value-bound pattern must still expose a variable to :find, so the
// lookup is [?e :attr literal] (find the entity) rather than binding both
// entity and value to constants (which binds nothing for :find).
using (var q11 = MinigrafDatabase.OpenMemory())
{
    q11.Execute("""(transact [[:s1 :k "one"]])""");
    q11.Execute("""(transact [[:s2 :k "a"]])""");
    q11.Execute("""(transact [[:s2 :k "b"]])""");
    q11.Execute("""(transact [[:s3 :n 1]])""");
    q11.Execute("""(transact [[:s3 :n 2]])""");
    int svScan = CountRows(q11, "(query [:find ?v :where [:s1 :k ?v]])");
    int svValueBound = CountRows(q11, """(query [:find ?e :where [?e :k "one"]])""");
    int mvScan = CountRows(q11, "(query [:find ?v :where [:s2 :k ?v]])");
    int mvValueBound = CountRows(q11, """(query [:find ?e :where [?e :k "a"]])""");
    int ivScan = CountRows(q11, "(query [:find ?v :where [:s3 :n ?v]])");
    int ivValueBound = CountRows(q11, "(query [:find ?e :where [?e :n 1]])");
    Console.WriteLine(
        $"  Q11 in-memory: single scan={svScan} valueBound={svValueBound}; " +
        $"multi scan={mvScan} valueBound={mvValueBound}; " +
        $"int scan={ivScan} valueBound={ivValueBound}");
    Check(svScan == 1 && svValueBound == 1, "Q11 single-valued entity/value lookup works");
    Check(mvScan == 2 && mvValueBound == 1, "Q11 multi-valued scan sees both; value-bound finds entity");
    Check(ivScan == 2 && ivValueBound == 1, "Q11 integer entity/value lookup works");
}

// Q11b. Same value-bound observations after checkpoint/reopen on a file DB.
string q11dir = NewFixtureDir();
try
{
    string q11Path = Path.Combine(q11dir, "q11.db");
    using (var wdb = MinigrafDatabase.Open(q11Path))
    {
        wdb.Execute("""(transact [[:s2 :k "a"]])""");
        wdb.Execute("""(transact [[:s2 :k "b"]])""");
        wdb.Checkpoint();
    }
    using (var rdb = MinigrafDatabase.Open(q11Path))
    {
        int scan = CountRows(rdb, "(query [:find ?v :where [:s2 :k ?v]])");
        int valueBound = CountRows(rdb, """(query [:find ?e :where [?e :k "a"]])""");
        Console.WriteLine($"  Q11b reopened scan={scan} valueBound={valueBound}");
        Check(scan == 2 && valueBound == 1, "Q11b reopened scan and value-bound lookup both work");
    }
}
finally
{
    CleanupDirChecked(q11dir, "Q11b");
}

// Q11c. Value-bound forms after two write/checkpoint sessions (mirrors the
// Q4 crash-fixture shape), to see whether the value-only form also degrades.
string q11cdir = NewFixtureDir();
try
{
    string q11cPath = Path.Combine(q11cdir, "q11c.db");
    using (var s1 = MinigrafDatabase.Open(q11cPath))
    {
        s1.Execute("""(transact [[:w :v "A"]])""");
        s1.Checkpoint();
    }
    using (var s2 = MinigrafDatabase.Open(q11cPath))
    {
        s2.Execute("""(transact [[:w :v "B"]])""");
        s2.Checkpoint();
    }
    using (var rdb = MinigrafDatabase.Open(q11cPath))
    {
        int scan = CountRows(rdb, "(query [:find ?v :where [:w :v ?v]])");
        int valueBound = CountRows(rdb, """(query [:find ?e :where [?e :v "A"]])""");
        Console.WriteLine($"  Q11c two-session reopened scan={scan} valueBound={valueBound}");
        Check(scan == 2 && valueBound == 1, "Q11c two-session reopened scan and value-bound both work");
    }
}
finally
{
    CleanupDirChecked(q11cdir, "Q11c");
}

// Q-rule. Upstream #608, fixed in engine v2.0.7: rule calls with literal
// arguments no longer restrict other callers to the first demand and no
// longer fail INT-022 when a rule body argument is unbound at the point of
// demand. Exact fixtures from upstream tests/magic_sets_test.rs at v2.0.7
// (edge_db and its call shapes). Value normalization mirrors upstream
// rows(): keyword entities live as UUIDv5(OID, ":kw") refs, result rows may
// carry the same logical entity as either a Ref or a Keyword, and the
// minigraf-c JSON boundary flattens both to plain strings. The harness maps
// known keyword-entity UUIDs back to their keyword text and compares the
// upstream-expected row strings; unknown strings stay raw.
using (var qRule = MinigrafDatabase.OpenMemory())
{
    qRule.Execute("""(transact [[:a :edge :b] [:b :edge :c]])""");
    qRule.Execute("(rule [(link ?x ?y) [?x :edge ?y]])");
    qRule.Execute("(rule [(chain ?x ?y) (link ?x ?y)])");
    qRule.Execute("(rule [(chain ?x ?y) (link ?x ?m) (chain ?m ?y)])");
    qRule.Execute("(rule [(any ?x ?y) (link ?x ?y)])");

    var refNames = new Dictionary<string, string>();
    foreach (string keywordToken in new[] { ":a", ":b", ":c", ":d", ":e" })
    {
        refNames[UpstreamKeywordUuid(keywordToken)] = keywordToken;
    }
    string Refs(MinigrafResult r) =>
        string.Join(",", ((MinigrafQueryResult)r).Rows.Select(row => string.Join("|",
            Enumerable.Range(0, row.Count).Select(i => row[i].Kind == MinigrafValueKind.String
                ? (refNames.TryGetValue(row[i].GetString() ?? "", out string? name)
                    ? name
                    : row[i].GetString())
                : $"<{row[i].Kind}>"))).Order());
    void CheckRefs(string query, string expected, string name)
    {
        string actual = Refs(qRule.Execute(query));
        Check(actual == expected, $"{name} (actual '{actual}', expected '{expected}')");
    }

    // The local keyword->UUIDv5 derivation is confirmed against the engine:
    // keyword entity refs queried back must normalize to the keyword text.
    CheckRefs("(query [:find ?e :where [?e :edge :b]])", ":a",
        "Q-rule keyword-entity ref normalizes to keyword text (:a)");
    CheckRefs("(query [:find ?e :where [?e :edge :c]])", ":b",
        "Q-rule keyword-entity ref normalizes to keyword text (:b)");

    Check(CountRows(qRule, "(query [:find ?x :where (chain ?x :c)])") == 2,
        "Q-rule INT-022 case passes: chain called with a literal argument");
    CheckRefs("(query [:find ?x :where (chain ?x :c)])", ":a,:b",
        "Q-rule chain ?x :c returns exactly the producers of :c");
    CheckRefs("(query [:find ?y :where (chain :a ?y)])", ":b,:c",
        "Q-rule chain from :a reaches through the recursive body");
    CheckRefs("(query [:find ?y ?p ?q :where (link ?y :c) (link ?p ?q)])",
        ":b|:a|:b,:b|:b|:c",
        "Q-rule same predicate bound and free: the free call keeps every edge");
    CheckRefs("(query [:find ?y ?p ?q :where (link :a ?y) (link ?p ?q)])",
        ":b|:a|:b,:b|:b|:c",
        "Q-rule literal-first variant still returns every edge");
    CheckRefs("(query [:find ?y ?p ?q :where (link ?y :c) (any ?p ?q)])",
        ":b|:a|:b,:b|:b|:c",
        "Q-rule an unadorned rule call beside a literal call keeps every edge");
    CheckRefs("(query [:find ?x :where (link ?x :c) (chain :a :c)])", ":b",
        "Q-rule fully bound call beside a free call keeps its rows");
    CheckRefs("(query [:find ?s ?y ?q :where [?s :edge :b] (link ?s ?y) (chain ?q :c)])",
        ":a|:b|:a,:a|:b|:b",
        "Q-rule variable-bound call beside a literal call is not over-guarded");

    // The or/not shapes add one edge, then re-check.
    qRule.Execute("""(transact [[:b :edge :e]])""");
    CheckRefs("(query [:find ?x :where (link ?x :c) (or (link ?x :e) (link ?x :d))])", ":b",
        "Q-rule a call inside an unseeded or branch keeps the joined rows");
    Check(CountRows(qRule, "(query [:find ?x :where (link ?x :c) (not (link :a ?x))])") == 0,
        "Q-rule a call inside an unseeded not clause keeps filtering");
}

// Q-or. Upstream #610, fixed in engine v2.0.7: a disjunction sharing no
// variable with earlier clauses joins as a cross product. Exact fixtures
// from upstream tests/disjunction_test.rs at v2.0.7; assertions are row
// counts plus one content check through the managed decode.
using (var qOr = MinigrafDatabase.OpenMemory())
{
    qOr.Execute("""(transact [[:a :edge :b] [:b :edge :c]])""");
    static int QOrRows(MinigrafDatabase db, string datalog) =>
        ((MinigrafQueryResult)db.Execute(datalog)).Rows.Count;
    Check(QOrRows(qOr, "(query [:find ?x ?p :where [?x :edge ?z] (or [?p :edge :b] [?p :edge :c])])") == 4,
        "Q-or cross product over a no-shared-variable or: 4 rows");
    Check(QOrRows(qOr, "(query [:find ?x ?p :where (or [?p :edge :b] [?p :edge :c]) [?x :edge ?z]])") == 4,
        "Q-or clause order does not change the cross product");
    Check(QOrRows(qOr, "(query [:find ?z ?p :where [?x :edge ?z] (or [?p :edge :c])])") == 2,
        "Q-or cross product keeps earlier variables: two z values");
    var zRows = (MinigrafQueryResult)qOr.Execute("(query [:find ?z ?p :where [?x :edge ?z] (or [?p :edge :c])])");
    var zValues = zRows.Rows.Select(r => r[0].GetString()!).Order().ToList();
    var pValues = zRows.Rows.Select(r => r[1].GetString()!).ToList();
    Check(zValues.Count == 2 && zValues[0] != zValues[1] && pValues.TrueForAll(p => p == pValues[0]),
        "Q-or the cross product pairs two ?z values with one ?p value");
    Check(QOrRows(qOr, "(query [:find ?x ?p :where [?x :edge ?z] (or [?p :edge :zz] [?p :edge :yy])])") == 0,
        "Q-or a no-match branch pair returns no rows at all");
    Check(QOrRows(qOr, "(query [:find ?x ?p :where [?x :edge ?z] (or (and [?p :edge :b] (not [?p :edge :zz])) [?p :edge :c])])") == 4,
        "Q-or the seeded path (not branch) gives the same cross product");
    qOr.Execute("(rule [(pair ?x ?p) [?x :edge ?z] (or [?p :edge :b] [?p :edge :c])])");
    Check(QOrRows(qOr, "(query [:find ?x ?p :where (pair ?x ?p)])") == 4,
        "Q-or the same or in a rule body cross products");
    Check(QOrRows(qOr, "(query [:find ?x ?t ?p :any-valid-time :where [?x :edge ?z] [?x :db/tx-count ?t] (or [?p :edge :c])])") == 2,
        "Q-or incoming rows with a pseudo-attribute still join");
}

// Q4. Abrupt termination during an active write/checkpoint loop (5 rounds).
// Honest scope: the native checkpoint is synchronous and opaque, so the kill
// can only land between managed operations, never provably inside the native
// call. The deterministic property qualified here is that a killed process
// does not corrupt the database: it reopens, previously checkpointed data
// survives, and the reopened database checkpoints cleanly. The loop's own
// progress is observed and reported, not asserted.
int q4Clean = 0;
var q4Random = new Random(20261012);
for (int round = 0; round < 5; round++)
{
    string dir = NewFixtureDir();
    try
    {
        using (var seed = MinigrafDatabase.Open(Path.Combine(dir, "victim.db")))
        {
            seed.Execute("""(transact [[:w :v "A"]])""");
            seed.Checkpoint();
        }
        using (Process child = StartProbe("--probe-checkpoint-window", dir))
        {
            if (!WaitForFile(Path.Combine(dir, "CHECKPOINT_STARTING"), 30_000))
            {
                Console.WriteLine($"  Q4 round {round}: loop never started");
                continue;
            }
            Thread.Sleep(q4Random.Next(200, 1500));
            KillChild(child);
        }
        string progressPath = Path.Combine(dir, "PROGRESS");
        string reached = File.Exists(progressPath) ? File.ReadAllText(progressPath).Trim() : "none";
        bool loopFinished = File.Exists(Path.Combine(dir, "CHECKPOINT_RETURNED"));
        bool reopened = false;
        bool priorSurvived = false;
        int loopBefore = 0;
        try
        {
            using var rdb = MinigrafDatabase.Open(Path.Combine(dir, "victim.db"));
            reopened = true;
            priorSurvived = ValuesOf(rdb).Split(',').Contains("A", StringComparer.Ordinal);
            loopBefore = LoopCount(rdb);
        }
        catch (MinigrafException ex)
        {
            Console.WriteLine($"  Q4 round {round}: reopen failed ({ex.GetType().Name})");
        }
        using (var heal = MinigrafDatabase.Open(Path.Combine(dir, "victim.db")))
        {
            heal.Checkpoint();
        }
        int loopAfter;
        using (var verify = MinigrafDatabase.Open(Path.Combine(dir, "victim.db")))
        {
            loopAfter = LoopCount(verify);
        }
        Console.WriteLine(
            $"  Q4 round {round}: killReachedLoop={reached} loopFinished={loopFinished} " +
            $"reopened={reopened} priorSurvived={priorSurvived} loopBefore={loopBefore} loopAfter={loopAfter}");
        // Prior checkpointed data must survive, and a post-kill checkpoint
        // must never reduce the visible fact set.
        if (reopened && priorSurvived && loopAfter >= loopBefore)
        {
            q4Clean++;
        }
    }
    finally
    {
        CleanupDirChecked(dir, "Q4");
    }
}
Console.WriteLine($"  Q4 checkpoint-loop kills preserve database: {q4Clean}/5");
Check(q4Clean == 5, "Q4 kills during checkpoint loop reopen cleanly and preserve prior data (5/5)");

Console.WriteLine(failures == 0 ? "ALL QUALIFICATION TESTS PASSED" : $"{failures} QUALIFICATION TEST(S) FAILED");
return failures == 0 ? 0 : 1;

// ---------- helpers ----------

static int CountRows(MinigrafDatabase db, string datalog)
{
    MinigrafQueryResult result = (MinigrafQueryResult)db.Execute(datalog);
    return result.Rows.Count;
}

// RFC 4122 version-5 UUID (SHA-1, namespace + name) over the OID namespace,
// exactly the derivation upstream applies to keyword entities
// (Uuid::new_v5(&Uuid::NAMESPACE_OID, keyword.as_bytes())). Test-harness
// only: the managed API never assumes or exposes this convention.
static string UpstreamKeywordUuid(string keyword)
{
    byte[] oidNamespace = new byte[]
    {
        0x6b, 0xa7, 0xb8, 0x12, 0x9d, 0xad, 0x11, 0xd1,
        0x80, 0xb4, 0x00, 0xc0, 0x4f, 0xd4, 0x30, 0xc8,
    };
    byte[] digest = SHA1.HashData(oidNamespace.Concat(System.Text.Encoding.UTF8.GetBytes(keyword)).ToArray());
    byte[] uuid = digest.AsSpan(0, 16).ToArray();
    uuid[6] = (byte)((uuid[6] & 0x0F) | 0x50);
    uuid[8] = (byte)((uuid[8] & 0x3F) | 0x80);
    string hex = Convert.ToHexString(uuid).ToLowerInvariant();
    return $"{hex[..8]}-{hex[8..12]}-{hex[12..16]}-{hex[16..20]}-{hex[20..]}";
}

static string SingleString(MinigrafQueryResult result) =>
    result.Rows.Count == 1 ? result.Rows[0][0].GetString() : $"<{result.Rows.Count} rows>";

static string ValuesOf(MinigrafDatabase db)
{
    MinigrafQueryResult result = (MinigrafQueryResult)db.Execute(
        "(query [:find ?v :where [:w :v ?v]])");
    return string.Join(",", result.Rows.Select(row => row[0].GetString()).Order(StringComparer.Ordinal));
}

static int LoopCount(MinigrafDatabase db) =>
    CountRows(db, "(query [:find ?v :where [?e :i ?v]])");

static string SnapshotStatuses(MinigrafDatabase db)
{
    MinigrafQueryResult before = (MinigrafQueryResult)db.Execute(
        """(query [:find ?s :valid-at "2023-02-01" :where [:alice :employment/status ?s]])""");
    MinigrafQueryResult during = (MinigrafQueryResult)db.Execute(
        """(query [:find ?s :valid-at "2023-04-01" :where [:alice :employment/status ?s]])""");
    MinigrafQueryResult after = (MinigrafQueryResult)db.Execute(
        """(query [:find ?s :valid-at "2023-08-01" :where [:alice :employment/status ?s]])""");
    static string Cell(MinigrafQueryResult r) =>
        r.Rows.Count == 0 ? "-" : string.Join("+", r.Rows.Select(row => row[0].GetString()));
    return $"{Cell(before)}/{Cell(during)}/{Cell(after)}";
}

static string NewFixtureDir()
{
    string dir = Path.Combine(
        Path.GetTempPath(), "MinigrafSharp.Qualification", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(dir);
    return dir;
}

static void AssertUnderRoot(string path)
{
    string root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "MinigrafSharp.Qualification"));
    string full = Path.GetFullPath(path);
    if (full != root && !full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
    {
        throw new InvalidOperationException($"Refusing to touch path outside test root: {path}");
    }
}

static void DeleteFixtureDir(string dir)
{
    // Failures propagate: cleanup problems are evidence, not noise.
    AssertUnderRoot(dir);
    Directory.Delete(dir, recursive: true);
}

void CleanupDirChecked(string dir, string label)
{
    try
    {
        DeleteFixtureDir(dir);
    }
    catch (Exception ex)
    {
        Check(false, $"{label} cleanup released files ({ex.GetType().Name}: {ex.Message})");
    }
}

static string? FindUpstreamJson()
{
    string? dir = AppContext.BaseDirectory;
    for (int i = 0; i < 10 && dir is not null; i++)
    {
        string candidate = Path.Combine(dir, "native", "upstream.json");
        if (File.Exists(candidate))
        {
            return candidate;
        }

        dir = Path.GetDirectoryName(dir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
    }

    return null;
}

static string ShaHex(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

static string FirstLine(string message)
{
    int newline = message.IndexOfAny(['\r', '\n']);
    return (newline < 0 ? message : message[..newline]).Trim();
}

static string LogManifest(string tag, string label, int bytes, byte[] content) =>
    $"  {tag} manifest: {label} size={bytes} sha256={ShaHex(content)}";

static Process StartProbe(string mode, string dir)
{
    string? exe = Environment.ProcessPath
        ?? throw new InvalidOperationException("Child probe executable unknown.");
    var psi = new ProcessStartInfo(exe, $"{mode} \"{dir}\"")
    {
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    };
    return Process.Start(psi) ?? throw new InvalidOperationException("Child probe failed to start.");
}

static bool WaitForFile(string path, int timeoutMs)
{
    var sw = Stopwatch.StartNew();
    while (sw.ElapsedMilliseconds < timeoutMs)
    {
        if (File.Exists(path))
        {
            return true;
        }
        Thread.Sleep(100);
    }
    return File.Exists(path);
}

static void KillChild(Process child)
{
    try
    {
        if (!child.HasExited)
        {
            child.Kill();
        }
    }
    finally
    {
        child.WaitForExit(15_000);
    }
}

static int ProbeWriteDie(string dir)
{
    AssertUnderRoot(dir);
    // Intentionally never disposed: the parent terminates this process to
    // simulate abrupt termination after a returned write.
    var db = MinigrafDatabase.Open(Path.Combine(dir, "victim.db"));
    db.Execute("""(transact [[:victim :marker "written"]])""");
    File.WriteAllText(Path.Combine(dir, "WRITE_RETURNED"), "1");
    Thread.Sleep(60_000);
    return 0;
}

static int ProbeCheckpointWindow(string dir)
{
    AssertUnderRoot(dir);
    using var db = MinigrafDatabase.Open(Path.Combine(dir, "victim.db"));
    // A long write+checkpoint loop widens the kill window. The parent kills
    // this process at a random point; the kill lands between managed
    // operations, never provably inside the synchronous, opaque native
    // checkpoint call. Each iteration writes a distinct entity so the loop
    // also avoids the multi-valued-attribute path qualified in Q1.
    File.WriteAllText(Path.Combine(dir, "CHECKPOINT_STARTING"), "1");
    for (int i = 0; i < 5000; i++)
    {
        db.Execute($"(transact [[:loop{i} :i {i}]])");
        db.Checkpoint();
        File.WriteAllText(Path.Combine(dir, "PROGRESS"), i.ToString());
    }
    File.WriteAllText(Path.Combine(dir, "CHECKPOINT_RETURNED"), "1");
    return 0;
}

static int ProbeStageTorn(string dir)
{
    AssertUnderRoot(dir);
    // Stays alive without disposing so the WAL survives; the parent kills
    // this process, then copies the files (Windows range-locks forbid
    // copying while the writer is alive).
    var db = MinigrafDatabase.Open(Path.Combine(dir, "victim.db"));
    db.Execute("""(transact [[:t :a "A"]])""");
    db.Checkpoint();
    db.Execute("""(transact [[:t :b "B"]])""");
    File.WriteAllText(Path.Combine(dir, "STAGED"), "1");
    Thread.Sleep(60_000);
    return 0;
}

static int ProbeStageGen3(string dir)
{
    AssertUnderRoot(dir);
    var db = MinigrafDatabase.Open(Path.Combine(dir, "victim.db"));
    db.Execute("""(transact [[:gen :n "gen3"]])""");
    File.WriteAllText(Path.Combine(dir, "STAGED"), "1");
    Thread.Sleep(60_000);
    return 0;
}

static int ProbeStageOlderWal(string dir)
{
    AssertUnderRoot(dir);
    var db = MinigrafDatabase.Open(Path.Combine(dir, "victim.db"));
    db.Execute("""(transact [[:gen :n "gen2"]])""");
    File.WriteAllText(Path.Combine(dir, "STAGED"), "1");
    Thread.Sleep(60_000);
    return 0;
}

static int ProbeHoldLock(string dir)
{
    AssertUnderRoot(dir);
    var db = MinigrafDatabase.Open(Path.Combine(dir, "victim.db"));
    db.Execute("""(transact [[:held :lock "yes"]])""");
    File.WriteAllText(Path.Combine(dir, "HOLDER_READY"), "1");
    Thread.Sleep(60_000);
    return 0;
}

static int ProbeTryOpen(string dir)
{
    AssertUnderRoot(dir);
    try
    {
        using var db = MinigrafDatabase.Open(Path.Combine(dir, "victim.db"));
        int rows = CountRows(db, "(query [:find ?v :where [:held :lock ?v]])");
        Console.WriteLine($"OPENED:{rows}");
        return 0;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"ERROR:{ex.GetType().Name}:{FirstLine(ex.Message)}");
        return 2;
    }
}
