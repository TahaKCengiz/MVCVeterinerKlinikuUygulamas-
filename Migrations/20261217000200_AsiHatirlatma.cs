using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PetVet.Data;
namespace PetVet.Migrations;
[DbContext(typeof(PetVetDb))]
[Migration("20261217000200_AsiHatirlatma")]
public class AsiHatirlatma : Migration {
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => PetVetMigrationModel.Build(modelBuilder, true);
    protected override void Up(MigrationBuilder m) {
        using var stream=typeof(AsiHatirlatma).Assembly.GetManifestResourceStream("PetVet.Migrations.AsiHatirlatma.sql")!;
        using var reader=new StreamReader(stream);
        foreach(var sql in reader.ReadToEnd().Split(';',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries)) m.Sql(sql+";");
    }
    protected override void Down(MigrationBuilder m) => m.DropTable("AsiHatirlatmalari");
}
