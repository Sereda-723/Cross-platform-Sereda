using System.ComponentModel.DataAnnotations;
namespace ArmWrestlingSereda.Models
{
    public class Armwrestler
    {
        public int Id { get; set; }

        public string? Name { get; set; }

        public string? Country { get; set; }

        public int Age { get; set; }

        public double Weight { get; set; }

        public int Wins { get; set; }

        [Display(Name = "Preferred Arm")]
        public string? PreferredArm { get; set; }
    }
}