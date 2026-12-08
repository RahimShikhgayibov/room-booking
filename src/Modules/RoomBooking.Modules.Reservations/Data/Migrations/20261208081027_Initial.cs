using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoomBooking.Modules.Reservations.Data.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "reservations");

            migrationBuilder.CreateTable(
                name: "reservations",
                schema: "reservations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    room_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    starts_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ends_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    attendees = table.Column<int>(type: "integer", nullable: false),
                    purpose = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancelled_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reservations", x => x.id);
                    table.CheckConstraint("ck_reservations_range", "ends_at > starts_at");
                });

            migrationBuilder.CreateIndex(
                name: "ix_reservations_room_id_starts_at",
                schema: "reservations",
                table: "reservations",
                columns: new[] { "room_id", "starts_at" });

            migrationBuilder.CreateIndex(
                name: "ix_reservations_user_id",
                schema: "reservations",
                table: "reservations",
                column: "user_id");

            // ÇƏTİN HİSSƏ (R8, ADR-0004): eyni otaqda iki AKTİV rezervin vaxtı üst-üstə düşə bilməz.
            // EXCLUDE constraint-i bazanın özündə yoxlanır, ona görə iki sorğu eyni anda gəlsə də
            // yalnız biri yazıla bilir, digəri 23P01 (exclusion_violation) xətası alır.
            //   room_id WITH =   -> eyni otaq
            //   tstzrange(..., '[)') WITH && -> vaxt aralıqları kəsişir ('[)' = bitmə anı daxil deyil)
            //   WHERE status = 'Active'      -> ləğv olunmuş rezervlər slotu tutmur
            // btree_gist genişlənməsi uuid (=) ilə range (&&) operatorunu bir GiST indeksində birləşdirməyə imkan verir.
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS btree_gist;");
            migrationBuilder.Sql("""
                ALTER TABLE reservations.reservations
                ADD CONSTRAINT ex_reservations_no_overlap
                EXCLUDE USING gist (
                    room_id WITH =,
                    tstzrange(starts_at, ends_at, '[)') WITH &&
                )
                WHERE (status = 'Active');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "reservations",
                schema: "reservations");
        }
    }
}
