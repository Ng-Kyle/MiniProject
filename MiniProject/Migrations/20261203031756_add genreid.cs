using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniProject.Migrations
{
    /// <inheritdoc />
    public partial class addgenreid : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF OBJECT_ID(N'[ArticleGenre]', N'U') IS NOT NULL DROP TABLE [ArticleGenre];");

            migrationBuilder.AddColumn<int>(
                name: "GenreId",
                table: "Articles",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Articles_GenreId",
                table: "Articles",
                column: "GenreId");

            migrationBuilder.AddForeignKey(
                name: "FK_Articles_Genres_GenreId",
                table: "Articles",
                column: "GenreId",
                principalTable: "Genres",
                principalColumn: "GenreId",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Articles_Genres_GenreId",
                table: "Articles");

            migrationBuilder.DropIndex(
                name: "IX_Articles_GenreId",
                table: "Articles");

            migrationBuilder.DropColumn(
                name: "GenreId",
                table: "Articles");

            migrationBuilder.CreateTable(
                name: "ArticleGenre",
                columns: table => new
                {
                    ArticlesArticleId = table.Column<int>(type: "int", nullable: false),
                    GenresGenreId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArticleGenre", x => new { x.ArticlesArticleId, x.GenresGenreId });
                    table.ForeignKey(
                        name: "FK_ArticleGenre_Articles_ArticlesArticleId",
                        column: x => x.ArticlesArticleId,
                        principalTable: "Articles",
                        principalColumn: "ArticleId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ArticleGenre_Genres_GenresGenreId",
                        column: x => x.GenresGenreId,
                        principalTable: "Genres",
                        principalColumn: "GenreId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ArticleGenre_GenresGenreId",
                table: "ArticleGenre",
                column: "GenresGenreId");
        }
    }
}
