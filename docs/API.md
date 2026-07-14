# API Overview

Base path: `/api/v1`

## Authentication

- `POST /auth/register`
- `POST /auth/verify-email`
- `POST /auth/resend-verification`
- `POST /auth/login`
- `POST /auth/refresh`
- `POST /auth/logout`
- `POST /auth/logout-all`
- `POST /auth/forgot-password`
- `POST /auth/reset-password`
- `POST /auth/change-password`
- `GET /auth/me`

## Finance

- `GET|POST /categories`
- `PUT|DELETE /categories/{id}`
- `GET|POST /transactions`
- `GET|PUT|DELETE /transactions/{id}`
- `POST /transactions/{id}/receipt`
- `GET /transactions/{id}/receipt`
- `GET /transactions/export/csv`
- `GET /transactions/export/excel`
- `GET|POST /budgets`
- `GET|PUT|DELETE /budgets/{id}`
- `GET|POST /savings-goals`
- `GET|PUT|DELETE /savings-goals/{id}`
- `POST /savings-goals/{id}/contributions`
- `DELETE /savings-goals/{goalId}/contributions/{contributionId}`
- `GET /dashboard`
- `GET /reports`
- `GET /notifications`
- `PUT /notifications/{id}/read`
- `PUT /notifications/read-all`

## Profile and admin

- `GET|PUT /profile`
- `PUT /profile/preferences`
- `POST /profile/picture`
- `DELETE /profile/account`
- `GET /admin/stats`
- `GET /admin/users`
- `PUT /admin/users/{id}/status`
- `PUT /admin/users/{id}/roles`

Swagger is enabled in development at `/swagger`.
