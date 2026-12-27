-- =====================================================================
-- Ref Lab - Phase 3 reconciliation report R05
--
-- What it reports
--   Every barcode that more than one order row carries.
--
-- The index that this report gates
--   The unique index on PatientOrders.Barcode, which Phase 3 creates in a migration of its own.
--
-- What the owner must do with what it finds
--   An empty result set means the index can be applied.
--   A row in the result set means the index cannot be applied yet: the owner
--   resolves the duplicate out of band - this report never deletes and never
--   rewrites a row - and runs the report again until it is empty.
--
-- The statement is written in the subset of SQL that SQL Server and SQLite
-- share, so that the same text runs against the laboratory database and
-- against the integration-test database that proves the script.
-- =====================================================================

--   The column is nullable, and the unique index is created over the rows
--   that carry a barcode only:
--
--     IX_PatientOrders_Barcode ... WHERE Barcode IS NOT NULL
--
--   The rows that carry no barcode therefore do not block the index, and
--   they must not be reported as duplicates either. A group of NULL values
--   is one group, and "more than one row in the group" says nothing about a
--   duplicate barcode - it only says that more than one visit carries no
--   barcode at all.
--
--   Before the correction this report grouped over the NULL values as well,
--   so a laboratory with two visits that carry no barcode received one
--   blocking row (NULL, 2) and its upgrade was refused for a duplicate that
--   does not exist. The filter below excludes the group of the empty
--   values, and it is the same filter the index itself uses, so the report
--   and the gate it guards now agree.
SELECT Barcode AS DuplicateKey,
       COUNT(*) AS RowCount
FROM PatientOrders
WHERE Barcode IS NOT NULL
GROUP BY Barcode
HAVING COUNT(*) > 1
ORDER BY Barcode;
