using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Interactions;
using System.Globalization;
using System.Linq;
using System.CommandLine;
using System.CommandLine.Parsing;

// Configure Chrome
var options = new ChromeOptions();
options.AddArgument("--start-maximized");

using var driver = new ChromeDriver(options);

// Navigate to Google Photos
driver.Navigate().GoToUrl("https://photos.google.com");

Console.WriteLine("Log in to Google Photos, then press ENTER...");
Console.ReadLine();

// Parse CLI options (manual parsing; System.CommandLine installed for future use)
var appOptions = ParseArgs(args);

// Help or validation
if (appOptions.ShowHelp)
{
    PrintUsage();
    return;
}
if (!ValidateOptions(appOptions))
{
    PrintUsage();
    return;
}

// If filters are provided, navigate to search view that respects them
NavigateToFilterView(driver, appOptions);

// Main loop — runs until no photos remain
while (true)
{
    if (!DeleteBatch(driver, appOptions))
    {
        Console.WriteLine("No more photos found. Deletion complete.");
        break;
    }

    await Task.Delay(3000);
}

// Finished execution


// ----------------------
// Local Functions
// ----------------------

bool DeleteBatch(IWebDriver driver, AppOptions opts)
{
    ScrollToBottom(driver);

    var photos = driver.FindElements(By.CssSelector("div[role='listitem']"));
    if (photos.Count == 0)
        return false;

    var actions = new Actions(driver);

    // Select first photo
    actions.Click(photos[0]).Perform();
    Thread.Sleep(500);

    // Shift-select last photo
    actions.KeyDown(Keys.Shift)
           .Click(photos[^1])
           .KeyUp(Keys.Shift)
           .Perform();
    Thread.Sleep(1000);

    if (opts.DryRun)
    {
        Console.WriteLine($"[Dry Run] Would delete {photos.Count} items currently visible.");
        Thread.Sleep(1000);
        return photos.Count > 0;
    }

    // Delete button (robust wait/click)
    if (!TryClick(driver, By.CssSelector("button[aria-label='Delete']"), TimeSpan.FromSeconds(10)))
        return false;
    Thread.Sleep(500);

    // Confirm delete (robust wait/click)
    TryClick(driver, By.CssSelector("button[aria-label='Move to trash']"), TimeSpan.FromSeconds(10));

    Thread.Sleep(3000);
    return true;
}

void ScrollToBottom(IWebDriver driver)
{
    long lastHeight = 0;

    while (true)
    {
        var js = (IJavaScriptExecutor)driver;
        js.ExecuteScript("window.scrollTo(0, document.body.scrollHeight);");

        Thread.Sleep(1500);

        var result = js.ExecuteScript("return document.body.scrollHeight;");
        long newHeight = result is null ? lastHeight : System.Convert.ToInt64(result);
        if (newHeight == lastHeight)
            break;

        lastHeight = newHeight;
    }
}

bool TryClick(IWebDriver driver, By by, TimeSpan timeout)
{
    var deadline = DateTime.UtcNow + timeout;
    while (DateTime.UtcNow < deadline)
    {
        try
        {
            var elt = driver.FindElements(by).FirstOrDefault();
            if (elt != null && elt.Displayed && elt.Enabled)
            {
                try
                {
                    elt.Click();
                    return true;
                }
                catch (WebDriverException)
                {
                    // transient state; retry until timeout
                }
            }
        }
        catch
        {
            // ignore transient DOM states and retry
        }

        Thread.Sleep(200);
    }

    return false;
}

// ----------------------
// Options & Navigation
// ----------------------

static AppOptions ParseArgs(string[] args)
{
    var opts = new AppOptions();
    for (int i = 0; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "-h":
            case "--help":
                opts.ShowHelp = true;
                break;
            case "--album":
                if (i + 1 < args.Length)
                {
                    opts.Album = args[++i];
                }
                break;
            case "--from":
                if (i + 1 < args.Length && DateTime.TryParseExact(args[++i], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var from))
                {
                    opts.From = from.Date;
                }
                else
                {
                    Console.WriteLine("--from expects date in yyyy-MM-dd format.");
                }
                break;
            case "--to":
                if (i + 1 < args.Length && DateTime.TryParseExact(args[++i], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var to))
                {
                    opts.To = to.Date;
                }
                else
                {
                    Console.WriteLine("--to expects date in yyyy-MM-dd format.");
                }
                break;
            case "--dry-run":
            case "--dryrun":
                opts.DryRun = true;
                break;
        }
    }

    return opts;
}

static void NavigateToFilterView(IWebDriver driver, AppOptions opts)
{
    var tokens = new List<string>();

    if (!string.IsNullOrWhiteSpace(opts.Album))
    {
        tokens.Add(opts.Album!);
    }
    if (opts.From.HasValue)
    {
        tokens.Add($"after:{opts.From.Value:yyyy-MM-dd}");
    }
    if (opts.To.HasValue)
    {
        tokens.Add($"before:{opts.To.Value:yyyy-MM-dd}");
    }

    if (tokens.Count == 0)
    {
        // No filters; stay on main view
        return;
    }

    var query = string.Join(" ", tokens);
    var url = "https://photos.google.com/search/" + Uri.EscapeDataString(query);
    Console.WriteLine($"Navigating to filtered view: {url}");
    driver.Navigate().GoToUrl(url);
    Thread.Sleep(2000);
}


static bool ValidateOptions(AppOptions opts)
{
    if (opts.From.HasValue && opts.To.HasValue && opts.From.Value > opts.To.Value)
    {
        Console.WriteLine("Error: --from date must not be later than --to date.");
        return false;
    }

    return true;
}

static void PrintUsage()
{
    Console.WriteLine("\nUsage: GooglePhotosBulkDelete [options]\n");
    Console.WriteLine("Options:");
    Console.WriteLine("  --album <name>         Filter by album/search term");
    Console.WriteLine("  --from yyyy-MM-dd      Filter to items on/after the date");
    Console.WriteLine("  --to yyyy-MM-dd        Filter to items on/before the date");
    Console.WriteLine("  --dry-run              Do not delete; only report");
    Console.WriteLine("  -h | --help            Show this help\n");
}

class AppOptions
{
    public string? Album { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public bool DryRun { get; set; }
    public bool ShowHelp { get; set; }
}
