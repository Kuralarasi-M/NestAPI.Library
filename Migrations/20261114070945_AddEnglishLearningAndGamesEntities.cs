using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace LibraryApp.Migrations
{
    /// <inheritdoc />
    public partial class AddEnglishLearningAndGamesEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DailyWordBatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ContentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Timezone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyWordBatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserGameAttempts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    GameType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Level = table.Column<int>(type: "integer", nullable: false),
                    Score = table.Column<int>(type: "integer", nullable: false),
                    CorrectCount = table.Column<int>(type: "integer", nullable: false),
                    QuestionCount = table.Column<int>(type: "integer", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserGameAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserGameAttempts_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyWords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Word = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    PartOfSpeech = table.Column<string>(type: "text", nullable: true),
                    Meaning = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    ExampleSentence = table.Column<string>(type: "text", nullable: true),
                    Phonetic = table.Column<string>(type: "text", nullable: true),
                    AudioUrl = table.Column<string>(type: "text", nullable: true),
                    Difficulty = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Source = table.Column<string>(type: "text", nullable: false),
                    FetchedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyWords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DailyWordBatchItems",
                columns: table => new
                {
                    DailyWordBatchId = table.Column<int>(type: "integer", nullable: false),
                    VocabularyWordId = table.Column<int>(type: "integer", nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyWordBatchItems", x => new { x.DailyWordBatchId, x.VocabularyWordId });
                    table.ForeignKey(
                        name: "FK_DailyWordBatchItems_DailyWordBatches_DailyWordBatchId",
                        column: x => x.DailyWordBatchId,
                        principalTable: "DailyWordBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DailyWordBatchItems_VocabularyWords_VocabularyWordId",
                        column: x => x.VocabularyWordId,
                        principalTable: "VocabularyWords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserLearnedWords",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    VocabularyWordId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FirstSeenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LearnedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserLearnedWords", x => new { x.UserId, x.VocabularyWordId });
                    table.ForeignKey(
                        name: "FK_UserLearnedWords_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserLearnedWords_VocabularyWords_VocabularyWordId",
                        column: x => x.VocabularyWordId,
                        principalTable: "VocabularyWords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DailyWordBatches_ContentDate_Timezone",
                table: "DailyWordBatches",
                columns: new[] { "ContentDate", "Timezone" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyWordBatchItems_DailyWordBatchId_DisplayOrder",
                table: "DailyWordBatchItems",
                columns: new[] { "DailyWordBatchId", "DisplayOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyWordBatchItems_VocabularyWordId",
                table: "DailyWordBatchItems",
                column: "VocabularyWordId");

            migrationBuilder.CreateIndex(
                name: "IX_UserGameAttempts_UserId_GameType",
                table: "UserGameAttempts",
                columns: new[] { "UserId", "GameType" });

            migrationBuilder.CreateIndex(
                name: "IX_UserLearnedWords_VocabularyWordId",
                table: "UserLearnedWords",
                column: "VocabularyWordId");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyWords_Word",
                table: "VocabularyWords",
                column: "Word",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DailyWordBatchItems");

            migrationBuilder.DropTable(
                name: "UserGameAttempts");

            migrationBuilder.DropTable(
                name: "UserLearnedWords");

            migrationBuilder.DropTable(
                name: "DailyWordBatches");

            migrationBuilder.DropTable(
                name: "VocabularyWords");
        }
    }
}
