using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VedhanthFoundation.Migrations
{
    /// <inheritdoc />
    public partial class AddWebsiteVisibility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ShowOnWebsite",
                table: "WelfareDrives",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "ShowOnWebsite",
                table: "FundraisingCampaigns",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateIndex(
                name: "IX_WelfareDrives_ShowOnWebsite_DisplayOrder",
                table: "WelfareDrives",
                columns: new[] { "ShowOnWebsite", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_FundraisingCampaigns_ShowOnWebsite_DisplayOrder",
                table: "FundraisingCampaigns",
                columns: new[] { "ShowOnWebsite", "DisplayOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WelfareDrives_ShowOnWebsite_DisplayOrder",
                table: "WelfareDrives");

            migrationBuilder.DropIndex(
                name: "IX_FundraisingCampaigns_ShowOnWebsite_DisplayOrder",
                table: "FundraisingCampaigns");

            migrationBuilder.DropColumn(
                name: "ShowOnWebsite",
                table: "WelfareDrives");

            migrationBuilder.DropColumn(
                name: "ShowOnWebsite",
                table: "FundraisingCampaigns");
        }
    }
}
