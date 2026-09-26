using System.ComponentModel.DataAnnotations;
namespace ArmWrestlingSereda.Models
{
    public class Armwrestler
    {
        public int Id { get; set; }

        public string? Name { get; set; }

        public string? Country { get; set; }

        [Range(1, 120)]
        public int Age { get; set; }

        [Range(0.01, 1000)]
        public double Weight { get; set; }

        [Range(0, int.MaxValue)]
        public int Wins { get; set; }

        [Display(Name = "Preferred Arm")]
        public string? PreferredArm { get; set; }

        public string GetWeightCategory()
        {
            if (Weight <= 0)
                return "Не указана";

            return Weight <= 75 ? "До 75 кг" : Weight <= 95 ? "До 95 кг" : "Свыше 95 кг";
        }
    }
}
