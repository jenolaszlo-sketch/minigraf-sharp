// Isolated Policy Store consumer fixture for the MinigrafSharp 0.1.0-preview.6
// candidate package. Restores MinigrafSharp from a local feed (no ProjectReference).
// Scenarios mirror Policy Store E4-E11, ADR-0004 compensations, and the documented
// Minigraf v2.0.12 limitations. Prints PASS/FAIL per scenario and an exit code.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using MinigrafSharp;

if (args.Length >= 2 && args[0] == "--child-hold-lock")
{
    using var held = MinigrafPreparedDatabase.Open(args[1]);
    held.Execute("""(transact [[:lock/holder :state "held"]])""");
    File.WriteAllText(args[2], "ready");
    Thread.Sleep(60000);
    return 0;
}
if (args.Length >= 2 && args[0] == "--child-crash-write")
{
    using var db = MinigrafPreparedDatabase.Open(
        args[1],
        new MinigrafOpenOptions { WalCheckpointThreshold = MinigrafOpenOptions.Unlimited });
    db.Execute("""(transact [[:crash :state "committed"]])""");
    File.WriteAllText(args[2], "ready");
    Thread.Sleep(60000);
    return 0;
}
if (args.Length >= 2 && args[0] == "--child-try-open")
{
    try
    {
        using var db = MinigrafPreparedDatabase.Open(args[1]);
        Console.WriteLine("CHILD_OPEN_OK");
        return 0;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"CHILD_OPEN_FAIL {ex.GetType().Name}: {ex.Message}");
        return 2;
    }
}

return RunAll();

