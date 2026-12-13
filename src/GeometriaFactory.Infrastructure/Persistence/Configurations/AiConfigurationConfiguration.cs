using GeometriaFactory.Infrastructure.AI.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GeometriaFactory.Infrastructure.Persistence.Configurations;

/// <summary>La fila de la configuración de IA (`ADR-14016`). Nace vacía: la migración no siembra nada.</summary>
public sealed class AiConfigurationConfiguration : IEntityTypeConfiguration<AiConfigurationRow>
{
    public void Configure(EntityTypeBuilder<AiConfigurationRow> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ConfiguracionDeIa");
        builder.HasKey(row => row.Id);
        builder.Property(row => row.Id).HasColumnName("Id").ValueGeneratedNever();
        builder.Property(row => row.ServerKind).HasColumnName("TipoDeServidor").HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(row => row.Endpoint).HasColumnName("Direccion").HasMaxLength(512).IsRequired();
        builder.Property(row => row.Location).HasColumnName("DondeCorre").HasConversion<string>().HasMaxLength(24);
        builder.Property(row => row.EncryptedKey).HasColumnName("ClaveCifrada").HasMaxLength(4096);
        builder.Property(row => row.KeyFingerprint).HasColumnName("HuellaDeLaLlave").HasMaxLength(16);
        builder.Property(row => row.KeySavedAt).HasColumnName("ClaveCargadaEl");
        builder.Property(row => row.Model).HasColumnName("Modelo").HasMaxLength(256).IsRequired();
        builder.Property(row => row.Enabled).HasColumnName("Encendida").IsRequired();
        builder.Property(row => row.Hints).HasColumnName("Pistas").HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(row => row.Concepts).HasColumnName("Conceptos").HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(row => row.TimeoutSeconds).HasColumnName("TiempoSegundos").IsRequired();
        builder.Property(row => row.MaxObservations).HasColumnName("MaxObservaciones").IsRequired();
        builder.Property(row => row.KeepAlive).HasColumnName("Permanencia").HasMaxLength(16).IsRequired();
        builder.Property(row => row.ConnectionCheckedAt).HasColumnName("ConexionVerificadaEl");
        builder.Property(row => row.ConnectionResult).HasColumnName("ResultadoDeConexion").HasMaxLength(32);
        builder.Property(row => row.ModelCheckedAt).HasColumnName("ModeloVerificadoEl");
        builder.Property(row => row.ModelResult).HasColumnName("ResultadoDelModelo").HasMaxLength(32);
        builder.Property(row => row.UpdatedAt).HasColumnName("ActualizadaEl").IsRequired();
    }
}

/// <summary>Los cambios de la configuración de IA (`ADR-14016`, condición 9).</summary>
public sealed class AiConfigurationChangeConfiguration : IEntityTypeConfiguration<AiConfigurationChangeRow>
{
    public void Configure(EntityTypeBuilder<AiConfigurationChangeRow> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("CambioDeConfiguracionDeIa");
        builder.HasKey(row => row.Id);
        builder.Property(row => row.Id).HasColumnName("Id");
        builder.Property(row => row.At).HasColumnName("Cuando").IsRequired();
        builder.Property(row => row.AccountId).HasColumnName("CuentaId");
        builder.Property(row => row.Field).HasColumnName("Campo").HasMaxLength(48).IsRequired();
        builder.Property(row => row.Before).HasColumnName("Antes").HasMaxLength(512);
        builder.Property(row => row.After).HasColumnName("Despues").HasMaxLength(512);
    }
}
