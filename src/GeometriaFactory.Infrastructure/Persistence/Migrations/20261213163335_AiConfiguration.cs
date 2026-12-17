using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GeometriaFactory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AiConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CambioDeConfiguracionDeIa",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Cuando = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    CuentaId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Campo = table.Column<string>(type: "TEXT", maxLength: 48, nullable: false),
                    Antes = table.Column<string>(type: "TEXT", maxLength: 512, nullable: true),
                    Despues = table.Column<string>(type: "TEXT", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CambioDeConfiguracionDeIa", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConfiguracionDeIa",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false),
                    TipoDeServidor = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                    Direccion = table.Column<string>(type: "TEXT", maxLength: 512, nullable: false),
                    DondeCorre = table.Column<string>(type: "TEXT", maxLength: 24, nullable: true),
                    ClaveCifrada = table.Column<string>(type: "TEXT", maxLength: 4096, nullable: true),
                    HuellaDeLaLlave = table.Column<string>(type: "TEXT", maxLength: 16, nullable: true),
                    ClaveCargadaEl = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    Modelo = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    Encendida = table.Column<bool>(type: "INTEGER", nullable: false),
                    Pistas = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                    Conceptos = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                    TiempoSegundos = table.Column<double>(type: "REAL", nullable: false),
                    MaxObservaciones = table.Column<int>(type: "INTEGER", nullable: false),
                    Permanencia = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                    ConexionVerificadaEl = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    ResultadoDeConexion = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                    ModeloVerificadoEl = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    ResultadoDelModelo = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                    ActualizadaEl = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionDeIa", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CambioDeConfiguracionDeIa");

            migrationBuilder.DropTable(
                name: "ConfiguracionDeIa");
        }
    }
}
