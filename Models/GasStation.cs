using System.ComponentModel.DataAnnotations;

namespace FuelQualitySereda.Models;

public class GasStation
{
    public int Id { get; private set; }
    [MaxLength(100)]
    public string Name { get; private set; } = string.Empty;
    [MaxLength(100)]
    public string City { get; private set; } = string.Empty;
    [MaxLength(200)]
    public string Address { get; private set; } = string.Empty;
    [MaxLength(100)]
    public string Organization { get; private set; } = string.Empty;

    public bool UpdateDetails(string name, string city, string address, string organization)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100 ||
            string.IsNullOrWhiteSpace(city) || city.Length > 100 ||
            string.IsNullOrWhiteSpace(address) || address.Length > 200 ||
            string.IsNullOrWhiteSpace(organization) || organization.Length > 100)
            return false;

        Name = name.Trim();
        City = city.Trim();
        Address = address.Trim();
        Organization = organization.Trim();
        return true;
    }
}
