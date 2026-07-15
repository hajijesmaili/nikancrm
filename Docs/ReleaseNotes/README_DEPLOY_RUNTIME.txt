روش پیشنهادی وقتی سرور به NuGet دسترسی ندارد:

1) روی ویندوز/سیستم خودت داخل فولدر پروژه بزن:
   dotnet restore
   dotnet publish -c Release -o publish

2) این فایل‌ها/پوشه‌ها را روی سرور در یک مسیر مثل /opt/nikancrm بفرست:
   publish/
   Dockerfile.runtime
   docker-compose.runtime.yml
   .env.example

3) روی سرور:
   cp .env.example .env
   nano .env
   docker compose -f docker-compose.runtime.yml up -d --build

4) تست:
   curl -I http://127.0.0.1:50937

Nginx باید به http://127.0.0.1:50937 پروکسی شود.
