using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CPDLCServer.PluginReleases;

public class PluginReleaseConfiguration : IEntityTypeConfiguration<PluginRelease>
{
    public void Configure(EntityTypeBuilder<PluginRelease> builder)
    {
        builder.ToTable("PluginReleases");

        builder.HasKey(r => r.Version);
        builder.Property(r => r.Version).HasMaxLength(PluginRelease.MaxVersionLength).ValueGeneratedNever();
        builder.Property(r => r.TagName).HasMaxLength(PluginRelease.MaxTagNameLength);
        builder.Property(r => r.Name).HasMaxLength(PluginRelease.MaxNameLength);
        builder.Property(r => r.AssetUrl).HasMaxLength(PluginRelease.MaxAssetUrlLength);
    }
}
