using CPDLCServer.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CPDLCServer.PluginReleases;

// The table has one row or no rows. It is not in the settings table, so that the settings do not load the plugin zip.
public class ActivePluginConfiguration : IEntityTypeConfiguration<ActivePlugin>
{
    public const string IdProperty = "Id";

    public void Configure(EntityTypeBuilder<ActivePlugin> builder)
    {
        builder.ToTable("ActivePlugin");

        // The active plugin has no ID, so the key is a shadow property
        builder.Property<int>(IdProperty);
        builder.HasKey(IdProperty);

        builder.Property(p => p.Version).HasMaxLength(PluginRelease.MaxVersionLength);
        builder.Property(p => p.ActivatedByCid).HasMaxLength(VatsimCid.MaxLength);
    }
}
