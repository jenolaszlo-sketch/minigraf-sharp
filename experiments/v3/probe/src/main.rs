//! Track B experimental probes against minigraf 3.0.0-alpha (format v8).
//! Destructive file operations happen only under caller-supplied work dirs.
use minigraf::{FactFilter, Minigraf, OpenOptions, QueryResult, Value};
use std::env;
use std::fs;
use std::path::{Path, PathBuf};
use std::process::{Command, Stdio};
use std::thread;
use std::time::Duration;

fn main() {
    let args: Vec<String> = env::args().collect();
    let mode = args.get(1).map(String::as_str).unwrap_or("");
    match mode {
        "migrate" => migrate(Path::new(&args[2]), Path::new(&args[3]), &args[4]),
        "fixes" => fixes(Path::new(&args[2])),
        "stalewal" => stalewal(Path::new(&args[2])),
        "kill" => kill_probes(Path::new(&args[2])),
        "edge" => edge(Path::new(&args[2])),
        "factlog" => factlog(Path::new(&args[2])),
        "lock" => lock_probes(Path::new(&args[2])),
        "child-kill-after-write" => child_kill_after_write(Path::new(&args[2]), Path::new(&args[3])),
        "child-checkpoint-loop" => child_checkpoint_loop(Path::new(&args[2]), Path::new(&args[3])),
        "child-hold-lock" => child_hold_lock(Path::new(&args[2]), Path::new(&args[3])),
        other => {
            eprintln!("unknown mode {other}");
            std::process::exit(2);
        }
    }
}

fn rows(db: &Minigraf, q: &str) -> usize {
    match db.execute(q) {
        Ok(QueryResult::QueryResults { results, .. }) => results.len(),
        other => panic!("query failed: {other:?}"),
    }
}

fn try_open(path: &Path) -> Result<Minigraf, minigraf::MinigrafError> {
    Minigraf::open(path)
}

fn describe_open(path: &Path) -> String {
    match try_open(path) {
        Ok(db) => {
            let names = rows(&db, "(query [:find ?n :where [?e :name ?n]])");
            format!("OPEN_OK names={names} tx_count={}", db.current_tx_count())
        }
        Err(e) => format!("OPEN_ERR code={} category={:?} msg={}", e.code(), e.category(), e),
    }
}

fn copy_fixture(src: &Path, dst: &Path) {
    if let Some(parent) = dst.parent() {
        let _ = fs::create_dir_all(parent);
    }
    fs::copy(src, dst).expect("copy fixture graph");
    let src_wal = PathBuf::from(format!("{}.wal", src.display()));
    let dst_wal = PathBuf::from(format!("{}.wal", dst.display()));
    if src_wal.exists() {
        fs::copy(&src_wal, &dst_wal).expect("copy fixture wal");
    }
}

