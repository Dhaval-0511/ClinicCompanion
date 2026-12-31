# Host a personal ClinicCompanion demo

Use fictional data only. This setup uses managed services without Docker. Verify the price in each dashboard before enabling anything. The [Vercel Hobby plan](https://vercel.com/pricing) is for personal, non-commercial projects. [Azure App Service F1](https://azure.microsoft.com/en-us/pricing/details/app-service/windows/) provides 60 CPU minutes per day and 1 GB of storage for testing. Free services can sleep or hit limits. They are unsuitable for a live clinic.

## 1. Prepare Neon PostgreSQL

- Open the [Neon console](https://console.neon.tech/). Use a Free project. Reset any password previously shared in chat, then update any existing consumers of that password.
- In **Connect**, choose the correct branch, database and **direct** host. Connect using psql from the repository root. Replace the placeholders and enter the owner password at the prompt.

```powershell
psql -X -W "host=HOST dbname=DATABASE user=OWNER sslmode=verify-full sslrootcert=system channel_binding=require"
```

Check the target before changing it.

```sql
SELECT current_database(), to_regclass('clinic.appointments');
```

If the table exists, **skip both baseline scripts**. Check the existing schema and grants against [the database notes](server/database/README.md). Back up existing data before changes. Only for an empty, new database in a fresh project, run these commands in the same psql session, stopping on any error.

```
\i server/database/rehearse.sql
\i server/database/deploy.sql
```

For new service logins, use SQL to keep [Neon administrative privileges](https://neon.com/docs/reference/compatibility) separate. Skip creation if the roles already exist and verify their grants. Use two different generated passwords at the prompts. Do not use the owner login in Azure.

```sql
CREATE ROLE clinic_api LOGIN;
CREATE ROLE clinic_reader LOGIN;
GRANT cars_runtime TO clinic_api;
GRANT cars_audit_reader TO clinic_reader;
\password clinic_api
\password clinic_reader
\q
```

## 2. Create the API host

In the [Azure portal](https://portal.azure.com/), create a Web App. Choose a subscription, resource group, unique app name, **Code**, **.NET 10**, **Windows** and **Free F1**. Choose an available region near the database. Skip optional paid services and monitoring. If F1 is unavailable, check another region or stop before accepting a paid plan. Enable HTTPS Only. Copy the exact default hostname from Overview.

## 3. Connect the frontend

Import the GitHub repository into Vercel. Choose **client** as the root, **Vite** as the framework, `npm run build` as the build command and `dist` as the output. Copy your stable production URL. The first deployment will lack the API until you configure routing.

Create `client/vercel.json` with the following content. Replace AZURE-HOST with the hostname copied from Azure, without a scheme or trailing slash. Commit that file and push to main. Vercel redeploys the client.

```json
{
  "rewrites": [
    { "source": "/api/:path*", "destination": "https://AZURE-HOST/api/:path*" },
    { "source": "/(.*)", "destination": "/index.html" }
  ]
}
```

The [API rewrite](https://vercel.com/docs/routing/rewrites) keeps requests and the strict refresh cookie on the frontend site. The [SPA fallback](https://vercel.com/docs/frameworks/frontend/vite) lets visitors refresh pages such as /sign-in. Keep API caching off. The frontend uses relative /api/v1 URLs. Never place database, JWT or mail secrets in Vercel frontend variables.

## 4. Configure the API privately

In Azure App Service, open **Settings → Environment variables → App settings**. Enter the following values. Replace every placeholder. Use the actual Vercel address without a trailing slash. For the storage folder use the absolute Windows path under the app's [persistent HOME directory](https://learn.microsoft.com/en-us/azure/app-service/operating-system-functionality), outside site/wwwroot. Check the HOME value in Azure's Kudu console with `echo %HOME%`.

```text
ASPNETCORE_ENVIRONMENT=Production
Clinic__Origin=https://YOUR-PROJECT.vercel.app
ConnectionStrings__Default=Host=HOST;Database=DATABASE;Username=clinic_api;Password=API_PASSWORD;SSL Mode=VerifyFull;Channel Binding=Require
ConnectionStrings__Audit=Host=HOST;Database=DATABASE;Username=clinic_reader;Password=READER_PASSWORD;SSL Mode=VerifyFull;Channel Binding=Require
Jwt__Key=UNIQUE_RANDOM_SECRET_OF_AT_LEAST_32_BYTES
Storage__Root=C:\home\data\clinic-files
Mail__Host=smtp-relay.brevo.com
Mail__Port=587
Mail__User=SMTP_LOGIN
Mail__Password=SMTP_KEY
Mail__From=VERIFIED_SENDER_EMAIL
```

For password reset emails, verify your sender and generate a [Brevo SMTP key](https://help.brevo.com/hc/en-us/articles/7924908994450-Send-transactional-emails-using-Brevo-SMTP). Check [free email limits](https://help.brevo.com/hc/en-us/articles/208580669-FAQs-What-are-the-limits-of-the-Free-plan). Redis is optional for this single-instance demo.

For a database without an administrator, set `Seed__AdminEmail`, `Seed__Phone` and `Seed__Password` for the first startup only. Use a new address and a strong unique password. Leave `Seed__Fixtures` unset. Save the settings.

## 5. Publish the backend

Install the .NET 10 SDK and Azure CLI. Open PowerShell in the repository root. Run each command separately and stop on errors. The ZIP must contain the published files at its root.

```powershell
. .\server\dev.ps1 env
dotnet restore Clinic.slnx --locked-mode
dotnet publish src/Clinic.Api -c Release --no-restore -o .local/azure-publish
Compress-Archive -Path .local/azure-publish/* -DestinationPath .local/cars-api.zip -Force
az login
az webapp deploy --resource-group YOUR_GROUP --name YOUR_APP --src-path .local/cars-api.zip --type zip
```

The first command changes into the server folder and sets local build paths. Only upload the ZIP. Keep the rest of .local private. See the [Azure .NET quickstart](https://learn.microsoft.com/en-us/azure/app-service/quickstart-dotnetcore) and [ZIP deployment instructions](https://learn.microsoft.com/en-us/azure/app-service/app-service-deploy-zip).

## 6. Verify the deployment

1. Open https://AZURE-HOST/health and check for healthy status. Open https://YOUR-PROJECT.vercel.app/api/v1/doctors and verify a JSON response.
2. Sign in as the administrator. Remove the three bootstrap settings from Azure and restart the app. Add a fictional doctor, specialty and working hours if needed.
3. Register a test patient. Book a visit, reload the page, check sign-out, and test reset email delivery. Verify a file can be opened after restarting Azure.
4. Check the public directory, appointment confirmation, medical records and admin logs. If authentication is throttled, wait one minute. The API uses IP-based limits, so check how shared proxy traffic affects concurrent users before wider testing.

Cloud services require separate setup and verification. Review data protection, backups, retention, access controls and applicable privacy requirements before any real use.
