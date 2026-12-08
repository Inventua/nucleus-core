<#
  .SYNOPSIS
    Build Nucleus release packages, Docker images, and Developer Tools.
  .EXAMPLE
    .\publish-all.ps1 
    Build all release artifacts.
  .EXAMPLE
    .\publish-all.ps1 -publish docker
    Build just the Docker images.
  .EXAMPLE
    .\publish-all.ps1 -publish devtools 
    Publish just the developer tools.
	.EXAMPLE
    .\publish-all.ps1 -publish "profiles,devtools" 
    Publish the application and the developer tools but not the docker image.
  .DESCRIPTION
    Builds the Nucleus release packages, Docker images, and Developer Tools.
  .PARAMETER publish
    Default: "profiles, docker, devtools"
#>


param (
    [string]$publish = "profiles, docker, devtools"
)

[Flags()]
enum Components
{
    profiles = 1
    docker = 2
    devtools = 4
}

function WriteHeading {
    param (
        [string]$value = "",
        [ConsoleColor]$ForegroundColor = 'Black',
        [ConsoleColor]$BackgroundColor = 'White'
    )
    Write-Host $value.PadRight($Host.UI.RawUI.WindowSize.Width, " ")  -ForegroundColor $ForegroundColor -BackgroundColor $BackgroundColor
}

function GetVersion {
  param (
    [string]$path = ""
  )
  if (Test-Path -Path $Path\Nucleus.Core\core.build.targets)
  {
    [xml]$xml = Get-Content $Path\Nucleus.Core\core.build.targets

    $versionString = $xml.Project.PropertyGroup.Version[0]
    if ($versionString -ne $null) 
    {
      return [System.Version]$versionString
    }

    $versionString = $xml.Project.PropertyGroup.VersionPrefix[0]
    
    if ($versionString -ne $null) 
    {
      return [System.Version]$versionString
    }
    else
    {
      throw "Could not find version information in $Path\Nucleus.Core\core.build.targets"  
    }
  }
  else
  {
    throw "Could not find $Path\Nucleus.Core\core.build.targets"  
  }
}

function IsDockerRunning 
{
  try 
  {
    # Attempt to run a simple Docker command like 'docker info'
    # Redirect stderr to stdout to capture potential error messages
    $result = docker info 2>&1 | Out-String

    # Check if the output indicates an error (e.g., "error during connect"). We check for different error messages 
		# because they (docker) keep changing the error message.
    if ($result -match "failed to connect" -or $result -match "error during connect" -or $result -match "Cannot connect") 
    {
      Write-Host "Docker daemon is not running." -ForegroundColor Red
      return $false
    }
    else 
    {
      return $true
    }
  } 
  catch 
  {
    Write-Host "An error occurred while checking Docker status: $($_.Exception.Message)" -ForegroundColor Red
    return $false
  }
}

