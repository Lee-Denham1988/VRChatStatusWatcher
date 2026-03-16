// Program.cs
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms; // For NotifyIcon
using System.Drawing;       // For SystemIcons
using static System.Net.Mime.MediaTypeNames;

class Program
{
    private static readonly HttpClient http = new HttpClient();
    private static string lastIndicator = "";
    private static HashSet<string> notifiedIncidents = new HashSet<string>();
    private static NotifyIcon notifyIcon;

    [STAThread]
    static async Task Main()
    {
        // Setup NotifyIcon (system tray icon)
        notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Information,
            Visible = true,
            Text = "VRChat Status Monitor"
        };

        Console.WriteLine("VRChat Status Monitor running...");
        Console.WriteLine("Polling every 60 seconds...\n");

        while (true)
        {
            try
            {
                await PollStatus();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error polling VRChat status: {ex.Message}");
                ShowNotification("VRChat Status Monitor", "Error fetching status.");
            }

            await Task.Delay(TimeSpan.FromSeconds(60));
        }
    }

    private static async Task PollStatus()
    {
        var response = await http.GetStringAsync("https://status.vrchat.com/api/v2/summary.json");
        var summary = JsonSerializer.Deserialize<StatusSummary>(response);

        // Overall status change
        if (summary.status.indicator != lastIndicator)
        {
            string message = $"Status changed: {summary.status.description}";
            Console.WriteLine($"[{DateTime.Now}] {message}");
            ShowNotification("VRChat Status", message);
            lastIndicator = summary.status.indicator;
        }

        // Check incidents
        if (summary.incidents != null)
        {
            foreach (var incident in summary.incidents)
            {
                if (!notifiedIncidents.Contains(incident.id))
                {
                    string message = $"{incident.name}\nImpact: {incident.impact}";
                    Console.WriteLine($"[{DateTime.Now}] Incident: {message}");
                    ShowNotification("VRChat Incident", message);
                    notifiedIncidents.Add(incident.id);
                }
            }
        }
    }

    private static void ShowNotification(string title, string message)
    {
        // Show balloon tip for 5 seconds
        notifyIcon.ShowBalloonTip(5000, title, message, ToolTipIcon.Info);

        // Process Windows messages to ensure the balloon shows immediately
        System.Windows.Forms.Application.DoEvents();
    }
}

// JSON models
public class StatusSummary
{
    public Status status { get; set; }
    public List<Incident> incidents { get; set; }
}

public class Status
{
    public string indicator { get; set; }
    public string description { get; set; }
}

public class Incident
{
    public string id { get; set; }
    public string name { get; set; }
    public string impact { get; set; }
}