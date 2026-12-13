using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

public class FindNearestInputDto
{
    [Range(-90, 90)]
    public double Latitude { get; set; }

    [Range(-180, 180)]
    public double Longitude { get; set; }

    public double RadiusKm { get; set; } = ContactsConsts.DefaultNearestRadiusKm;

    [Range(1, 100)]
    public int MaxResults { get; set; } = ContactsConsts.DefaultNearestMaxResults;

    public string? Category { get; set; }
}
