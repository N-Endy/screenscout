namespace DoomsDay.Api.Domain;

public enum PriceKind
{
    Unknown = 0,
    BaseTicket = 1,
    IncludesBundle = 2,
    IncludesFee = 3,
    EstimatedRange = 4
}

public enum AvailabilityStatus
{
    Unknown = 0,
    Available = 1,
    Limited = 2,
    SoldOut = 3
}

public enum ScrapeStatus
{
    Running = 0,
    Succeeded = 1,
    Failed = 2,
    Blocked = 3
}

public enum AlertChannel
{
    WebPush = 0,
    Email = 1,
    Both = 2
}

public enum ReportType
{
    WrongPrice = 0,
    SoldOut = 1,
    WrongTime = 2,
    BrokenLink = 3
}
