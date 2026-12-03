using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaBancario.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CriacaoSistemaBancario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "clientes",
                columns: table => new
                {
                    titular_id = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    nome = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    cpf = table.Column<string>(type: "varchar(15)", maxLength: 15, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    endereco = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    data_de_nascimento = table.Column<DateTime>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_clientes", x => x.titular_id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "api_usuarios",
                columns: table => new
                {
                    titular_id = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    senha_hash = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    criado_em = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_api_usuarios", x => x.titular_id);
                    table.ForeignKey(
                        name: "FK_api_usuarios_clientes_titular_id",
                        column: x => x.titular_id,
                        principalTable: "clientes",
                        principalColumn: "titular_id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "conta",
                columns: table => new
                {
                    conta_id = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    saldo = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false, defaultValue: 0m),
                    tipo_de_conta = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    titular = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    taxa_saque = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false, defaultValue: 2.50m),
                    rendimento_percentual = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: false, defaultValue: 0.5000m),
                    limite_emprestimo = table.Column<decimal>(type: "decimal(15,2)", precision: 15, scale: 2, nullable: false, defaultValue: 5000m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_conta", x => x.conta_id);
                    table.CheckConstraint("chk_conta_limite_nao_negativo", "limite_emprestimo >= 0");
                    table.CheckConstraint("chk_conta_rendimento_nao_negativo", "rendimento_percentual >= 0");
                    table.CheckConstraint("chk_conta_saldo_nao_negativo", "saldo >= 0");
                    table.CheckConstraint("chk_conta_taxa_nao_negativa", "taxa_saque >= 0");
                    table.ForeignKey(
                        name: "FK_conta_clientes_titular",
                        column: x => x.titular,
                        principalTable: "clientes",
                        principalColumn: "titular_id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "cartoes",
                columns: table => new
                {
                    cartao_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    conta_id = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    titular_cartao = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    numero_cartao = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    via_cartao = table.Column<string>(type: "varchar(6)", maxLength: 6, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    status_cartao = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    limite_cartao = table.Column<decimal>(type: "decimal(15,2)", precision: 15, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cartoes", x => x.cartao_id);
                    table.ForeignKey(
                        name: "FK_cartoes_clientes_titular_cartao",
                        column: x => x.titular_cartao,
                        principalTable: "clientes",
                        principalColumn: "titular_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cartoes_conta_conta_id",
                        column: x => x.conta_id,
                        principalTable: "conta",
                        principalColumn: "conta_id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "emprestimos",
                columns: table => new
                {
                    contrato_emprestimo = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    conta_solicitante = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    titular_conta = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    data_hora = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_emprestimos", x => x.contrato_emprestimo);
                    table.ForeignKey(
                        name: "FK_emprestimos_clientes_titular_conta",
                        column: x => x.titular_conta,
                        principalTable: "clientes",
                        principalColumn: "titular_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_emprestimos_conta_conta_solicitante",
                        column: x => x.conta_solicitante,
                        principalTable: "conta",
                        principalColumn: "conta_id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "transacoes",
                columns: table => new
                {
                    id_transacao = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    conta_id = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    tipo_movimentacao = table.Column<string>(type: "varchar(15)", maxLength: 15, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    valor_movimentacao = table.Column<decimal>(type: "decimal(15,2)", precision: 15, scale: 2, nullable: false),
                    data_movimentacao = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_transacoes", x => x.id_transacao);
                    table.CheckConstraint("chk_transacao_valor_positivo", "valor_movimentacao > 0");
                    table.ForeignKey(
                        name: "FK_transacoes_conta_conta_id",
                        column: x => x.conta_id,
                        principalTable: "conta",
                        principalColumn: "conta_id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_cartoes_conta_id",
                table: "cartoes",
                column: "conta_id");

            migrationBuilder.CreateIndex(
                name: "IX_cartoes_titular_cartao",
                table: "cartoes",
                column: "titular_cartao");

            migrationBuilder.CreateIndex(
                name: "IX_clientes_cpf",
                table: "clientes",
                column: "cpf",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_conta_titular",
                table: "conta",
                column: "titular");

            migrationBuilder.CreateIndex(
                name: "IX_emprestimos_conta_solicitante",
                table: "emprestimos",
                column: "conta_solicitante");

            migrationBuilder.CreateIndex(
                name: "IX_emprestimos_titular_conta",
                table: "emprestimos",
                column: "titular_conta");

            migrationBuilder.CreateIndex(
                name: "IX_transacoes_conta_id",
                table: "transacoes",
                column: "conta_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "api_usuarios");

            migrationBuilder.DropTable(
                name: "cartoes");

            migrationBuilder.DropTable(
                name: "emprestimos");

            migrationBuilder.DropTable(
                name: "transacoes");

            migrationBuilder.DropTable(
                name: "conta");

            migrationBuilder.DropTable(
                name: "clientes");
        }
    }
}
