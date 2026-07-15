NikanCRM - Local Development Connection via SSH Tunnel

This version adds appsettings.Development.json for local development.

When the project runs with ASPNETCORE_ENVIRONMENT=Development, it uses:

Server=127.0.0.1,14333;Database=NikanCRMDb-1;User Id=sa;Password=PUT_YOUR_SA_PASSWORD_HERE;TrustServerCertificate=True;MultipleActiveResultSets=true

Before running the project locally:

1) Open an SSH tunnel and keep the CMD/PowerShell window open:

ssh -L 14333:172.21.0.2:1433 root@185.239.0.148

2) Open appsettings.Development.json and replace:

PUT_YOUR_SA_PASSWORD_HERE

with the real SA password.

3) Run the project locally using HTTP profile.

Important:
- appsettings.json still keeps LocalDB as the default fallback.
- appsettings.Production.json and Docker deployment settings were not changed.
- This setting is only for local development with the tunnel.
- If the SQL container IP changes, update the tunnel command IP from 172.21.0.2 to the new container IP.
