using FuelQualitySereda.Contracts;
using FuelQualitySereda.Data;
using FuelQualitySereda.Models;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Services;

public class GasStationService(FuelQualitySeredaContext db)
    : CatalogCrud<GasStation, GasStationRequest>(
        db,
        (item, request) => item.UpdateDetails(request.Name, request.City, request.Address, request.Organization),
        id => db.QualityChecks.AnyAsync(check => check.GasStationId == id),
        "Заполните название, город, адрес и организацию.")
{ }
