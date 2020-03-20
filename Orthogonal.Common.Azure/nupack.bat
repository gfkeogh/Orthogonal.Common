if "%UTYHOME%"=="" goto :eof
nuget pack Orthogonal.Common.Azure.csproj -Prop Configuration=Release -Verbosity Detailed -OutputDirectory \\CONDOR\shared\Nuget\orthogonal
pause