function BuildDockerImage {
    param (
    [string]$platform,
    [System.Version]$version
  )
  
  # read the dockerfile template
  $fileContent = Get-Content -Path ($solutionDirectory + "\Nucleus.Web\Utils\Docker\dockerfile.template") -Raw

  # replace The version token in the dockerfile template with the version
  $dockerBuildPath = (get-item $PSScriptRoot).fullname + "\bin\Docker"
  
  $token = "\[version\]"
  $fileContent = $fileContent -replace $token, $version.ToString()

  $token = "\[platform\]"
  $fileContent = $fileContent -replace $token, $platform

  if (!(Test-Path -Path $dockerBuildPath -PathType Container)) 
  {
    New-Item -Path ($dockerBuildPath + "\bin\Docker") -ItemType "directory"
  }
  # write the dockerfile to the build path (bin\Docker)
  Set-Content -Path ($dockerBuildPath + "\dockerfile") -Value $fileContent

  # copy the install sets and the nucleus-install.sh script to the docker build path
  Copy-Item -Path "Utils\Ubuntu\nucleus-install.sh" -Destination $dockerBuildPath
  Copy-Item -Path ("..\..\Publish\Release\Nucleus." + $version.ToString() + ".Install-linux_" + $platform + ".tar.gz") -Destination $dockerBuildPath

  # set the working directory to the docker build path
  Set-Location -Path $dockerBuildPath

  # create the image and copy it to the release directory
  $dockerImageFileName = "Nucleus." + $version.ToString() + ".Docker-linux_" + $platform + ".tar.gz"

  $cmd = "docker build -f dockerfile --no-cache --quiet --output type=docker,dest=" + $dockerImageFileName + " -t nucleus:" + $version + " ."
  Write-Host "  $cmd" -ForegroundColor DarkGray
  invoke-Expression ". $cmd"
	$exitCode = $LASTEXITCODE

	if ($exitcode -eq 0)
  {
		Copy-Item -Path ($dockerBuildPath + "\" + $dockerImageFileName) -Destination "..\..\..\..\Publish\Release\"

		# remove the docker build folder
		Remove-Item -Path $dockerBuildPath -Force -Recurse -ErrorAction SilentlyContinue  
	}
	else
	{
		Write-Host "Docker build command '$cmd' failed with exit code $exitCode" -ForegroundColor Red
	}

	# return to the original script directory
	Set-Location -Path $PSScriptRoot

	return $exitCode
}

# ----------------------------------------------------------------------------------------------------

# main
WriteHeading ""
WriteHeading " Nucleus 'Publish all'" 
WriteHeading " ---------------------"

$publisharg = [Components]$publish

$solutionDirectory = (get-item $PSScriptRoot).parent.fullname
$developerToolsDirectory = ((get-item $PSScriptRoot).parent.parent.fullname + "\Developer Tools")
$version = GetVersion ($solutionDirectory)
WriteHeading ""
WriteHeading " Version:                        $version" 
WriteHeading " Application Solution directory: $solutionDirectory" 
WriteHeading " Developer Tools directory:      $developerToolsDirectory" 

WriteHeading " Publishing:                     $publisharg" 
WriteHeading ""

# ----------------------------------------------------------------------------------------------------

# build application runtime-specific and portable install sets
if ($publisharg.HasFlag([Components]::profiles))
{
  $profiles = Get-ChildItem "Properties\PublishProfiles" -Filter *.pubxml

  Write-Host "`nPublishing" $profiles.Count "build profiles..."
  $profiles | Foreach-Object {
    $profile = $_.Name

    Write-Host "`n  Publishing $profile ..."

    # remove publish folder.  The DeleteExistingFiles property does not work from dotnet publish 
    Remove-Item "Publish" -Force -Recurse -ErrorAction SilentlyContinue

    # create install/upgrade set.  -warnAsMessage:NETSDK1198 suppresses NETSDK1198 warning for the Nucleus.WebAssembly project, which is caused by command-line parameters being 
    # incorrectly propagated by msbuild to "inner" builds
    $cmd = "dotnet publish -f net9.0 -nologo -c Release -verbosity:quiet -warnAsMessage:NETSDK1198 -property:PublishProfile=$profile ""-property:SolutionDir=$solutionDirectory"" Nucleus.Web.csproj"
    Write-Host "  $cmd" -ForegroundColor DarkGray
    Invoke-Expression ". $cmd"

		$exitCode = $LASTEXITCODE

		if ($exitcode -ne 0)
		{
			Write-Host "`n  Failed to publish $profile" -ForegroundColor Yellow
			exit 1
		}

    Write-Host "  Published $profile OK."
  }
  Write-Host "`nCompleted publishing build profiles."
}

# ----------------------------------------------------------------------------------------------------

# build Docker images
if ($publisharg.HasFlag([Components]::docker))
{
	$dockerPlatforms = @("x64", "arm64")

	Write-Host "`nPublishing" $dockerPlatforms.Count "Docker images ..."
  if (IsDockerRunning)
  {
    foreach ($dockerPlatform in $dockerPlatforms)
		{
			Write-Host "`n  Publishing Docker image for" $dockerPlatform " ..."
			if (BuildDockerImage -platform "$dockerPlatform" -version $version)
			{
				Write-Host "  Published Docker image for" $dockerPlatform "OK."
			}
			else
			{
				Write-Host "  Failed to publish Docker image for" $dockerPlatform -ForegroundColor Yellow
				exit 1
			}
    }
    Write-Host "`nCompleted Publishing docker images."
  }  
  else
  {
    Write-Host "`nSkipping Docker image build.  Docker is not running." -ForegroundColor Yellow
  }
}

# ----------------------------------------------------------------------------------------------------

if ($publisharg.HasFlag([Components]::devtools))
{
  # build developer Tools
  Write-Host "`nBuilding Developer Tools..."
  $developerToolsSolution = $developerToolsDirectory + "\Nucleus.DeveloperTools.sln"
	$devToolsCmd = "msbuild -nologo /nr:false /t:Build /p:Configuration=Release -restore -verbosity:quiet ""$developerToolsSolution"""
  $clearMsBuildCmd = "dotnet build-server shutdown"
  Write-Host "  $devToolsCmd" -ForegroundColor DarkGray
  Invoke-Expression ". $clearMsBuildCmd" *>$null
	Invoke-Expression ". $devToolsCmd"  

	$exitCode = $LASTEXITCODE

	if ($exitcode -ne 0)
	{
		Write-Host "  Failed to build Developer Tools" -ForegroundColor Yellow
		exit 1
	}

  Write-Host "`nCompleted Publishing Developer tools."
}

# ----------------------------------------------------------------------------------------------------

WriteHeading "`n" white blue
WriteHeading " Published $publisharg (operation complete)." white blue
WriteHeading "" white blue
Write-Host "`n"