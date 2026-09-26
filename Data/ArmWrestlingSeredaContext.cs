using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ArmWrestlingSereda.Models;

namespace ArmWrestlingSereda.Data
{
    public class ArmWrestlingSeredaContext : DbContext
    {
        public ArmWrestlingSeredaContext (DbContextOptions<ArmWrestlingSeredaContext> options)
            : base(options)
        {
        }

        public DbSet<ArmWrestlingSereda.Models.Armwrestler> Armwrestler { get; set; } = default!;
        public DbSet<Tournament> Tournaments { get; set; } = default!;
        public DbSet<Participation> Participations { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Participation>()
                .HasIndex(p => new { p.ArmwrestlerId, p.TournamentId })
                .IsUnique();

            modelBuilder.Entity<Participation>()
                .HasOne(p => p.Armwrestler)
                .WithMany()
                .HasForeignKey(p => p.ArmwrestlerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Participation>()
                .HasOne(p => p.Tournament)
                .WithMany(t => t.Participations)
                .HasForeignKey(p => p.TournamentId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
