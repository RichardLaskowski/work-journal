# ADR-0007: Derive Reporting And Summaries From Source Data

## Status

Accepted

## Context

The product depends on trustable totals in:

- daily overview strips
- daily summaries
- project lens summaries
- day, week, month, and project reports
- stand-up generation inputs

The prototype already points toward derived computation rather than manual totals. The first release data size is expected to be modest enough for on-demand local computation.

## Decision

The first release will compute reporting and summary values from persisted source data on demand using selector-style application logic.

No manually editable summary records or precomputed reporting tables will be introduced in v1.

Reporting group headers must also be derived from the visible filtered item set so that aggregated values always match the current filter context.

## Consequences

### Positive

- eliminates drift between source entries and displayed totals
- reduces write-side complexity
- keeps reporting semantics simple in a local-first application

### Negative

- larger datasets may eventually require projection caching or pre-aggregation
- selector performance must be monitored as history grows

## Alternatives Considered

| Option | Pros | Cons |
|---|---|---|
| Derived on demand | Accurate, simple, aligned with current scale | May need optimization later |
| Precomputed local projections | Faster reads for larger data | More write complexity and drift risk |
| Server-side aggregations | Scales well for hosted products | Unnecessary for v1 local-first architecture |