using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace NeighbourhoodExplorer.Api.Infrastructure.Migrations;

/// <inheritdoc />
public partial class AddReviews : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Review",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<string>(type: "text", nullable: false),
                TargetType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                TargetId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Rating = table.Column<int>(type: "integer", nullable: false),
                Tags = table.Column<string[]>(type: "text[]", nullable: false),
                Body = table.Column<string>(type: "character varying(280)", maxLength: 280, nullable: false),
                IsVisible = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Review", x => x.Id);
                table.CheckConstraint("CK_Review_Body_Length", "char_length(\"Body\") BETWEEN 1 AND 280");
                table.CheckConstraint("CK_Review_Rating", "\"Rating\" BETWEEN 1 AND 5");
                table.CheckConstraint("CK_Review_Tags_Count", "cardinality(\"Tags\") <= 3");
                table.CheckConstraint("CK_Review_TargetType", "\"TargetType\" IN ('neighborhood', 'place')");
                table.ForeignKey(
                    name: "FK_Review_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Review_TargetType_TargetId_IsVisible_UpdatedAt",
            table: "Review",
            columns: new[] { "TargetType", "TargetId", "IsVisible", "UpdatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Review_UserId_TargetType_TargetId",
            table: "Review",
            columns: new[] { "UserId", "TargetType", "TargetId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Review");
    }
}
