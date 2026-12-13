param(
    [switch]$EncodeOnly,
    [string]$UnityPath='D:\PICO\UnityEditors\6000.3.30f1\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
Push-Location $root
try{
    if(!$EncodeOnly){
        if(Test-Path -LiteralPath "$root/Temp/UnityLockfile"){throw 'Close the project before batch capture.'}
        New-Item -ItemType Directory -Path Logs -Force | Out-Null
        $job=Start-Process -FilePath $UnityPath -WindowStyle Hidden -Wait -PassThru -ArgumentList @(
            '-batchmode','-quit','-projectPath',"`"$root`"",'-buildTarget','Android',
            '-executeMethod','CaptureOrgans.Run','-logFile','Logs/OrganCapture.log')
        if($job.ExitCode){throw 'See Logs/OrganCapture.log'}
    }
    python Tools/MixPass.py --organs
    if($LASTEXITCODE){throw 'Mix failed'}
    $n=[int]((Get-Content Logs/OrganPreview/cues.txt -Tail 1).Split(' ')[0])
    ffmpeg -loglevel error -y -framerate 24 -i Logs/OrganPreview/%04d.jpg -i Logs/OrganPreview/track.wav -map 0:v -map 1:a -frames:v $n -shortest -c:v libx264 -preset fast -crf 16 -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart Logs/Organs.mp4
    if($LASTEXITCODE){throw 'Encoding failed'}
    ffmpeg -v error -xerror -i Logs/Organs.mp4 -f null -
    if($LASTEXITCODE){throw 'Decode failed'}
    ffprobe -v error -show_entries stream=duration,nb_frames,width,height,channels -of compact Logs/Organs.mp4
}finally{Pop-Location}
