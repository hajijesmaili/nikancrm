راهنمای اجرای امن‌تر NikanCRM با Docker روی سرور لینوکس
=====================================================

این نسخه برای اجرا پشت Nginx آماده شده است.
SQL Server به اینترنت باز نمی‌شود و فقط داخل شبکه Docker قابل دسترسی است.
خود برنامه هم فقط روی 127.0.0.1 سرور باز می‌شود تا Nginx به آن وصل شود.

1) روی سرور وارد مسیر پروژه شوید:

   cd /opt/nikancrm/NikanCRM

2) فایل env بسازید:

   cp .env.example .env
   nano .env

3) حتماً این دو رمز را در .env عوض کنید:

   SQL_PASSWORD
   ADMIN_PASSWORD

4) اجرا:

   docker compose up -d --build

5) مشاهده لاگ برنامه:

   docker compose logs -f nikancrm

6) تست روی خود سرور:

   curl http://127.0.0.1:50937

نکته امنیتی:
-------------
در docker-compose.yml پورت برنامه به شکل زیر bind شده است:

   127.0.0.1:50937:8080

یعنی از بیرون اینترنت مستقیم باز نیست. برای نمایش سایت باید Nginx را reverse proxy کنید.

نمونه کانفیگ Nginx:
-------------------

server {
    listen 80;
    server_name crm.example.com;

    location / {
        proxy_pass http://127.0.0.1:50937;
        proxy_http_version 1.1;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }
}

بعد از تست، SSL را با Certbot فعال کنید:

   certbot --nginx -d crm.example.com

دستورهای مفید:
---------------

توقف:
   docker compose down

شروع دوباره:
   docker compose up -d

حذف کامل دیتابیس و شروع از صفر:
   docker compose down -v

بکاپ دیتابیس:
   docker exec -it nikancrm-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$SQL_PASSWORD" -C

