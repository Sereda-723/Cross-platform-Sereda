using FuelQualitySereda.Contracts;
using FuelQualitySereda.Data;
using FuelQualitySereda.Models;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Services;

public class FuelGradeService(FuelQualitySeredaContext db)
    : CatalogCrud<FuelGrade, FuelGradeRequest>(
        db,
        (item, request) => item.UpdateDetails(request.Name, request.FuelType, request.Description),
        id => db.QualityChecks.AnyAsync(check => check.FuelGradeId == id),
        "Укажите название и допустимый вид топлива.")
{ }
