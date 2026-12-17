# Phase H — Native temporal history and CDC sufficiency assessment

Question: does Minigraf v3.0.0-alpha provide a native primitive sufficient for Policy Store
change data capture (CDC), or only historical state query / fact enumeration? No separate CDC
implementation is built (owner authorization is required for that).

## 1. Four distinct concepts

| Concept | Definition | Minigraf v3 primitive | Sufficient? |
|---|---|---|---|
| Historical state query | Ask what the database believed at a past transaction/valid time | Datalog `:as-of <tx-count>` (transaction time) and `:valid-at <timestamp>` / `:any-valid-time` (valid time); probed `:as-of 1` returns the old valid-time window after replacement | Yes for point/range state queries (not a change feed) |
| Change enumeration | List fact assertions/retractions with transaction identity and ordering | `Minigraf::fact_log(FactFilter)` / C `minigraf_fact_log`: streams `FactRecord { entity, attribute, value, tx_count, tx_id, valid_from, valid_to, asserted }`; filters by attributes, attribute prefix, entity ids, inclusive `tx_count` range; order `Tx` or `Storage`; bounded-memory batches/window; reads index trees directly | Partial: enumerates committed fact records including retractions; not a subscription/notification feed and no consumer offset/ack primitive |
| Durable committed history | History persisted in the database and recoverable after restart/crash | Fact versions are stored in the file/WAL; fact log on a live DB included uncheckpointed tx4 (`includes_uncheckpointed_tx4=true`); WAL replay restores committed facts; `verify()` reports integrity; no retention/compaction toggle observed | Partial: durable as part of DB state, but no independent history log with retention guarantees or recovery-event witness; rules/functions not stored; torn WAL tail silently cut |
| Authoritative recovered-history evidence | Proof of exactly which transactions/history were recovered after a crash/failure, emitted durably for downstream consumers | `verify()` returns integrity/fact/page counts; no per-transaction recovery record, no fsync/loss boundary report, no WAL recovery event/offset log exposed to callers; process-kill only evidence | No |

## 2. Observed fact-log behavior (v3.0.0-alpha, win-x64 probe)

Transactions: tx1 `[:a :name "A1"]`, tx2 `[:b :name "B1"]`, tx3 `(retract [[:b :name "B1"]])`,
checkpoint, tx4 `[:c :name "C1"]` (uncheckpointed), then `fact_log(FactFilter::new())`:

```
tx_count=1 tx_id=1797540672800 asserted=true  attr=:name value="A1" valid_from=1797540672800 valid_to=9223372036854775807
tx_count=2 tx_id=1797540672802 asserted=true  attr=:name value="B1" valid_from=1797540672802 valid_to=9223372036854775807
tx_count=3 tx_id=1797540672803 asserted=false attr=:name value="B1" valid_from=0 valid_to=9223372036854775807
tx_count=4 tx_id=1797540672805 asserted=true  attr=:name value="C1" valid_from=1797540672805 valid_to=9223372036854775807
total_records=4 includes_uncheckpointed_tx4=true
tx_range_2_3_records=2
```

Notes:
- Retractions are explicit records (`asserted=false`), so consumers can observe deletions.
- `tx_count` is the monotonic transaction counter (the same value `:as-of N` uses); `tx_id` is
  wall-clock Unix milliseconds and is not guaranteed unique or totally ordered.
- Ordering within one transaction is explicitly unspecified for `FactOrder::Tx`.
- A FactLog pins the committed generation at open: writes/checkpoints continue, old pages stay
  allocated until the log is closed; it reads the database as of open time, not future commits
  (pollers must reopen/advance). No consumer checkpoint token/ack, push/subscription, at-least-
  once delivery, or multi-consumer registry exists.
- `Minigraf::log_writer` / C `minigraf_log_writer_*` is a bulk ingestion writer, **not** a change
  feed.

## 3. Options comparison

| Option | Strength | Gap / cost |
|---|---|---|
| A. Poll `fact_log` with `tx_count` watermark in one writer process | Uses official v3 API; bounded memory; includes retractions; auxiliary `tx_count` index-friendly filtering; no extra infrastructure | Polling latency; must persist watermark outside DB atomically with downstream effects (outbox); watermark must account for tx_count reset/recovery boundaries; within-tx order unspecified; no multi-process writer (STG-026); no proof of recovered prefix boundary |
| B. External outbox/domain ledger (Policy Store owns change history and cursor) | Authoritative for Policy Store domain; transactional with its own stores; independent of Minigraf limitations | Duplication of fact/event state; must reconcile after restart; not a generic DB CDC |
| C. WAL tailing / file-level CDC | Potentially low latency/complete | WAL format internal and versioned; recovery truncates torn tails; unsupported by API; violates wrapper boundary; fragile across v7→v8; not authorized |
| D. Upstream proposal: durable change stream primitive | Could make native CDC authoritative | Not present today; requires upstream design (ordered commit markers, per-tx record boundary, stable cursor token with retention, crash/recovery epoch, multi-consumer/ack semantics, power-loss evidence) |

## 4. Recommendation

- **Do not implement a separate CDC layer** in this commission (no owner authorization).
- Treat Minigraf v3 as providing **historical state queries** and **change enumeration**
  (`fact_log`), not an **authoritative CDC / durable recovered-history feed**. Policy Store should
  keep its own durable outbox/history for any change delivery requirement; `fact_log` polling
  with a persisted `tx_count` watermark can only be an auxiliary reconciliation mechanism inside
  the single writer process, never the sole authoritative change source.
- Upstream proposal (if owner authorizes): a native change-feed primitive with transaction
  commit records, stable resume token, recovery epoch / verified high-water mark, deterministic
  intra-transaction ordering, retention/compaction policy, and crash/power-loss conformance
  evidence. Reference this assessment in the upstream issue/PR.
- No CDC code was added to either branch.
