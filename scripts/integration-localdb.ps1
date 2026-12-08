$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root
$database = 'CampusEvents_Verify_' + [Guid]::NewGuid().ToString('N').Substring(0,12)
$existingConnection = [Environment]::GetEnvironmentVariable('ConnectionStrings__DefaultConnection')
$web='http://127.0.0.1:51839'
$pwd='Cems!'+[Guid]::NewGuid().ToString('N')+'A9'
$proc=$null
function Open-Page($session,[string]$path) {
    Invoke-WebRequest -Uri ($web+$path) -WebSession $session -SkipHttpErrorCheck -TimeoutSec 12
}
function Post-Page($session,[string]$path,$form,$origin) {
    if($origin.StatusCode -ne 200){throw "Form origin failed: $path ($($origin.StatusCode))"}
    $field=[regex]::Match($origin.Content,'<input[^>]+name="__RequestVerificationToken"[^>]*>')
    $token=[regex]::Match($field.Value,'value="([^"]+)"')
    if(-not $token.Success){throw "Missing anti-forgery token for $path"}
    $form['__RequestVerificationToken']=[Net.WebUtility]::HtmlDecode($token.Groups[1].Value)
    $result=Invoke-WebRequest -Uri ($web+$path) -WebSession $session -Method Post -Body $form -SkipHttpErrorCheck -TimeoutSec 15
    if($result.StatusCode -ne 200){throw "POST $path failed ($($result.StatusCode))"}
    $result
}
function Has($response,[string]$needle) {
    if($response.StatusCode -ne 200 -or -not $response.Content.Contains($needle)){
        throw "Expected '$needle'; page returned $($response.StatusCode)."
    }
}
function New-Account($session,[string]$email) {
    $page=Post-Page $session '/Account/Register' @{Email=$email;Password=$pwd} (Open-Page $session '/Account/Register')
    Has $page 'Sign out'
    Has $page 'My registrations'
}
function Login($session,[string]$email) {
    $page=Post-Page $session '/Account/Login' @{Email=$email;Password=$pwd} (Open-Page $session '/Account/Login')
    Has $page 'Sign out'
}
function Role($session,[string]$email,[bool]$grant) {
    $page=Open-Page $session ('/Admin/Organizer?email='+[uri]::EscapeDataString($email))
    Has $page 'Organizer access for'
    $key=[regex]::Match($page.Content,'name="id"\s+value="([^"]+)"')
    if(-not $key.Success){throw 'Missing role form account ID'}
    Post-Page $session '/Admin/OrganizerRole' @{id=$key.Groups[1].Value;grant=$grant.ToString()} $page
}
function New-Event($session,[string]$title,[int]$capacity) {
    $origin=Open-Page $session '/Organizer/Create'
    Has $origin 'Create event'
    $category=[regex]::Match($origin.Content,'<option value="([0-9]+)">Arts</option>')
    if(-not $category.Success){throw 'Could not find the Arts category'}
    $day=[DateTime]::UtcNow.AddDays(7).ToString('yyyy-MM-dd')
    $body=@{Title=$title;Description='Fictional end-to-end demonstration.';Location='Library';CategoryId=$category.Groups[1].Value;Capacity=$capacity;Starts=($day+'T10:00');Ends=($day+'T11:00')}
    $page=Post-Page $session '/Organizer/Create' $body $origin
    Has $page 'Draft created.'
    $href=[regex]::Match($page.Content,'href="/Events/Details/([0-9]+)"[^>]*>'+[regex]::Escape($title)+'</a>')
    if(-not $href.Success){throw "Could not locate saved event $title"}
    $href.Groups[1].Value
}
try {
    # Build a dedicated database name even when an approved external test instance is supplied.
    $base = [Environment]::GetEnvironmentVariable('CEMS_TEST_SQLSERVER')
    if ([string]::IsNullOrWhiteSpace($base)) {
        $base = 'Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true;Connect Timeout=20'
    }
    $target = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($base)
    if ($target.InitialCatalog -and $target.InitialCatalog -ine 'master') { throw 'CEMS_TEST_SQLSERVER must target master or omit Database.' }
    if ($target.AttachDBFilename) { throw 'Do not pass an attached database file.' }
    $target.InitialCatalog = $database
    $env:ConnectionStrings__DefaultConnection = $target.ConnectionString
    $env:CEMS_BOOTSTRAP_ADMIN_EMAIL='admin@campus.example'
    $env:CEMS_BOOTSTRAP_ADMIN_PASSWORD=$pwd
    dotnet ef database update --project CampusEvents.csproj --startup-project CampusEvents.csproj --no-build
    if($LASTEXITCODE -ne 0){throw 'Migration failed on the dedicated test database.'}
    dotnet 'bin/Debug/net10.0/CampusEvents.dll' --bootstrap
    if($LASTEXITCODE -ne 0){throw 'Could not create roles and the fictional administrator.'}
    Remove-Item Env:CEMS_BOOTSTRAP_ADMIN_PASSWORD,Env:CEMS_BOOTSTRAP_ADMIN_EMAIL
    $proc=Start-Process dotnet -ArgumentList 'bin/Debug/net10.0/CampusEvents.dll','--urls',$web -WindowStyle Hidden -WorkingDirectory $root -PassThru
    $guest=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
    for($i=0;$i -lt 24;$i++){
        try { $home=Open-Page $guest '/'; break }
        catch { if($proc.HasExited){throw}; Start-Sleep -Milliseconds 300 }
    }
    Has $home 'Upcoming events'
    $admin=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $owner=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $foreign=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $participant=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $peer=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
    Login $admin 'admin@campus.example'
    New-Account $owner 'owner@campus.example'
    New-Account $foreign 'foreign@campus.example'
    New-Account $participant 'participant@campus.example'
    New-Account $peer 'peer@campus.example'
    Has (Role $admin 'owner@campus.example' $true) 'Organizer access granted.'
    Has (Role $admin 'foreign@campus.example' $true) 'Organizer access granted.'
    Login $owner 'owner@campus.example'
    Login $foreign 'foreign@campus.example'
    $id=New-Event $owner 'Community Workshop' 1
    $private=Open-Page $foreign "/Events/Details/$id"
    if($private.StatusCode -ne 404 -or $private.Content.Contains('Community Workshop')) {throw 'Foreign organizer draft is not hidden'}
    $draft=New-Event $owner 'Temporary Draft' 5
    Has (Post-Page $owner "/Organizer/Delete/$draft" @{} (Open-Page $owner "/Organizer/Delete/$draft")) 'Event updated.'
    $deleted=Open-Page $owner "/Events/Details/$draft"
    if($deleted.StatusCode -ne 404){throw 'Draft was not deleted'}
    Has (Post-Page $owner "/Organizer/Publish/$id" @{} (Open-Page $owner '/Organizer')) 'Event updated.'
    Has (Open-Page $guest '/?q=Community&category=Arts') 'Community Workshop'
    Has (Open-Page $guest "/Events/Details/$id") '1 of 1 seats'
    $reserve=Open-Page $participant "/Events/Details/$id"
    $reservePeer=Open-Page $peer "/Events/Details/$id"
    Has (Post-Page $participant "/Registrations/Reserve/$id" @{} $reserve) 'Your place is reserved.'
    Has (Post-Page $participant "/Registrations/Reserve/$id" @{} $reserve) 'You already have a place for this event.'
    Has (Post-Page $peer "/Registrations/Reserve/$id" @{} $reservePeer) 'This event is full.'
    Has (Open-Page $guest "/Events/Details/$id") '0 of 1 seats'
    Has (Open-Page $owner "/Organizer/Roster/$id") 'participant@campus.example'
    Has (Post-Page $participant "/Registrations/Cancel/$id" @{} (Open-Page $participant '/Registrations')) 'Your registration was cancelled.'
    Has (Open-Page $guest "/Events/Details/$id") '1 of 1 seats'
    $panel=Open-Page $admin '/Admin'
    Has $panel 'Community Workshop'
    Has (Post-Page $admin '/Admin/SaveCategory' @{name='Outdoor'} $panel) 'Category saved.'
    $panel=Open-Page $admin '/Admin'
    $cat=[regex]::Match($panel.Content,'action="/Admin/SaveCategory/([0-9]+)"[^>]*>\s*<label>Name <input name="name" value="Outdoor"')
    if(-not $cat.Success){throw 'Missing newly created category'}
    $cid=$cat.Groups[1].Value
    Has (Post-Page $admin "/Admin/SaveCategory/$cid" @{name='Outdoor Activities'} $panel) 'Outdoor Activities'
    Has (Post-Page $admin "/Admin/DeleteCategory/$cid" @{} (Open-Page $admin '/Admin')) 'Category deleted.'
    Has (Role $admin 'foreign@campus.example' $false) 'Organizer access removed.'
    Has (Post-Page $admin "/Admin/Cancel/$id" @{} (Open-Page $admin '/Admin')) 'Event cancelled.'
    Has (Open-Page $guest "/Events/Details/$id") 'Cancelled'
    Has (Post-Page $participant '/Account/Logout' @{} (Open-Page $participant '/Registrations')) 'Create account'
    Write-Output "PASS: SQL migration and workflow checks; dedicated test database $database"
}
finally {
    if($proc -and -not $proc.HasExited){Stop-Process -InputObject $proc -ErrorAction SilentlyContinue}
    [Environment]::SetEnvironmentVariable('ConnectionStrings__DefaultConnection',$existingConnection)
    [Environment]::SetEnvironmentVariable('CEMS_BOOTSTRAP_ADMIN_PASSWORD',$null)
    [Environment]::SetEnvironmentVariable('CEMS_BOOTSTRAP_ADMIN_EMAIL',$null)
}
