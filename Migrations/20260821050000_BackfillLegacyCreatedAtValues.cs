using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MohidPortfolio.Migrations
{
    /// <inheritdoc />
    // Data-only follow-up to AddMissingCreatedAtAndIsReadColumns.
    //
    // That migration added the CreatedAt columns with defaultValue:
    // new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), so every
    // Project/ContactMessage row that existed before that migration ran
    // now has CreatedAt = 0001-01-01 00:00:00 instead of a real creation
    // date. That is harmless for the "this week / this month" dashboard
    // counters (they simply — and correctly — exclude those old rows),
    // but it is wrong anywhere CreatedAt is shown or sorted on directly
    // (e.g. it would sort those rows to the very end, and would render
    // as "0001-01-01" if ever displayed).
    //
    // This migration does NOT change the schema or the EF model, so the
    // model snapshot is intentionally left untouched — it only repairs
    // pre-existing data. It is safe to run more than once: the WHERE
    // clause only ever matches rows still sitting at the placeholder
    // value, so once they're fixed a second run is a no-op.
    public partial class BackfillLegacyCreatedAtValues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Give legacy rows a real, sensible CreatedAt instead of the
            // 0001-01-01 placeholder. SYSUTCDATETIME() is used so every
            // affected row gets "now" (migration-apply time) rather than
            // a fabricated historical date we have no way of knowing —
            // this is the same "unknown creation date, treat as
            // not-recent" outcome the dashboard already produces for
            // them, just without the nonsensical year-1 timestamp
            // leaking into any UI that displays CreatedAt directly.
            migrationBuilder.Sql(
                @"UPDATE [Projects]
                  SET [CreatedAt] = SYSUTCDATETIME()
                  WHERE [CreatedAt] = '0001-01-01T00:00:00.0000000';"
            );

            migrationBuilder.Sql(
                @"UPDATE [ContactMessages]
                  SET [CreatedAt] = SYSUTCDATETIME()
                  WHERE [CreatedAt] = '0001-01-01T00:00:00.0000000';"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Not reversible: once the original creation dates have been
            // overwritten with the current timestamp, the original
            // "unknown" state (0001-01-01) cannot be distinguished from
            // a row that was legitimately created at migration-apply
            // time. Intentionally left as a no-op, consistent with the
            // empty Up()/Down() already present in
            // AddContactMessageCreatedAtIsReadAndProjectCreatedAt.cs.
        }
    }
}
