using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckVisitApi.Data;
using TruckVisitApi.Models;

namespace TruckVisitApi.Controllers;

[ApiController]
[Route("api/visits")]
public class VisitsController(AppDbContext db) : ControllerBase
{
    /// <summary>
    /// POST /api/visits - Creates a new truck visit
    /// </summary>
    /// <remarks>
    /// Registers an arrival with truck, driver and activity information.
    /// </remarks>
    /// <response code="201">Visit created successfully.</response>
    /// <response code="400">The request contains invalid data.</response>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateVisitRequest request, CancellationToken ct)
    {
        try
        {
            var activities = request.Activities.Select(a =>
            {
                if (!Enum.TryParse<ActivityType>(a.Type, ignoreCase: true, out var type))
                    throw new ArgumentException(
                        $"Unknown activity type '{a.Type}'. Use 'Delivery' or 'Collection'.");

                return new Activity(type, a.UnitNumber);
            }).ToList();

            var visit = new TruckVisit(
                Guid.NewGuid(),
                request.TruckLicensePlate,
                new Driver(
                    request.Driver.FirstName,
                    request.Driver.LastName),
                activities,
                request.CreatedBy);

            db.Visits.Add(visit);

            await db.SaveChangesAsync(ct);

            return Created($"/api/visits/{visit.Id}", visit);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// GET /api/visits - Returns all truck visits
    /// </summary>
    /// <remarks>
    /// Visits are ordered by creation date with the newest first.
    /// </remarks>
    /// <response code="200">Visits returned successfully.</response>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var visits = await db.Visits
            .Include(v => v.Activities)
            .ToListAsync(ct);

        return Ok(visits.OrderByDescending(v => v.CreatedAt));
    }

    /// <summary>
    /// PATCH /api/visits/{id}/status - Updates the status of a truck visit
    /// </summary>
    /// <remarks>
    /// Statuses can only move forward or backward one stage at a time between PreRegistered, AtGate, OnSite and Completed.
    /// </remarks>
    /// <param name="id">Visit identifier.</param>
    /// <response code="200">Status updated successfully.</response>
    /// <response code="400">Invalid status transition.</response>
    /// <response code="404">Visit not found.</response>
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateStatusRequest request, CancellationToken ct)
    {
        var visit = await db.Visits
            .Include(v => v.Activities)
            .FirstOrDefaultAsync(v => v.Id == id, ct);

        if (visit is null)
            return NotFound(new { error = $"Visit '{id}' not found." });

        if (!Enum.TryParse<VisitStatus>(request.NewStatus, ignoreCase: true, out var newStatus))
        {
            return BadRequest(new
            {
                error = $"Unknown status '{request.NewStatus}'. Valid: PreRegistered, AtGate, OnSite, Completed."
            });
        }

        try
        {
            visit.UpdateStatus(newStatus, request.UpdatedBy);

            await db.SaveChangesAsync(ct);

            return Ok(visit);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}