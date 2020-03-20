if "%UTYHOME%"=="" goto :eof
nuget pack Orthogonal.Common.Basic.csproj -Prop Configuration=Release -Verbosity Detailed -OutputDirectory \\CONDOR\shared\Nuget\orthogonal
pause