fn migrate(src: &Path, work: &Path, label: &str) {
    let _ = fs::create_dir_all(work);
    let dst = work.join("victim.graph");
    copy_fixture(src, &dst);
    let before = fs::read(&dst).expect("read before");
    let wal = PathBuf::from(format!("{}.wal", dst.display()));
    let wal_before = fs::read(&wal).ok();
    println!("[{label}] source={} bytes={} wal_present={}", src.display(), before.len(), wal.exists());
    println!("[{label}] first8_before={:02X?}", &before[..before.len().min(8)]);

    // Read-only open of v7 must load facts in memory without writing the file.
    {
        let ro = OpenOptions::new().read_only(true).path(&dst).open().expect("read-only open v7");
        let names = rows(&ro, "(query [:find ?n :where [?e :name ?n]])");
        let status = rows(&ro, "(query [:find ?s :valid-at \"2023-03-01\" :where [:alice :employment/status ?s]])");
        println!("[{label}] READONLY_OPEN_OK names={names} window_inside={status}");
    }
    let after_ro = fs::read(&dst).expect("read after ro");
    let wal_after_ro = fs::read(&wal).ok();
    println!("[{label}] READONLY_UNCHANGED={} READONLY_WAL_UNCHANGED={}", before == after_ro, wal_before == wal_after_ro);

    // First read-write open migrates v7 -> v8 automatically.
    let db = Minigraf::open(&dst).expect("read-write open/migrate v7");
    println!("[{label}] RW_OPEN_OK tx_count={}", db.current_tx_count());
    let names = rows(&db, "(query [:find ?n :where [?e :name ?n]])");
    let alice_roles = rows(&db, "(query [:find ?r :where [:alice :role ?r]])");
    let window_inside = rows(&db, "(query [:find ?s :valid-at \"2023-03-01\" :where [:alice :employment/status ?s]])");
    let window_after = rows(&db, "(query [:find ?s :valid-at \"2024-01-01\" :where [:alice :employment/status ?s]])");
    let any = rows(&db, "(query [:find ?s :valid-at :any-valid-time :where [:alice :employment/status ?s]])");
    let dave = rows(&db, "(query [:find ?n :where [:dave :name ?n]])");
    let report = db.verify().expect("verify after migration");
    println!("[{label}] POST_MIGRATION names={names} alice_roles={alice_roles} window_inside={window_inside} window_after={window_after} window_any={any} dave_from_wal={dave}");
    println!("[{label}] VERIFY_OK={} VERIFY_FACTS={} VERIFY_PAGES={}", report.is_ok(), report.facts, report.pages);
    db.checkpoint().expect("checkpoint after migration");
    drop(db);

    let after = fs::read(&dst).expect("read after migration");
    println!("[{label}] first8_after={:02X?}", &after[..after.len().min(8)]);
    println!("[{label}] bytes_after={} changed={} wal_present_after={}", after.len(), before != after, wal.exists());
}

