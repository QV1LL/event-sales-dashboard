# Event Sales Dashboard API

## Base URL

| Environment | URL |
|---|---|
| Local (`dotnet run`) | `http://localhost:5173` |
| Local HTTPS | `https://localhost:7122` |
| Docker | `http://localhost:8080` |

## Conventions

- Request/response bodies are `application/json`.
- JSON property names are camelCase.
- Errors use [ProblemDetails](https://datatracker.ietf.org/doc/html/rfc7807) (`application/problem+json`).
- Authenticated endpoints require `Authorization: Bearer <accessToken>`.
- Refresh tokens are stored in an `HttpOnly`, `Secure`, `SameSite=Lax` cookie named `refreshToken`, scoped to `/api/auth`.

### Common: ProblemDetails

```json
{
  "title": "Invalid pagination parameters",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["Page must be greater than or equal to 1."]
}
```

### Common: PagedResponse

```json
{
  "items": [],
  "page": 1,
  "pageSize": 20,
  "totalCount": 0,
  "totalPages": 0
}
```

### Common: EventResponse

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Summer Music Festival",
  "description": "An open-air evening of live music.",
  "category": "Music",
  "location": "Kyiv, Ukraine",
  "beginAt": "2026-07-15T19:00:00+03:00",
  "organizers": ["Kyiv Music Group"]
}
```

---

## Auth

### POST `/api/auth/register`

Creates a user, issues an access token, and sets the refresh-token cookie.

**Auth:** anonymous

**Input**

```json
{
  "username": "john",
  "email": "john@example.com",
  "password": "P@ssw0rd!"
}
```

**Output — 200 OK**

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs..."
}
```

Also sets `Set-Cookie: refreshToken=...; HttpOnly; Secure; SameSite=Lax; Path=/api/auth`.

**Can return**

| Status | When |
|---|---|
| `200 OK` | User created |
| `401 Unauthorized` | Identity reports password mismatch / invalid token |
| `409 Conflict` | Email or username already exists, or concurrency conflict |
| `422 Unprocessable Entity` | Username/email validation failed, or other Identity validation errors |
| `500 Internal Server Error` | Token generation failed |

**Validation:** username and email must be non-empty; email must contain `@`; password must satisfy Identity rules (min 8 chars, unique email).

---

### POST `/api/auth/login`

Authenticates a user, issues an access token, and sets the refresh-token cookie.

**Auth:** anonymous

**Input**

```json
{
  "email": "john@example.com",
  "password": "P@ssw0rd!"
}
```

**Output — 200 OK**

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs..."
}
```

Also sets the `refreshToken` cookie.

**Can return**

| Status | When |
|---|---|
| `200 OK` | Credentials valid |
| `404 Not Found` | No user with the given email |
| `401 Unauthorized` | Invalid password or account locked out |
| `500 Internal Server Error` | Token generation failed |

---

### POST `/api/auth/refresh`

Rotates the refresh token and issues a new access token.

**Auth:** anonymous (uses `refreshToken` cookie)

**Input:** no body. Requires the `refreshToken` cookie.

**Output — 200 OK**

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs..."
}
```

The old refresh token is revoked and a new `refreshToken` cookie is set.

**Can return**

| Status | When |
|---|---|
| `200 OK` | Refresh succeeded |
| `401 Unauthorized` | Cookie missing/invalid token, token expired/revoked (all active tokens for that user are revoked and the cookie is deleted), or user no longer exists |
| `409 Conflict` | Token revocation failed (already revoked) |
| `500 Internal Server Error` | Token generation failed |

---

## Events

Pagination query parameters shared by list endpoints:

| Param | Type | Default | Rules |
|---|---|---|---|
| `page` | integer | `1` | must be `>= 1` |
| `pageSize` | integer | `20` | `1..100` |

Invalid pagination returns `422 Unprocessable Entity`.

### GET `/api/events`

Returns all events, newest `beginAt` first.

