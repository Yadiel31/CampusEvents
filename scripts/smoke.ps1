param([string] $Configuration = 'Debug')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$url = 'http://127.0.0.1:51827'
$dll = "bin/$Configuration/net10.0/CampusEvents.dll"
if (-not (Test-Path -LiteralPath (Join-Path $root $dll))) { throw "Build the project before running smoke tests." }
$process = if ($IsWindows) {
    Start-Process dotnet -ArgumentList $dll,'--urls',$url -WorkingDirectory $root -WindowStyle Hidden -PassThru
} else {
    Start-Process dotnet -ArgumentList $dll,'--urls',$url -WorkingDirectory $root -PassThru
}
try {
    for ($i = 0; $i -lt 20; $i++) {
        try { $catalog = Invoke-WebRequest "$url/" -TimeoutSec 2; break }
        catch { if ($process.HasExited) { throw }; Start-Sleep -Milliseconds 350 }
    }
    if (-not $catalog -or $catalog.Content -notmatch 'Resume Workshop' -or $catalog.Content -match 'Planning Meeting') {
        throw 'The public catalogue did not show only public events.'
    }
    $search = Invoke-WebRequest "$url/?q=coding&category=Technology" -TimeoutSec 3
    if ($search.Content -notmatch 'Campus Coding Meetup' -or $search.Content -match 'Resume Workshop') { throw 'Search or category filter failed.' }
    $detail = Invoke-WebRequest "$url/Events/Details/1" -TimeoutSec 3
    if ($detail.Content -notmatch 'Bring a draft') { throw 'Event details failed.' }
    $draft = Invoke-WebRequest "$url/Events/Details/4" -SkipHttpErrorCheck -TimeoutSec 3
    if ($draft.StatusCode -ne 404) { throw 'Draft details must not be exposed.' }
    $firstPage = Invoke-WebRequest "$url/?category=Student%20Life" -TimeoutSec 3
    if ($firstPage.Content -notmatch 'Student Activity 10' -or $firstPage.Content -match 'Page 1 of 2') {
        throw 'Filtering before pagination failed.'
    }
    $secondPage = Invoke-WebRequest "$url/?page=2" -TimeoutSec 3
    if ($secondPage.Content -notmatch 'Page 2 of 2' -or $secondPage.Content -notmatch 'Student Activity 10' -or $secondPage.Content -match 'Resume Workshop') {
        throw 'Second catalogue page failed.'
    }
    $handler = [System.Net.Http.HttpClientHandler]::new()
    $handler.AllowAutoRedirect = $false
    $client = [System.Net.Http.HttpClient]::new($handler)
    $client.Timeout = [TimeSpan]::FromSeconds(3)
    try {
        $protected = $client.GetAsync("$url/Registrations").GetAwaiter().GetResult()
        if ([int]$protected.StatusCode -ne 302 -or $protected.Headers.Location.OriginalString -notmatch '/Account/Login') {
            throw 'Anonymous access must redirect to sign-in.'
        }
    } finally { $client.Dispose() }
    $login = Invoke-WebRequest "$url/Account/Login" -TimeoutSec 3
    if ($login.Content -notmatch '__RequestVerificationToken') { throw 'Sign-in form is missing anti-forgery protection.' }
    'PASS: catalogue, search/category, pagination, details, hidden draft, protected page, form token'
} finally {
    if (-not $process.HasExited) { Stop-Process -InputObject $process -ErrorAction SilentlyContinue }
}
