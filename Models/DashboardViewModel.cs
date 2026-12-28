namespace KortyRezerwacje.Models;

// Dane dla dashboardu admina - nie jest tabelą w bazie, tylko "paczką" danych dla widoku
public class DashboardViewModel
{
    public int CourtsCount { get; set; }
    public int UsersCount { get; set; }
    public int PendingCount { get; set; }      // czekają na zatwierdzenie
    public int ActiveCount { get; set; }       // nadchodzące: oczekujące + zatwierdzone
    public int TodayCount { get; set; }        // aktywne na dziś
    public int FreeSlotsCount { get; set; }    // wolne przyszłe terminy
    public decimal ApprovedRevenue { get; set; }
    public List<CourtStat> CourtStats { get; set; } = new();
    public List<Reservation> LatestPending { get; set; } = new();
}

public class CourtStat
{
    public string Name { get; set; } = string.Empty;
    public int Reservations { get; set; }
    public decimal Revenue { get; set; }
}