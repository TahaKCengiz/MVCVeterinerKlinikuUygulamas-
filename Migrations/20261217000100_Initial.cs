using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PetVet.Data;
namespace PetVet.Migrations;
[DbContext(typeof(PetVetDb))]
[Migration("20261217000100_Initial")]
public class Initial : Migration {
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => PetVetMigrationModel.Build(modelBuilder, false);
    protected override void Up(MigrationBuilder migrationBuilder) {
        using var stream=typeof(Initial).Assembly.GetManifestResourceStream("PetVet.Migrations.Initial.sql")!;
        using var reader=new StreamReader(stream);
        foreach(var sql in reader.ReadToEnd().Split(';',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries)) migrationBuilder.Sql(sql+";");
    }
    protected override void Down(MigrationBuilder m) {
        foreach(var table in new[]{"Oturumlar","Asilar","Randevular","Hayvanlar","CalismaSaatleri","HekimUzmanliklar","HekimTedaviler","Tedaviler","Hekimler","Uzmanliklar","AspNetUserTokens","AspNetUserRoles","AspNetUserLogins","AspNetUserClaims","AspNetRoleClaims","AspNetUsers","AspNetRoles"})m.DropTable(table);
    }
}
