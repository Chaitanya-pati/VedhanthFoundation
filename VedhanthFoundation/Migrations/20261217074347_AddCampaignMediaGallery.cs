using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VedhanthFoundation.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignMediaGallery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FundraisingCampaignMedia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MediaAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Caption = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    ShowsIdentifiablePeople = table.Column<bool>(type: "bit", nullable: false),
                    IncludesMinors = table.Column<bool>(type: "bit", nullable: false),
                    PublicationConsentVerified = table.Column<bool>(type: "bit", nullable: false),
                    ConsentReference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ConsentVerifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FundraisingCampaignMedia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FundraisingCampaignMedia_FundraisingCampaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "FundraisingCampaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FundraisingCampaignMedia_MediaAssets_MediaAssetId",
                        column: x => x.MediaAssetId,
                        principalTable: "MediaAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FundraisingCampaignMedia_CampaignId",
                table: "FundraisingCampaignMedia",
                column: "CampaignId");

            migrationBuilder.CreateIndex(
                name: "IX_FundraisingCampaignMedia_MediaAssetId",
                table: "FundraisingCampaignMedia",
                column: "MediaAssetId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FundraisingCampaignMedia");
        }
    }
}