**Auth:** anonymous

**Input:** no body. Query: `page`, `pageSize`.

```http
GET /api/events?page=1&pageSize=20
```

**Output — 200 OK:** `PagedResponse<EventResponse>`, ordered by `beginAt` descending, then `id`.

**Can return**

| Status | When |
|---|---|
| `200 OK` | Success |
| `422 Unprocessable Entity` | Invalid `page` or `pageSize` |

---

### GET `/api/events/active`

Returns upcoming events (`beginAt > now`), soonest first.

**Auth:** anonymous

**Input:** no body. Query: `page`, `pageSize`.

```http
GET /api/events/active?page=1&pageSize=20
```

**Output — 200 OK:** `PagedResponse<EventResponse>`, ordered by `beginAt` ascending, then `id`.

**Can return**

| Status | When |
|---|---|
| `200 OK` | Success |
| `422 Unprocessable Entity` | Invalid `page` or `pageSize` |

---

### GET `/api/events/my`

Returns events owned by the current user.

**Auth:** Bearer token required

**Input:** no body. Query: `page`, `pageSize`.

```http
GET /api/events/my?page=1&pageSize=20
Authorization: Bearer <accessToken>
```

**Output — 200 OK:** `PagedResponse<EventResponse>`, ordered by `beginAt` descending, then `id`.

**Can return**

| Status | When |
|---|---|
| `200 OK` | Success |
| `401 Unauthorized` | Missing/invalid token, or the user id claim is not a valid GUID |
| `422 Unprocessable Entity` | Invalid `page` or `pageSize` |

---

### GET `/api/events/{id}`

Returns a single event.

**Auth:** anonymous

**Input:** no body/query. Path parameter: `id` (GUID).

```http
GET /api/events/3fa85f64-5717-4562-b3fc-2c963f66afa6
```

**Output — 200 OK:** `EventResponse`

**Can return**

| Status | When |
|---|---|
| `200 OK` | Event found |
| `404 Not Found` | Event does not exist (or `id` is not a valid GUID, so the route does not match) |

---

### POST `/api/events`

Creates an event owned by the current user.

**Auth:** Bearer token required

**Input**

```json
{
  "title": "Summer Music Festival",
  "description": "An open-air evening of live music featuring local and international bands.",
  "category": "Music",
  "location": "Kyiv, Ukraine",
  "beginAt": "2026-07-15T19:00:00+03:00"
}
```

**Output — 201 Created**

`Location: /api/events/{id}`

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Summer Music Festival",
  "description": "An open-air evening of live music featuring local and international bands.",
  "category": "Music",
  "location": "Kyiv, Ukraine",
  "beginAt": "2026-07-15T19:00:00+03:00"
}
```

Note: the create response does not include `organizers`; use `GET /api/events/{id}` to fetch them.

**Validation:** `title`, `description`, and `category` must be non-empty; `beginAt` must be in the future. `location` is currently not validated. `organizers` is not accepted by this endpoint.

**Can return**

| Status | When |
|---|---|
| `201 Created` | Event created |
| `400 Bad Request` | Malformed JSON |
| `401 Unauthorized` | Missing/invalid token or user cannot be resolved |
| `422 Unprocessable Entity` | Domain validation failed |
| `500 Internal Server Error` | Unexpected server/database error |

---

## Endpoint Summary

| Method | Route | Auth | Input |
|---|---|---|---|
| POST | `/api/auth/register` | Anonymous | username, email, password |
| POST | `/api/auth/login` | Anonymous | email, password |
| POST | `/api/auth/refresh` | Cookie | none |
| GET | `/api/events` | Anonymous | `page`, `pageSize` |
| GET | `/api/events/active` | Anonymous | `page`, `pageSize` |
| GET | `/api/events/my` | Bearer | `page`, `pageSize` |
| GET | `/api/events/{id}` | Anonymous | route `id` |
| POST | `/api/events` | Bearer | event JSON |
