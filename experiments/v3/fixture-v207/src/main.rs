//! Track B helper: writes format-v7 fixtures with the historical pinned v2.0.7
//! engine or attempts to open a file with v2.0.7.
use std::env;
use std::path::Path;

fn main() {
    let args: Vec<String> = env::args().collect();
    match args.get(1).map(String::as_str) {
        Some("create") => create(Path::new(&args[2]), false),
        Some("create-wal") => create(Path::new(&args[2]), true),
        Some("open") => open_probe(Path::new(&args[2])),
        _ => {
            eprintln!("usage: fixture-v207 create|create-wal|open <path>");
            std::process::exit(2);
        }
    }
}

fn create(path: &Path, keep_wal: bool) {
    if let Some(parent) = path.parent() {
        let _ = std::fs::create_dir_all(parent);
    }
    {
        let db = minigraf::Minigraf::open(path).expect("open v2.0.7 db");
        db.execute(r#"(transact [[:alice :name "Alice"] [:alice :role :admin]])"#)
            .expect("tx1");
        db.execute(r#"(transact [[:bob :name "Bob"]])"#).expect("tx2");
        db.execute(r#"(transact {:valid-from "2023-01-01" :valid-to "2023-06-30"} [[:alice :employment/status :active]])"#)
            .expect("tx3 window");
        db.execute(r#"(transact [[:carol :name "Carol"]])"#).expect("tx4");
        db.execute(r#"(retract [[:carol :name "Carol"]])"#).expect("tx5 retract");
        db.checkpoint().expect("checkpoint");
    }
    if keep_wal {
        let opts = minigraf::OpenOptions::new().wal_checkpoint_threshold(usize::MAX);
        let db = minigraf::Minigraf::open_with_options(path, opts).expect("open v2.0.7 for wal");
        db.execute(r#"(transact [[:dave :name "Dave"]])"#).expect("wal tx");
    }
    println!("CREATED path={} wal_exists={}", path.display(), Path::new(&format!("{}.wal", path.display())).exists());
}

fn open_probe(path: &Path) {
    match minigraf::Minigraf::open(path) {
        Ok(db) => {
            match db.execute("(query [:find ?e :where [?e :name ?n]])") {
                Ok(minigraf::QueryResult::QueryResults { results, .. }) => {
                    println!("V2_OPEN_OK rows={}", results.len());
                }
                Ok(_) => println!("V2_OPEN_OK rows=unknown"),
                Err(e) => println!("V2_QUERY_ERR code={} msg={}", e.code(), e),
            }
        }
        Err(e) => println!("V2_OPEN_ERR code={} msg={}", e.code(), e),
    }
}
