namespace TruckVisitApi.Models;

public enum VisitStatus 
{
    PreRegistered, 
    AtGate, 
    OnSite, 
    Completed 
}
public enum ActivityType 
{
    Delivery,
    Collection 
}

public class Driver
{
    public Guid DriverId { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }

    private Driver()
    {
        DriverId = Guid.Empty;
        FirstName = string.Empty; 
        LastName = string.Empty; 
    }

    public Driver(string firstName, string lastName)
    {
        DriverId = Guid.NewGuid();
        if (string.IsNullOrWhiteSpace(firstName)) throw new ArgumentException("First name is required.", nameof(firstName));
        if (string.IsNullOrWhiteSpace(lastName)) throw new ArgumentException("Last name is required.", nameof(lastName));

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
    }
}

public class Activity
{
    public Guid ActivityId { get; private set; }
    public ActivityType Type { get; private set; }
    public string UnitNumber { get; private set; }

    private Activity() 
    {
        ActivityId = Guid.Empty;
        UnitNumber = string.Empty;
    }

    public Activity(ActivityType type, string unitNumber)
    {
        ActivityId = Guid.NewGuid();
        if (string.IsNullOrWhiteSpace(unitNumber))
            throw new ArgumentException("Unit number is required.", nameof(unitNumber));

        // Capitalize and strip spaces — "dfds 12345" becomes "DFDS12345"
        var normalized = unitNumber.Replace(" ", "").ToUpperInvariant();

        if (normalized.Any(c => !char.IsLetterOrDigit(c)))
            throw new ArgumentException("Unit number must contain only letters and digits.", nameof(unitNumber));

        Type = type;
        UnitNumber = normalized;
    }
}

public class TruckVisit
{
    private readonly List<Activity> _activities = [];

    public Guid Id { get; private set; }
    public VisitStatus Status { get; private set; }
    public string TruckLicensePlate { get; private set; }
    public Driver Driver { get; private set; }
    public IReadOnlyCollection<Activity> Activities => _activities.AsReadOnly();
    public DateTimeOffset CreatedAt { get; private set; }
    public string CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public string UpdatedBy { get; private set; }

    private TruckVisit()
    {
        Id = Guid.Empty;
        TruckLicensePlate = string.Empty;
        Driver = null!;
        CreatedBy = string.Empty;
        UpdatedBy = string.Empty;
    }
    public TruckVisit(Guid id, string plate, Driver driver, IEnumerable<Activity> activities, string createdBy)
    {
        if (id == Guid.Empty) throw new ArgumentException("Visit Id cannot be empty.", nameof(id));
        if (driver is null) throw new ArgumentNullException(nameof(driver));
        if (string.IsNullOrWhiteSpace(createdBy)) throw new ArgumentException("CreatedBy is required.", nameof(createdBy));

        // Capitalize and remove spaces
        var normalizedPlate = plate?
            .Replace(" ", "").ToUpperInvariant()
            ?? throw new ArgumentException("License plate is required.", nameof(plate));

        if (normalizedPlate.Any(c => !char.IsLetterOrDigit(c)))
            throw new ArgumentException("License plate is invalid.", nameof(plate));

        var list = activities?.ToList() ?? [];
        if (list.Count == 0)
            throw new ArgumentException("A visit must have at least one activity.", nameof(activities));

        Id = id;
        TruckLicensePlate = normalizedPlate;
        Driver = driver;
        Status = VisitStatus.PreRegistered; // All new visits start as PreRegistered
        CreatedBy = createdBy;
        UpdatedBy = createdBy;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
        _activities.AddRange(list);
    }

    // Status can move forward or backward by one stage only (e.g. PreRegistered <-> AtGate, AtGate <-> OnSite, OnSite <-> Completed)
    public void UpdateStatus(VisitStatus newStatus, string updatedBy)
    {
        if (string.IsNullOrWhiteSpace(updatedBy))
            throw new ArgumentException("UpdatedBy is required.", nameof(updatedBy));

        if (Math.Abs((int)newStatus - (int)Status) != 1)
            throw new InvalidOperationException(
                $"Cannot move from '{Status}' to '{newStatus}'. Statuses must progress one stage at a time.");

        Status = newStatus;
        UpdatedBy = updatedBy;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public record CreateVisitRequest(string TruckLicensePlate, DriverRequest Driver, IReadOnlyList<ActivityRequest> Activities, string CreatedBy);
public record DriverRequest(string FirstName, string LastName);
public record ActivityRequest(string Type, string UnitNumber);
public record UpdateStatusRequest(string NewStatus, string UpdatedBy);