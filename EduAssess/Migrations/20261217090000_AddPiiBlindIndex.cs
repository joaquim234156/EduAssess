using EduAssess.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduAssess.Migrations;

/// <summary>
/// NOVO (criptografia de CPF e telefone): só cria a coluna do índice cego do CPF (e o índice). As colunas Cpf e Telefone
/// continuam "text" — o que muda é o CONTEÚDO (agora cifrado), e isso é feito pelo DatabaseInitializer, que também
/// preenche CpfIndice dos usuários existentes. Não dá para fazer essa conversão em SQL puro porque a chave fica fora do banco.
/// </summary>
[DbContext(typeof(AppDbContext))]
[Migration("20261217090000_AddPiiBlindIndex")]
public partial class AddPiiBlindIndex : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "CpfIndice", table: "Users", type: "character varying(64)", maxLength: 64, nullable: true);
        migrationBuilder.CreateIndex(
            name: "IX_Users_CpfIndice", table: "Users", column: "CpfIndice");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Users_CpfIndice", table: "Users");
        migrationBuilder.DropColumn(name: "CpfIndice", table: "Users");
    }
}
