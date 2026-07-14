# Deployment Guide

## Vercel frontend

Set the project root to `frontend`, build command to `npm run build`, and output directory to `dist`. Configure `VITE_API_URL` with the public API base URL. Add an SPA rewrite from all non-file routes to `/index.html`.

## Azure App Service

Publish the API with `dotnet publish -c Release`. Configure:

- `ConnectionStrings__DefaultConnection`
- `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`
- `Cors__AllowedOrigins__0`
- SMTP settings
- `Database__UseEnsureCreated=false`

Create and review an EF Core migration, then apply it as a controlled deployment step. Persist Data Protection keys when multiple instances are used. Enable HTTPS-only, health checks, application logging, backups, and managed identity or a least-privilege SQL account.

## IIS

Install the ASP.NET Core Hosting Bundle, publish the API, create an application pool with **No Managed Code**, grant write access only to the upload/log directories, set environment variables through secure server configuration, install an HTTPS certificate, and reverse proxy the frontend separately.

## SQL Server

Do not use `sa` outside disposable local development. Create a dedicated database principal with the minimum permissions required. Back up before schema changes and rehearse rollback. Avoid applying destructive migrations automatically during application startup.
