using Microsoft.EntityFrameworkCore;
using ArmWrestlingSereda.Data;

namespace ArmWrestlingSereda.Models
{
    public static class SeedData
    {
        public static void Initialize(IServiceProvider serviceProvider)
        {
            using (var context = new ArmWrestlingSeredaContext(
                serviceProvider.GetRequiredService<
                    DbContextOptions<ArmWrestlingSeredaContext>>()))
            {
                // Если спортсмены уже существуют,
                // повторно данные не добавляем.
                if (context.Armwrestler.Any())
                {
                    return;
                }

                context.Armwrestler.AddRange(
                    new Armwrestler
                    {
                        Name = "Alex Carter",
                        Country = "USA",
                        Age = 28,
                        Weight = 95,
                        Wins = 18,
                        PreferredArm = "Right"
                    },

                    new Armwrestler
                    {
                        Name = "Ivan Petrov",
                        Country = "Russia",
                        Age = 31,
                        Weight = 105,
                        Wins = 24,
                        PreferredArm = "Right"
                    },

                    new Armwrestler
                    {
                        Name = "Mark Novak",
                        Country = "Serbia",
                        Age = 26,
                        Weight = 90,
                        Wins = 15,
                        PreferredArm = "Left"
                    },

                    new Armwrestler
                    {
                        Name = "Daniel Smith",
                        Country = "Canada",
                        Age = 34,
                        Weight = 115,
                        Wins = 29,
                        PreferredArm = "Right"
                    }
                );

                context.SaveChanges();
            }
        }
    }
}