fn fixes(work: &Path) {
    let _ = fs::create_dir_all(work);

    // #371/#287 same-transaction multi-values.
    let p371 = work.join("f371.graph");
    let _ = fs::remove_file(&p371);
    {
        let db = Minigraf::open(&p371).expect("open f371");
        db.execute(r#"(transact [[:e1 :tag "A"] [:e1 :tag "B"]])"#).expect("same-tx multi");
        let live = rows(&db, "(query [:find ?v :where [:e1 :tag ?v]])");
        db.checkpoint().expect("checkpoint");
        println!("[#371] same_tx_live_rows={live}");
    }
    {
        let db = Minigraf::open(&p371).expect("reopen f371");
        let reopened = rows(&db, "(query [:find ?v :where [:e1 :tag ?v]])");
        db.rebuild_indexes().expect("rebuild_indexes");
        let report = db.verify().expect("verify");
        let after_rebuild = rows(&db, "(query [:find ?v :where [:e1 :tag ?v]])");
        println!("[#371] reopened_rows={reopened} after_rebuild={after_rebuild} verify_ok={} facts={}", report.is_ok(), report.facts);
    }

    // #477 retract then re-assert in one explicit WriteTransaction.
    {
        let db = Minigraf::in_memory().expect("memory");
        db.execute(r#"(transact [[:x :v "1"]])"#).expect("seed");
        let mut tx = db.begin_write().expect("begin_write");
        tx.execute(r#"(retract [[:x :v "1"]])"#).expect("retract");
        tx.execute(r#"(transact [[:x :v "1"]])"#).expect("reassert");
        let inside = match tx.execute("(query [:find ?v :where [:x :v ?v]])").expect("read in tx") {
            QueryResult::QueryResults { results, .. } => results.len(),
            other => panic!("unexpected transactional read result: {other:?}"),
        };
        tx.commit().expect("commit");
        let after = rows(&db, "(query [:find ?v :where [:x :v ?v]])");
        println!("[#477] inside_rows={inside} after_commit_rows={after}");
    }

    // #435 valid-time window replacement for the same fact.
    {
        let db = Minigraf::in_memory().expect("memory");
        db.execute(r#"(transact {:valid-from "2023-01-01" :valid-to "2023-06-30"} [[:alice :employment/status :active]])"#).expect("window1");
        db.execute(r#"(transact {:valid-from "2023-03-01" :valid-to "2023-09-30"} [[:alice :employment/status :active]])"#).expect("window2");
        let overlap = rows(&db, r#"(query [:find ?s :valid-at "2023-04-01" :where [:alice :employment/status ?s]])"#);
        let before_window = rows(&db, r#"(query [:find ?s :valid-at "2023-02-01" :where [:alice :employment/status ?s]])"#);
        let after_window = rows(&db, r#"(query [:find ?s :valid-at "2023-08-01" :where [:alice :employment/status ?s]])"#);
        let old_as_of = rows(&db, r#"(query [:find ?s :as-of 1 :valid-at "2023-02-01" :where [:alice :employment/status ?s]])"#);
        println!("[#435] overlap_rows={overlap} before_new_window={before_window} after_old_window={after_window} old_window_as_of_tx1={old_as_of}");
    }
}

fn stalewal(work: &Path) {
    let _ = fs::create_dir_all(work);
    let old = work.join("old.graph");
    let _ = fs::remove_file(&old);
    let _ = fs::remove_file(format!("{}.wal", old.display()));
    {
        let db = Minigraf::open(&old).expect("create old");
        db.execute(r#"(transact [[:gen :n "A"]])"#).expect("A");
        db.checkpoint().expect("cp1");
        db.execute(r#"(transact [[:gen :n "B"]])"#).expect("B");
        db.checkpoint().expect("cp2");
    }
    let old_bytes = fs::read(&old).expect("read old");

    // Newer graph: advance one more checkpoint generation, then write an
    // uncheckpointed transaction whose WAL records the newer base generation.
    let newer = work.join("newer.graph");
    fs::write(&newer, &old_bytes).expect("copy newer");
    let _ = fs::remove_file(format!("{}.wal", newer.display()));
    {
        let db = Minigraf::open(&newer).expect("open newer");
        db.execute(r#"(transact [[:gen :n "C"]])"#).expect("C");
        db.checkpoint().expect("cp3");
    }
    let newer_bytes = fs::read(&newer).expect("read newer");
    {
        let opts = OpenOptions::new().wal_checkpoint_threshold(usize::MAX);
        let db = Minigraf::open_with_options(&newer, opts).expect("open newer for wal");
        db.execute(r#"(transact [[:gen :n "D"]])"#).expect("D");
    }
    let newer_wal_path = PathBuf::from(format!("{}.wal", newer.display()));
    let newer_wal = fs::read(&newer_wal_path).expect("read newer wal");
    println!("[#535] old_bytes={} newer_bytes={} newer_wal_bytes={}", old_bytes.len(), newer_bytes.len(), newer_wal.len());

    // Scenario A: older graph + newer WAL (WAL base generation ahead of graph).
    let a = work.join("victim-a.graph");
    fs::write(&a, &old_bytes).expect("write victim a");
    fs::write(format!("{}.wal", a.display()), &newer_wal).expect("write newer wal");
    println!("[#535] old_graph_newer_wal => {}", describe_open(&a));

    // Scenario B: newer graph + older WAL (WAL base generation behind graph).
    let base_wal_dir = work.join("basewal");
    let _ = fs::create_dir_all(&base_wal_dir);
    let base = base_wal_dir.join("base.graph");
    fs::write(&base, &old_bytes).expect("write base copy");
    {
        let opts = OpenOptions::new().wal_checkpoint_threshold(usize::MAX);
        let db = Minigraf::open_with_options(&base, opts).expect("open base for wal");
        db.execute(r#"(transact [[:gen :n "E"]])"#).expect("E");
    }
    let old_wal = fs::read(format!("{}.wal", base.display())).expect("read old wal");
    let b = work.join("victim-b.graph");
    fs::write(&b, &newer_bytes).expect("write victim b");
    fs::write(format!("{}.wal", b.display()), &old_wal).expect("write old wal");
    println!("[#535] newer_graph_older_wal (old_wal_bytes={}) => {}", old_wal.len(), describe_open(&b));
    match try_open(&b) {
        Ok(db) => {
            let gen_rows = rows(&db, "(query [:find ?n :where [:gen :n ?n]])");
            println!("[#535] newer_graph_older_wal gen_rows={gen_rows} tx_count={}", db.current_tx_count());
        }
        Err(e) => println!("[#535] newer_graph_older_wal reopen err={}", e.code()),
    }
}

fn kill_probes(work: &Path) {
    let _ = fs::create_dir_all(work);
    let exe = env::current_exe().expect("current exe");

    // Abrupt kill after a returned write.
    let write_dir = work.join("killwrite");
    let _ = fs::create_dir_all(&write_dir);
    let write_path = write_dir.join("victim.graph");
    let ready = write_dir.join("READY");
    let _ = fs::remove_file(&ready);
    let mut child = Command::new(&exe)
        .args(["child-kill-after-write", write_path.to_str().unwrap(), ready.to_str().unwrap()])
        .stdout(Stdio::null())
        .stderr(Stdio::null())
        .spawn()
        .expect("spawn kill-after-write");
    wait_for(&ready, 15000);
    child.kill().expect("kill child");
    let _ = child.wait();
    match Minigraf::open(&write_path) {
        Ok(db) => {
            let n = rows(&db, "(query [:find ?v :where [:k :v ?v]])");
            let ok = db.verify().map(|r| r.is_ok()).unwrap_or(false);
            println!("[kill-after-write] reopened_rows={n} verify_ok={ok}");
        }
        Err(e) => println!("[kill-after-write] OPEN_ERR code={} msg={}", e.code(), e),
    }

    // Kill during write/checkpoint loop (5 rounds).
    for round in 1..=5 {
        let dir = work.join(format!("cp-loop-{round}"));
        let _ = fs::create_dir_all(&dir);
        let path = dir.join("victim.graph");
        let ready = dir.join("READY");
        let _ = fs::remove_file(&ready);
        let mut child = Command::new(&exe)
            .args(["child-checkpoint-loop", path.to_str().unwrap(), ready.to_str().unwrap()])
            .stdout(Stdio::null())
            .stderr(Stdio::null())
            .spawn()
            .expect("spawn checkpoint loop");
        wait_for(&ready, 15000);
        thread::sleep(Duration::from_millis(80 + 60 * round as u64));
        child.kill().expect("kill loop child");
        let _ = child.wait();
        match Minigraf::open(&path) {
            Ok(db) => {
                let base = rows(&db, "(query [:find ?v :where [:base :v ?v]])");
                let loop_rows = rows(&db, "(query [:find ?v :where [:loop :v ?v]])");
                let report = db.verify();
                let (ok, facts) = match report {
                    Ok(r) => (r.is_ok(), r.facts),
                    Err(_) => (false, 0),
                };
                println!("[checkpoint-kill round={round}] base_rows={base} loop_rows={loop_rows} verify_ok={ok} facts={facts}");
            }
            Err(e) => println!("[checkpoint-kill round={round}] OPEN_ERR code={} msg={}", e.code(), e),
        }
    }
}

fn edge(work: &Path) {
    let _ = fs::create_dir_all(work);
    let good = work.join("good.graph");
    let _ = fs::remove_file(&good);
    {
        let db = Minigraf::open(&good).expect("create good");
        db.execute(r#"(transact [[:a :name "Alice"]])"#).expect("tx");
        db.checkpoint().expect("cp");
    }
    let good_bytes = fs::read(&good).expect("read good");
    println!("[edge] good_bytes={}", good_bytes.len());

    let trunc = work.join("truncated.graph");
    fs::write(&trunc, &good_bytes[..100.min(good_bytes.len())]).expect("write trunc");
    println!("[edge] truncated_100 => {}", describe_open(&trunc));
    let trunc4096 = work.join("truncated4096.graph");
    fs::write(&trunc4096, &good_bytes[..4096.min(good_bytes.len())]).expect("write trunc4096");
    println!("[edge] truncated_4096 => {}", describe_open(&trunc4096));
    let truncmid = work.join("truncatedmid.graph");
    fs::write(&truncmid, &good_bytes[..(good_bytes.len() / 2)]).expect("write truncmid");
    println!("[edge] truncated_half => {}", describe_open(&truncmid));

    let zero = work.join("zero.graph");
    fs::write(&zero, b"").expect("write zero");
    println!("[edge] zero_length => {}", describe_open(&zero));

    let zeros = work.join("zeros.graph");
    fs::write(&zeros, vec![0u8; 4096]).expect("write zeros");
    println!("[edge] all_zero_4096 => {}", describe_open(&zeros));

    // Two checkpoints alternate both meta slots away from the initial meta.
    let good2 = work.join("good2.graph");
    let _ = fs::remove_file(&good2);
    {
        let db = Minigraf::open(&good2).expect("create good2");
        db.execute(r#"(transact [[:a :name "Alice"]])"#).expect("tx1");
        db.checkpoint().expect("cp1");
        db.execute(r#"(transact [[:b :name "Bob"]])"#).expect("tx2");
        db.checkpoint().expect("cp2");
    }
    let g2 = fs::read(&good2).expect("read good2");
    let g2t100 = work.join("good2-trunc100.graph");
    fs::write(&g2t100, &g2[..100]).expect("write g2 trunc100");
    println!("[edge] two_checkpoint_truncated_100 => {}", describe_open(&g2t100));
    let g2t4k = work.join("good2-trunc4096.graph");
    fs::write(&g2t4k, &g2[..4096.min(g2.len())]).expect("write g2 trunc4096");
    println!("[edge] two_checkpoint_truncated_4096 => {}", describe_open(&g2t4k));

    // Torn WAL: half-truncate an uncheckpointed WAL.
    let wal_dir = work.join("tornwal");
    let _ = fs::create_dir_all(&wal_dir);
    let base = work.join("walbase.graph");
    let _ = fs::remove_file(&base);
    {
        let db = Minigraf::open(&base).expect("base for wal");
        db.execute(r#"(transact [[:base :name "Base"]])"#).expect("base tx");
        db.checkpoint().expect("base cp");
    }
    let victim = wal_dir.join("victim.graph");
    fs::copy(&base, &victim).expect("copy base to victim");
    let _ = fs::remove_file(format!("{}.wal", victim.display()));
    {
        let opts = OpenOptions::new().wal_checkpoint_threshold(usize::MAX);
        let db = Minigraf::open_with_options(&victim, opts).expect("open victim wal");
        db.execute(r#"(transact [[:pending :name "Pending"]])"#).expect("pending tx");
    }
    let wal_path = PathBuf::from(format!("{}.wal", victim.display()));
    let wal_bytes = fs::read(&wal_path).expect("read torn wal");
    let half = wal_bytes.len() / 2;
    fs::write(&wal_path, &wal_bytes[..half]).expect("truncate wal");
    println!("[edge] torn_wal_original={} kept={} => {}", wal_bytes.len(), half, describe_open(&victim));
    match Minigraf::open(&victim) {
        Ok(db) => {
            let base_rows = rows(&db, "(query [:find ?n :where [:base :name ?n]])");
            let pending = rows(&db, "(query [:find ?n :where [:pending :name ?n]])");
            println!("[edge] torn_wal_reopened base={base_rows} pending={pending}");
        }
        Err(_) => {}
    }
}

fn factlog(work: &Path) {
    let _ = fs::create_dir_all(work);
    let path = work.join("factlog.graph");
    let _ = fs::remove_file(&path);
    let _ = fs::remove_file(format!("{}.wal", path.display()));
    let db = Minigraf::open(&path).expect("open factlog db");
    db.execute(r#"(transact [[:a :name "A1"]])"#).expect("tx1");
    db.execute(r#"(transact [[:b :name "B1"]])"#).expect("tx2");
    db.execute(r#"(retract [[:b :name "B1"]])"#).expect("tx3");
    db.checkpoint().expect("cp");
    db.execute(r#"(transact [[:c :name "C1"]])"#).expect("tx4 uncheckpointed");
    let mut log = db.fact_log(&FactFilter::new()).expect("fact_log");
    let mut total = 0;
    let mut records = Vec::new();
    loop {
        match log.next_batch(64).expect("next_batch") {
            Some(batch) => {
                for r in batch {
                    total += 1;
                    let value = match &r.value {
                        Value::String(s) => format!("\"{s}\""),
                        Value::Keyword(k) => k.clone(),
                        Value::Ref(u) => u.to_string(),
                        other => format!("{other:?}"),
                    };
                    records.push(format!(
                        "tx_count={} tx_id={} asserted={} attr={} value={} valid_from={} valid_to={}",
                        r.tx_count, r.tx_id, r.asserted, r.attribute, value, r.valid_from, r.valid_to
                    ));
                }
            }
            None => break,
        }
    }
    log.close();
    for line in &records {
        println!("[factlog] {line}");
    }
    let includes_tx4 = records
        .iter()
        .any(|line| line.contains(":c") || line.contains("C1"));
    println!("[factlog] total_records={total} includes_uncheckpointed_tx4={includes_tx4}");
    let mut filtered = db.fact_log(&FactFilter::new().tx_range(2..=3)).expect("filtered factlog");
    let mut filtered_count = 0;
    while let Some(batch) = filtered.next_batch(64).expect("filtered next") {
        filtered_count += batch.len();
    }
    filtered.close();
    println!("[factlog] tx_range_2_3_records={filtered_count}");
}

fn lock_probes(work: &Path) {
    let _ = fs::create_dir_all(work);
    let path = work.join("lock.graph");
    let _ = fs::remove_file(&path);
    let _ = fs::remove_file(format!("{}.wal", path.display()));
    let exe = env::current_exe().expect("current exe");
    {
        let db = Minigraf::open(&path).expect("open lock db");
        db.execute(r#"(transact [[:held :lock "yes"]])"#).expect("tx");
        db.checkpoint().expect("cp");
    }
    {
        let db1 = Minigraf::open(&path).expect("open db1");
        match Minigraf::open(&path) {
            Ok(_) => println!("[lock] same_process_second_open=ACCEPTED"),
            Err(e) => println!("[lock] same_process_second_open=REFUSED code={} msg={}", e.code(), e),
        }
        drop(db1);
    }
    let ready = work.join("READY");
    let _ = fs::remove_file(&ready);
    let mut child = Command::new(&exe)
        .args(["child-hold-lock", path.to_str().unwrap(), ready.to_str().unwrap()])
        .stdout(Stdio::null())
        .stderr(Stdio::null())
        .spawn()
        .expect("spawn holder");
    wait_for(&ready, 15000);
    match Minigraf::open(&path) {
        Ok(_) => println!("[lock] cross_process_contender=ACCEPTED"),
        Err(e) => println!("[lock] cross_process_contender=REFUSED code={} msg={}", e.code(), e),
    }
    child.kill().expect("kill holder");
    let _ = child.wait();
    match Minigraf::open(&path) {
        Ok(db) => {
            let n = rows(&db, "(query [:find ?v :where [:held :lock ?v]])");
            println!("[lock] reopened_after_holder_kill rows={n}");
        }
        Err(e) => println!("[lock] reopened_after_holder_kill OPEN_ERR code={} msg={}", e.code(), e),
    }
}

fn wait_for(path: &Path, timeout_ms: u64) {
    let start = std::time::Instant::now();
    while !path.exists() {
        if start.elapsed().as_millis() > timeout_ms as u128 {
            panic!("timed out waiting for {}", path.display());
        }
        thread::sleep(Duration::from_millis(20));
    }
}

fn child_kill_after_write(path: &Path, ready: &Path) {
    let db = Minigraf::open(path).expect("child open");
    db.execute(r#"(transact [[:k :v "committed"]])"#).expect("child tx");
    fs::write(ready, b"1").expect("ready");
    thread::sleep(Duration::from_secs(60));
}

fn child_checkpoint_loop(path: &Path, ready: &Path) {
    let db = Minigraf::open(path).expect("child loop open");
    db.execute(r#"(transact [[:base :v "keep"]])"#).expect("base");
    db.checkpoint().expect("base cp");
    fs::write(ready, b"1").expect("ready");
    let mut i = 0u64;
    loop {
        i += 1;
        let _ = db.execute(&format!(r#"(transact [[:loop :v {i}]])"#));
        let _ = db.checkpoint();
    }
}

fn child_hold_lock(path: &Path, ready: &Path) {
    let db = Minigraf::open(path).expect("holder open");
    db.execute(r#"(transact [[:held :lock "yes"]])"#).expect("holder tx");
    fs::write(ready, b"1").expect("ready");
    thread::sleep(Duration::from_secs(60));
}
