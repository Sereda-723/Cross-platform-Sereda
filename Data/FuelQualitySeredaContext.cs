using FuelQualitySereda.Models;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Data;

public class FuelQualitySeredaContext(DbContextOptions<FuelQualitySeredaContext> options)
    : DbContext(options)
{
    public DbSet<FuelGrade> FuelGrades => Set<FuelGrade>();
    public DbSet<GasStation> GasStations => Set<GasStation>();
    public DbSet<QualityCheck> QualityChecks => Set<QualityCheck>();
    public DbSet<FuelAssessment> FuelAssessments => Set<FuelAssessment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var checks = modelBuilder.Entity<QualityCheck>();
        checks.HasOne(c => c.FuelGrade).WithMany()
            .HasForeignKey(c => c.FuelGradeId).OnDelete(DeleteBehavior.Restrict);
        checks.HasOne(c => c.GasStation).WithMany()
            .HasForeignKey(c => c.GasStationId).OnDelete(DeleteBehavior.Restrict);
        checks.Property(c => c.Result).HasConversion<string>().HasMaxLength(20);
        checks.Property(c => c.CheckedAtUtc).HasConversion(
            value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
    }
}