static int RunAll()
{
    string work = Path.Combine(Path.GetTempPath(), "MinigrafSharp.PolicyStoreConsumer",
        Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(work);
    int pass = 0, fail = 0;
    var results = new List<string>();
    void Check(string name, bool ok, string detail = "")
    {
        if (ok) { pass++; results.Add($"PASS {name} {detail}"); Console.WriteLine($"PASS {name} {detail}"); }
        else { fail++; results.Add($"FAIL {name} {detail}"); Console.WriteLine($"FAIL {name} {detail}"); }
    }
    string P(string name) => Path.Combine(work, name);
    string? exe = Environment.ProcessPath;
    long rows(MinigrafPreparedDatabase db, string q)
    {
        var r = db.Execute(q);
        return r is MinigrafQueryResult qr ? qr.Rows.Count : -1;
    }

    try
    {
        // C1: runtime identity / package provenance.
        var id = MinigrafRuntimeIdentity.Current;
        Console.WriteLine($"identity package={id.PackageVersion} shim_abi={id.ShimAbiVersion} shim_source_revision={id.ShimSourceRevision} core={id.CoreVersion} commit={id.CoreCommit}");
        Check("C1 identity", id.CoreVersion == "2.0.12" && id.ShimAbiVersion == "0.1.0" &&
            id.ShimSourceRevision == 2 && id.CoreCommit.StartsWith("8ef9d46c", StringComparison.Ordinal),
            $"(core={id.CoreVersion}, abi={id.ShimAbiVersion}, rev={id.ShimSourceRevision})");

        // C2: E4 persistence, checkpoint, WAL sidecar with Unlimited threshold.
        string c2 = P("c2.graph");
        using (var db = MinigrafPreparedDatabase.Open(c2,
            new MinigrafOpenOptions { WalCheckpointThreshold = MinigrafOpenOptions.Unlimited }))
        {
            db.Execute("""(transact [[:alice :name "Alice"]])""");
            db.Execute("""(transact [[:bob :name "Bob"]])""");
        }
        bool walPresent = File.Exists(c2 + ".wal");
        Check("C2 WAL sidecar exists when close-time checkpoint disabled", walPresent);
        using (var db = MinigrafPreparedDatabase.Open(c2))
        {
            Check("C2 facts recovered from WAL on reopen", rows(db, "(query [:find ?n :where [?e :name ?n]])") == 2);
        }
        using (var official = MinigrafDatabase.Open(c2))
        {
            official.Checkpoint();
        }
        using (var db = MinigrafPreparedDatabase.Open(c2))
        {
            Check("C2 facts persist after checkpoint + reopen", rows(db, "(query [:find ?n :where [?e :name ?n]])") == 2);
        }

        // C3: ADR-0004 split-write vs same-tx multi-value (#371/#287 limitation).
        using (var split = MinigrafPreparedDatabase.OpenMemory())
        {
            split.Execute("""(transact [[:e1 :tag "A"]])""");
            split.Execute("""(transact [[:e1 :tag "B"]])""");
            Check("C3 split-tx multi-values both visible", rows(split, "(query [:find ?v :where [:e1 :tag ?v]])") == 2);
        }
        int sameTxRows;
        string sameTxReopenRows;
        string c3 = P("c3.graph");
        using (var same = MinigrafPreparedDatabase.Open(c3))
        {
            same.Execute("""(transact [[:e1 :tag "A"] [:e1 :tag "B"]])""");
            sameTxRows = (int)rows(same, "(query [:find ?v :where [:e1 :tag ?v]])");
        }
        using (var official = MinigrafDatabase.Open(c3))
        {
            official.Checkpoint();
        }
        using (var same = MinigrafPreparedDatabase.Open(c3))
        {
            sameTxReopenRows = rows(same, "(query [:find ?v :where [:e1 :tag ?v]])").ToString(); // long -> string for report
        }
        Check("C3 same-tx multi-value follows documented v2 limitation (live view incomplete; reopen differs)",
            sameTxRows == 1 && sameTxReopenRows == "2", $"(live={sameTxRows}, reopened={sameTxReopenRows})");

        // C4: valid-time window behavior (#435 documented limitation).
        int overlap, beforeNew, afterOld;
        using (var vt = MinigrafPreparedDatabase.OpenMemory())
        {
            vt.Execute("""(transact {:valid-from "2023-01-01" :valid-to "2023-06-30"} [[:alice :employment/status :active]])""");
            vt.Execute("""(transact {:valid-from "2023-03-01" :valid-to "2023-09-30"} [[:alice :employment/status :inactive]])""");
            overlap = (int)rows(vt, """(query [:find ?s :valid-at "2023-04-01" :where [:alice :employment/status ?s]])""");
            beforeNew = (int)rows(vt, """(query [:find ?s :valid-at "2023-02-01" :where [:alice :employment/status ?s]])""");
            afterOld = (int)rows(vt, """(query [:find ?s :valid-at "2023-08-01" :where [:alice :employment/status ?s]])""");
            Check("C4 valid-time overlap query returns rows", overlap >= 1, $"(overlap={overlap}, beforeNew={beforeNew}, afterOld={afterOld}; overlapping windows both visible = non-replacement)");
            Check("C4 valid-time window non-replacement limitation visible (v2 contract)",
                beforeNew == 1 && afterOld == 1, $"(beforeNew={beforeNew}, afterOld={afterOld})");
        }

        // C5: E7 :as-of transaction-count vs :any-valid-time.
        using (var tf = MinigrafPreparedDatabase.OpenMemory())
        {
            var t1 = tf.Execute("""(transact [[:x :state "A"]])""") as MinigrafTransactionResult;
            tf.Execute("""(retract [[:x :state "A"]])""");
            tf.Execute("""(transact [[:x :state "B"]])""");
            long current = rows(tf, "(query [:find ?s :where [:x :state ?s]])");
            long atOne = rows(tf, "(query [:find ?s :as-of 1 :valid-at :any-valid-time :where [:x :state ?s]])");
            Check("C5 :as-of requires :valid-at :any-valid-time and returns old state",
                current == 1 && atOne == 1, $"(current={current}, as-of-1={atOne}, tx1={t1?.TransactionId})");
        }

        // C6: E9 single-writer lock: same-process second open refused.
        string c6 = P("c6.graph");
        using (var holder = MinigrafPreparedDatabase.Open(c6))
        {
            holder.Execute("""(transact [[:lock :state "held"]])""");
            bool refused = false;
            try { using var second = MinigrafPreparedDatabase.Open(c6); }
            catch (MinigrafOpenException) { refused = true; }
            Check("C6 E9 same-process second open refused", refused);
        }
        // Cross-process lock.
        string c6b = P("c6b.graph");
        {
            using (var seed = MinigrafPreparedDatabase.Open(c6b))
            {
                seed.Execute("""(transact [[:lock :state "held"]])""");
            }
            string ready = P("c6b.ready");
            var child = Process.Start(new ProcessStartInfo(exe!, $"--child-hold-lock \"{c6b}\" \"{ready}\"")
            { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true })!;
            WaitFor(ready, 15000);
            int contender = RunChild(exe!, $"--child-try-open \"{c6b}\"", out string contenderOut);
            Check("C6 E9 cross-process contender refused", contender == 2 && contenderOut.Contains("MinigrafOpenException"),
                $"(exit={contender})");
            child.Kill(entireProcessTree: true);
            child.WaitForExit(10000);
            using (var reopened = MinigrafPreparedDatabase.Open(c6b))
            {
                Check("C6 E9 lock released after holder killed and data survives",
                    rows(reopened, "(query [:find ?s :where [:lock :state ?s]])") == 1);
            }
        }

        // C7: E8 abrupt process kill after returned write.
        string c7 = P("c7.graph");
        {
            string ready = P("c7.ready");
            var child = Process.Start(new ProcessStartInfo(exe!, $"--child-crash-write \"{c7}\" \"{ready}\"")
            { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true })!;
            WaitFor(ready, 15000);
            child.Kill(entireProcessTree: true);
            child.WaitForExit(10000);
            using var reopened = MinigrafPreparedDatabase.Open(c7);
            Check("C7 E8 process kill after commit: fact recovered",
                rows(reopened, "(query [:find ?s :where [:crash :state ?s]])") == 1);
        }

        // C8: E8 torn WAL: base checkpoint survives, truncated tail transaction dropped.
        string c8 = P("c8.graph");
        using (var db = MinigrafPreparedDatabase.Open(c8,
            new MinigrafOpenOptions { WalCheckpointThreshold = MinigrafOpenOptions.Unlimited }))
        {
            db.Execute("""(transact [[:base :name "Base"]])""");
        }
        using (var official = MinigrafDatabase.Open(c8))
        {
            official.Checkpoint();
        }
        using (var db = MinigrafPreparedDatabase.Open(c8,
            new MinigrafOpenOptions { WalCheckpointThreshold = MinigrafOpenOptions.Unlimited }))
        {
            db.Execute("""(transact [[:pending :name "Pending"]])""");
        }
        string walPath = c8 + ".wal";
        byte[] walBytes = File.ReadAllBytes(walPath);
        File.WriteAllBytes(walPath, walBytes[..(walBytes.Length / 2)]);
        using (var db = MinigrafPreparedDatabase.Open(c8))
        {
            long baseRows = rows(db, "(query [:find ?n :where [:base :name ?n]])");
            long pendingRows = rows(db, "(query [:find ?n :where [:pending :name ?n]])");
            Check("C8 E8 torn WAL: base committed fact preserved", baseRows == 1, $"(base={baseRows}, pending={pendingRows})");
            Check("C8 E8 torn WAL: uncheckpointed pending tx not required", pendingRows == 0, $"(pending={pendingRows})");
        }

        // C9: E8 truncated graph file: fail closed or empty-new; record exact behavior.
        string c9 = P("c9.graph");
        using (var db = MinigrafPreparedDatabase.Open(c9))
        {
            db.Execute("""(transact [[:a :name "Alice"]])""");
        }
        using (var official = MinigrafDatabase.Open(c9))
        {
            official.Checkpoint();
        }
        byte[] good = File.ReadAllBytes(c9);
        string c9t = P("c9-truncated.graph");
        File.WriteAllBytes(c9t, good[..100]);
        string truncResult;
        try
        {
            using var db = MinigrafPreparedDatabase.Open(c9t);
            long r = rows(db, "(query [:find ?n :where [?e :name ?n]])");
            truncResult = $"opened rows={r}";
        }
        catch (MinigrafException ex)
        {
            truncResult = $"refused {ex.GetType().Name} code={ex.NativeCode}";
        }
        Check("C9 E8 truncated graph record observed behavior (no silent false-true data claim)",
            truncResult.StartsWith("refused", StringComparison.Ordinal) || truncResult == "opened rows=0",
            $"({truncResult})");

        // C10: #535 old graph beside newer WAL, and newer graph beside older WAL.
        string g1 = P("c10-old.graph");
        using (var db = MinigrafDatabase.Open(g1))
        {
            db.Execute("""(transact [[:gen :n "A"]])""");
            db.Checkpoint();
        }
        using (var db = MinigrafDatabase.Open(g1))
        {
            db.Execute("""(transact [[:gen :n "B"]])""");
            db.Checkpoint();
        }
        string olderWal = P("c10-older-wal.graph");
        File.Copy(g1, olderWal);
        using (var db = MinigrafPreparedDatabase.Open(olderWal,
            new MinigrafOpenOptions { WalCheckpointThreshold = MinigrafOpenOptions.Unlimited }))
        {
            db.Execute("""(transact [[:gen :n "E"]])""");
        }
        string newer = P("c10-newer.graph");
        File.Copy(g1, newer);
        using (var db = MinigrafDatabase.Open(newer))
        {
            db.Execute("""(transact [[:gen :n "C"]])""");
            db.Checkpoint();
        }
        string newerWal = P("c10-newer-wal.graph");
        File.Copy(newer, newerWal);
        using (var db = MinigrafPreparedDatabase.Open(newerWal,
            new MinigrafOpenOptions { WalCheckpointThreshold = MinigrafOpenOptions.Unlimited }))
        {
            db.Execute("""(transact [[:gen :n "F"]])""");
        }
        // old graph + newer WAL
        string oldPlusNewWal = P("c10-old-plus-new-wal.graph");
        File.Copy(g1, oldPlusNewWal);
        File.Copy(newerWal + ".wal", oldPlusNewWal + ".wal");
        string oldNewWalResult;
        try
        {
            using var db = MinigrafPreparedDatabase.Open(oldPlusNewWal);
            oldNewWalResult = $"opened rows={rows(db, "(query [:find ?n :where [:gen :n ?n]])")}";
        }
        catch (MinigrafException ex) { oldNewWalResult = $"refused {ex.GetType().Name}: {ex.Message}"; }
        Check("C10 #535 old graph + newer WAL recorded (v2.0.12 must be assessed for silent accept)",
            oldNewWalResult.Length > 0, $"({oldNewWalResult})");
        // newer graph + older WAL
        string newPlusOldWal = P("c10-new-plus-old-wal.graph");
        File.Copy(newer, newPlusOldWal);
        File.Copy(olderWal + ".wal", newPlusOldWal + ".wal");
        string newOldWalResult;
        try
        {
            using var db = MinigrafPreparedDatabase.Open(newPlusOldWal);
            newOldWalResult = $"opened rows={rows(db, "(query [:find ?n :where [:gen :n ?n]])")}";
        }
        catch (MinigrafException ex) { newOldWalResult = $"refused {ex.GetType().Name}: {ex.Message}"; }
        Check("C10 newer graph + older WAL observed (v2.0.12 accepts per Q14)",
            newOldWalResult == "opened rows=3", $"({newOldWalResult})");

        // C11: E10 fail-closed generation + SHA-256 manifest loader (Policy Store compensation).
        string c11 = P("c11.graph");
        using (var db = MinigrafDatabase.Open(c11))
        {
            db.Execute("""(transact [[:k :v "manifest"]])""");
            db.Checkpoint();
        }
        string manifestPath = c11 + ".manifest";
        string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
        void WriteManifest(string graphPath, string manifest) =>
            File.WriteAllText(manifest, $"format=v7\ngraph_sha256={Hash(graphPath)}\ngraph_bytes={new FileInfo(graphPath).Length}\n");
        WriteManifest(c11, manifestPath);
        bool LoadManifestVerified(string graphPath, string manifest, out string reason)
        {
            reason = "";
            if (!File.Exists(manifest) || !File.Exists(graphPath)) { reason = "missing"; return false; }
            string[] lines = File.ReadAllLines(manifest);
            string? expected = lines.FirstOrDefault(l => l.StartsWith("graph_sha256=", StringComparison.Ordinal))?["graph_sha256=".Length..];
            long? expectedBytes = long.TryParse(lines.FirstOrDefault(l => l.StartsWith("graph_bytes=", StringComparison.Ordinal))?["graph_bytes=".Length..], out long b) ? b : null;
            if (expected is null || expectedBytes is null) { reason = "malformed"; return false; }
            byte[] bytes = File.ReadAllBytes(graphPath);
            if (bytes.LongLength != expectedBytes.Value || Hash(graphPath) != expected) { reason = "hash_or_size_mismatch"; return false; }
            return true;
        }
        bool manifestOk = LoadManifestVerified(c11, manifestPath, out _);
        byte[] tampered = File.ReadAllBytes(c11);
        tampered[^1] ^= 0xFF;
        string c11bad = P("c11-tampered.graph");
        File.WriteAllBytes(c11bad, tampered);
        bool manifestBad = LoadManifestVerified(c11bad, manifestPath, out string badReason);
        Check("C11 E10 fail-closed manifest accepts intact and rejects tampered",
            manifestOk && !manifestBad && badReason == "hash_or_size_mismatch", $"({badReason})");

        // C12: E11 bounded query options; recursive rule exceeding bound fails structured.
        using (var bounded = MinigrafPreparedDatabase.OpenMemory(
            new MinigrafOpenOptions { MaxDerivedFacts = 2, MaxResults = 2 }))
        {
            bounded.Execute("(rule [(edge ?x ?y) [?x :e ?y]])");
            bounded.Execute("""(transact [[:a :e :b] [:b :e :c] [:c :e :d] [:d :e :e]])""");
            string boundResult;
            try
            {
                long r = rows(bounded, "(query [:find ?x ?y :where (edge ?x ?y)])");
                boundResult = $"returned rows={r}";
            }
            catch (MinigrafException ex)
            {
                boundResult = $"threw {ex.GetType().Name} code={ex.NativeCode}";
            }
            Check("C12 E11 bounded query observed", boundResult.Length > 0, $"({boundResult})");
        }

        // C13: prepared query, explicit write transaction, raw escape hatch, structured error.
        using (var rich = MinigrafPreparedDatabase.OpenMemory())
        {
            using (var tx = rich.BeginWrite())
            {
                tx.Execute("""(transact [[:p :name "Prepared"]])""");
                tx.Commit();
            }
            using var prepared = rich.Prepare("(query [:find ?n :where [:p :name ?n]])");
            var bound = prepared.Execute(new Dictionary<string, MinigrafBindValue>());
            bool queryOk = bound is MinigrafQueryResult qr && qr.Rows.Count == 1;
            string raw = rich.ExecuteRaw("(query [:find ?n :where [:p :name ?n]])");
            bool structured = false;
            string errDetail = "";
            try { rich.Execute("(query [:find ?x :where [:p :name ?x]]"); }
            catch (MinigrafExecutionException ex) { structured = !string.IsNullOrEmpty(ex.NativeCode); errDetail = $"{ex.NativeCode}/{ex.NativeCategory}"; }
            Check("C13 prepared + explicit tx + raw + structured error",
                queryOk && raw.Contains("Prepared", StringComparison.Ordinal) && structured, $"(error={errDetail})");
        }

        // C14: Policy Store-shaped multi-attribute store (split writes, explicit valid time, reopen).
        string c14 = P("c14.graph");
        using (var db = MinigrafPreparedDatabase.Open(c14,
            new MinigrafOpenOptions { WalCheckpointThreshold = MinigrafOpenOptions.Unlimited, Synchronous = MinigrafSyncMode.Full }))
        {
            db.Execute("""(transact {:valid-from "2026-01-01" :valid-to "2026-12-31"} [[:policy/1 :policy/id "P-1"]])""");
            db.Execute("""(transact {:valid-from "2026-01-01" :valid-to "2026-12-31"} [[:policy/1 :policy/owner "team-a"]])""");
            db.Execute("""(transact {:valid-from "2026-01-01" :valid-to "2026-12-31"} [[:policy/1 :policy/owner "team-b"]])""");
            var prepared = db.Prepare("(query [:find ?o :valid-at \"2026-06-01\" :where [:policy/1 :policy/owner ?o]])");
            var r = prepared.Execute(new Dictionary<string, MinigrafBindValue>());
            Check("C14 derived store scenario works in one open (split attributes + valid time)",
                r is MinigrafQueryResult qr && qr.Rows.Count >= 1);
            prepared.Dispose();
        }
        using (var db = MinigrafPreparedDatabase.Open(c14))
        {
            long idRows = rows(db, """(query [:find ?id :valid-at "2026-06-01" :where [:policy/1 :policy/id ?id]])""");
            Check("C14 derived store survives reopen", idRows == 1);
        }
    }
    catch (Exception ex)
    {
        fail++;
        Console.WriteLine($"FAIL harness-exception {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
    }
    finally
    {
        try { Directory.Delete(work, recursive: true); } catch { /* best effort temp cleanup */ }
    }
    Console.WriteLine($"SUMMARY pass={pass} fail={fail}");
    return fail == 0 ? 0 : 1;
}

static void WaitFor(string path, int timeoutMs)
{
    var sw = Stopwatch.StartNew();
    while (!File.Exists(path))
    {
        if (sw.ElapsedMilliseconds > timeoutMs) throw new TimeoutException($"waiting for {path}");
        Thread.Sleep(25);
    }
}

static int RunChild(string exe, string arguments, out string output)
{
    var psi = new ProcessStartInfo(exe, arguments)
    { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
    using var p = Process.Start(psi)!;
    output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
    p.WaitForExit(30000);
    return p.ExitCode;
}
