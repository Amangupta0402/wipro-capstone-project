namespace EventManagement.Web.Services;

public static class Ui
{
    public static string StatusBadge(string status) => status switch
    {
        "Published" or "Confirmed" or "Completed" => "bg-success",
        "Draft" or "Waitlisted" => "bg-warning text-dark",
        "Cancelled" => "bg-danger",
        _ => "bg-secondary"
    };
}
