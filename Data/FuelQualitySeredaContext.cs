using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FuelQualitySereda.Models;

namespace FuelQualitySereda.Data
{
    public class FuelQualitySeredaContext : DbContext
    {
        public FuelQualitySeredaContext (DbContextOptions<FuelQualitySeredaContext> options)
            : base(options)
        {
        }

        public DbSet<FuelQualitySereda.Models.FuelGrade> FuelGrades { get; set; } = default!;
    }
}
