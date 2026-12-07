# Event Sales Dashboard API

## Base URL

| Environment | URL |
|---|---|
| Local HTTP (`dotnet run`) | `http://localhost:80` |
| Local HTTPS (`dotnet run`) | `https://localhost:443` |
| Docker | `http://localhost:8080` |

## Conventions

- Request/response bodies are `application/json` unless noted otherwise (image upload uses `multipart/form-data`).
- JSON property names are camelCase.
- Errors use [ProblemDetails](https://datatracker.ietf.org/doc/html/rfc7807) (`application/problem+json`).
- Authenticated endpoints require `Authorization: Bearer <accessToken>`.
- A missing or invalid bearer token produces a framework `401` with title `Unauthorized`. The `401` examples in endpoint sections show the handler-level variant (`Invalid user credentials`) returned when the token is valid but its user id claim is unusable.
- Refresh tokens are stored in an `HttpOnly`, `Secure`, `SameSite=Lax` cookie named `refreshToken`, scoped to `/api/auth`.
- Soft-deleted entities (`DeletedAt` set) are excluded from all reads. Only `Image` is physically deleted, and only through the explicit image delete/replace endpoints.
- Image URLs in responses are S3 presigned URLs valid for **1 day**.
- Unhandled exceptions produce `500` with title `An error occurred while processing your request.`; development builds may include exception details.

### Common: ProblemDetails

All error responses share this shape. `detail`, `errors`, and `traceId` may be omitted depending on the failure.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Invalid pagination parameters",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["Page must be greater than or equal to 1."],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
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
  "endAt": "2026-07-15T23:00:00+03:00",
  "organizers": ["Kyiv Music Group"],
  "image": {
    "thumb": "https://storage.example.com/images/abc/thumb.webp?...",
    "md": "https://storage.example.com/images/abc/md.webp?...",
    "lg": "https://storage.example.com/images/abc/lg.webp?...",
    "width": 1600,
    "height": 900
  }
}
```

`endAt` and `image` are nullable. Presigned image URLs expire after 1 day.

### Common: AddEventResponse

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Summer Music Festival",
  "description": "An open-air evening of live music.",
  "category": "Music",
  "location": "Kyiv, Ukraine",
  "beginAt": "2026-07-15T19:00:00+03:00",
  "endAt": "2026-07-15T23:00:00+03:00"
}
```

### Common: TicketResponse

```json
{
  "id": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
  "targetEventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "price": 49.99,
  "code": "AB12CD",
  "stock": 100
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

**Success — 200 OK**

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs..."
}
```

Also sets `Set-Cookie: refreshToken=...; HttpOnly; Secure; SameSite=Lax; Path=/api/auth`.

**Failure — 401 Unauthorized**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Invalid credentials or token",
  "status": 401,
  "detail": "Passwords must have at least one non alphanumeric character.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 409 Conflict**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.9",
  "title": "User already exists",
  "status": 409,
  "detail": "A user with the provided email or username already exists.",
  "errors": ["DuplicateEmail"],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "User validation failed",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["Email format is invalid."],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 500 Internal Server Error**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Token generation failed",
  "status": 500,
  "detail": "Failed to generate token pair.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Validation:** username and email must be non-empty; email must contain `@`; password must satisfy Identity rules (min 8 chars, unique email). The 422 example above is for `User.Create` failures; Identity validation failures return 422 with title `User registration failed`. A concurrent identity update returns 409 with title `Concurrency conflict`.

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

**Success — 200 OK**

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs..."
}
```

Also sets the `refreshToken` cookie.

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "User not found",
  "status": 404,
  "detail": "User with email john@example.com does not exist",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 401 Unauthorized**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Invalid credentials",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 500 Internal Server Error**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Token generation failed",
  "status": 500,
  "detail": "Failed to generate token pair.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

### POST `/api/auth/refresh`

Rotates the refresh token and issues a new access token.

**Auth:** anonymous (uses `refreshToken` cookie)

**Input:** no body. Requires the `refreshToken` cookie.

```http
POST /api/auth/refresh
Cookie: refreshToken=...
```

**Success — 200 OK**

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs..."
}
```

The old refresh token is revoked and a new `refreshToken` cookie is set.

**Failure — 401 Unauthorized (missing/invalid cookie)**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Invalid credentials",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 401 Unauthorized (expired/revoked token)**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Refresh token is no longer active",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

All active tokens for that user are revoked and the cookie is deleted.

**Failure — 401 Unauthorized (user missing)**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Invalid user credentials",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 409 Conflict**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.9",
  "title": "Token revocation failed",
  "status": 409,
  "errors": ["Refresh token is already revoked."],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 500 Internal Server Error**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Token generation failed",
  "status": 500,
  "detail": "Failed to generate token pair.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

## Events

Pagination query parameters shared by list endpoints:

| Param | Type | Default | Rules |
|---|---|---|---|
| `page` | integer | `1` | must be `>= 1` |
| `pageSize` | integer | `20` | `1..100` |

Malformed query values (for example `page=abc`) fail model binding and return the common `400` ProblemDetails body.

### GET `/api/events`

Returns all non-deleted events, newest `beginAt` first.

**Auth:** anonymous

**Input:** no body. Query: `page`, `pageSize`.

```http
GET /api/events?page=1&pageSize=20
```

**Success — 200 OK**

```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "title": "Summer Music Festival",
      "description": "An open-air evening of live music.",
      "category": "Music",
      "location": "Kyiv, Ukraine",
      "beginAt": "2026-07-15T19:00:00+03:00",
      "endAt": "2026-07-15T23:00:00+03:00",
      "organizers": ["Kyiv Music Group"],
      "image": {
        "thumb": "https://storage.example.com/images/abc/thumb.webp?...",
        "md": "https://storage.example.com/images/abc/md.webp?...",
        "lg": "https://storage.example.com/images/abc/lg.webp?...",
        "width": 1600,
        "height": 900
      }
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

Ordered by `beginAt` descending, then `id`.

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Invalid pagination parameters",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["Page must be greater than or equal to 1."],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

### GET `/api/events/active`

Returns upcoming non-deleted events (`beginAt > now`), soonest first.

**Auth:** anonymous

**Input:** no body. Query: `page`, `pageSize`.

```http
GET /api/events/active?page=1&pageSize=20
```

**Success — 200 OK**

```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "title": "Summer Music Festival",
      "description": "An open-air evening of live music.",
      "category": "Music",
      "location": "Kyiv, Ukraine",
      "beginAt": "2026-07-15T19:00:00+03:00",
      "endAt": "2026-07-15T23:00:00+03:00",
      "organizers": ["Kyiv Music Group"],
      "image": null
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

Ordered by `beginAt` ascending, then `id`.

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Invalid pagination parameters",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["PageSize must be between 1 and 100."],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

### GET `/api/events/my`

Returns non-deleted events owned by the current user.

**Auth:** Bearer token required

**Input:** no body. Query: `page`, `pageSize`.

```http
GET /api/events/my?page=1&pageSize=20
Authorization: Bearer <accessToken>
```

**Success — 200 OK**

```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "title": "Summer Music Festival",
      "description": "An open-air evening of live music.",
      "category": "Music",
      "location": "Kyiv, Ukraine",
      "beginAt": "2026-07-15T19:00:00+03:00",
      "endAt": null,
      "organizers": [],
      "image": null
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

Ordered by `beginAt` descending, then `id`.

**Failure — 401 Unauthorized**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Invalid user credentials",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Invalid pagination parameters",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["Page must be greater than or equal to 1."],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

### GET `/api/events/{id}`

Returns a single non-deleted event.

**Auth:** anonymous

**Input:** no body/query. Path parameter: `id` (GUID).

```http
GET /api/events/3fa85f64-5717-4562-b3fc-2c963f66afa6
```

**Success — 200 OK**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Summer Music Festival",
  "description": "An open-air evening of live music.",
  "category": "Music",
  "location": "Kyiv, Ukraine",
  "beginAt": "2026-07-15T19:00:00+03:00",
  "endAt": "2026-07-15T23:00:00+03:00",
  "organizers": ["Kyiv Music Group"],
  "image": {
    "thumb": "https://storage.example.com/images/abc/thumb.webp?...",
    "md": "https://storage.example.com/images/abc/md.webp?...",
    "lg": "https://storage.example.com/images/abc/lg.webp?...",
    "width": 1600,
    "height": 900
  }
}
```

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Event not found",
  "status": 404,
  "detail": "Event with it 3fa85f64-5717-4562-b3fc-2c963f66afa6 not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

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
  "beginAt": "2026-07-15T19:00:00+03:00",
  "endAt": "2026-07-15T23:00:00+03:00"
}
```

`endAt` is optional.

**Success — 201 Created**

`Location: /api/events/{id}`

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Summer Music Festival",
  "description": "An open-air evening of live music featuring local and international bands.",
  "category": "Music",
  "location": "Kyiv, Ukraine",
  "beginAt": "2026-07-15T19:00:00+03:00",
  "endAt": "2026-07-15T23:00:00+03:00"
}
```

**Failure — 400 Bad Request**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 401 Unauthorized**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "User is unauthorized",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Event validation failed",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["Event begin date must be in the future"],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 500 Internal Server Error**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "An error occurred while processing your request.",
  "status": 500,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Validation:** `title`, `description`, and `category` must be non-empty; `beginAt` must be in the future; `endAt`, when provided, must be after `beginAt`. `location` is currently not validated. `organizers` is not accepted by this endpoint.

---

### PATCH `/api/events/{eventId}/organizers`

Replaces the event's organizer list.

**Auth:** Bearer token required (event owner only)

**Input**

```http
PATCH /api/events/3fa85f64-5717-4562-b3fc-2c963f66afa6/organizers
Authorization: Bearer <accessToken>
```

```json
{
  "organizers": ["Kyiv Music Group", "City Events"]
}
```

**Success — 200 OK**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Summer Music Festival",
  "description": "An open-air evening of live music.",
  "category": "Music",
  "location": "Kyiv, Ukraine",
  "beginAt": "2026-07-15T19:00:00+03:00",
  "endAt": "2026-07-15T23:00:00+03:00",
  "organizers": ["Kyiv Music Group", "City Events"],
  "image": null
}
```

**Failure — 400 Bad Request**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 401 Unauthorized**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Invalid user credentials",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 403 Forbidden**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.3",
  "title": "Cannot modify not owned event",
  "status": 403,
  "detail": "User is not owner of 3fa85f64-5717-4562-b3fc-2c963f66afa6 event.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Event not found",
  "status": 404,
  "detail": "Event with it 3fa85f64-5717-4562-b3fc-2c963f66afa6 not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Error while update event",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["Organizer name cannot contain semicolon char"],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Validation:** organizer names must be non-empty (`Cannot add empty organizer name`) and cannot contain `;` (`Organizer name cannot contain semicolon char`).

---

### PUT `/api/events/{eventId}/image`

Uploads (or replaces) the event image. The image is processed into `thumb`, `md`, and `lg` WebP variants and stored in S3.

**Auth:** Bearer token required (event owner only)

**Input:** `multipart/form-data` with a required file field named `file`.

```http
PUT /api/events/3fa85f64-5717-4562-b3fc-2c963f66afa6/image
Authorization: Bearer <accessToken>
Content-Type: multipart/form-data

file=@avatar.jpg
```

**Success — 200 OK**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Summer Music Festival",
  "description": "An open-air evening of live music.",
  "category": "Music",
  "location": "Kyiv, Ukraine",
  "beginAt": "2026-07-15T19:00:00+03:00",
  "endAt": "2026-07-15T23:00:00+03:00",
  "organizers": ["Kyiv Music Group"],
  "image": {
    "thumb": "https://storage.example.com/images/abc/thumb.webp?...",
    "md": "https://storage.example.com/images/abc/md.webp?...",
    "lg": "https://storage.example.com/images/abc/lg.webp?...",
    "width": 1600,
    "height": 900
  }
}
```

**Failure — 400 Bad Request**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 401 Unauthorized**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Invalid user credentials",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 403 Forbidden**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.3",
  "title": "Cannot modify not owned event",
  "status": 403,
  "detail": "User is not owner of 3fa85f64-5717-4562-b3fc-2c963f66afa6 event.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Event not found",
  "status": 404,
  "detail": "Event with id 3fa85f64-5717-4562-b3fc-2c963f66afa6 not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Invalid image",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["File size must be between 1 byte and 5 MB"],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Validation:** file size must be between 1 byte and 5,000,000 bytes (`File size must be between 1 byte and 5 MB`); the file must be a supported, non-corrupted image. Processing failures return 422 with one of: `Unsupported or corrupted image`, `Image is too large` (over 40 MP), or `Server is busy, try again later`. Replacing an image physically deletes the old image and its blobs.

---

### DELETE `/api/events/{eventId}/image`

Deletes the event image. This is a **hard delete**: the image row and all S3 blobs are removed.

**Auth:** Bearer token required (event owner only)

**Input:** no body. Path parameter: `eventId` (GUID).

```http
DELETE /api/events/3fa85f64-5717-4562-b3fc-2c963f66afa6/image
Authorization: Bearer <accessToken>
```

**Success — 204 No Content**

No response body.

**Failure — 401 Unauthorized**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Invalid user credentials",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 403 Forbidden**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.3",
  "title": "Cannot modify not owned event",
  "status": 403,
  "detail": "User is not owner of 3fa85f64-5717-4562-b3fc-2c963f66afa6 event.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 404 Not Found (event missing)**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Event not found",
  "status": 404,
  "detail": "Event with id 3fa85f64-5717-4562-b3fc-2c963f66afa6 not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 404 Not Found (no image)**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Image not found",
  "status": 404,
  "detail": "Event 3fa85f64-5717-4562-b3fc-2c963f66afa6 has no image",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

### PATCH `/api/events/{eventId}`

Updates an event. Only provided fields are changed.

**Auth:** Bearer token required (event owner only)

**Input**

```http
PATCH /api/events/3fa85f64-5717-4562-b3fc-2c963f66afa6
Authorization: Bearer <accessToken>
```

```json
{
  "title": "Updated title",
  "description": "Updated description",
  "category": "Music",
  "location": "Lviv, Ukraine",
  "beginAt": "2026-08-01T19:00:00+03:00",
  "endAt": "2026-08-01T23:00:00+03:00"
}
```

All fields are nullable/optional. `organizers` and `image` are not accepted here.

**Success — 200 OK**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Updated title",
  "description": "Updated description",
  "category": "Music",
  "location": "Lviv, Ukraine",
  "beginAt": "2026-08-01T19:00:00+03:00",
  "endAt": "2026-08-01T23:00:00+03:00",
  "organizers": ["Kyiv Music Group"],
  "image": null
}
```

**Failure — 400 Bad Request**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 401 Unauthorized**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Invalid user credentials",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 403 Forbidden**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.3",
  "title": "Cannot modify not owned event",
  "status": 403,
  "detail": "User is not owner of 3fa85f64-5717-4562-b3fc-2c963f66afa6 event.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Event not found",
  "status": 404,
  "detail": "Event with id 3fa85f64-5717-4562-b3fc-2c963f66afa6 not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Error while update event",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["Event end date must be after begin"],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Validation:** provided `title`/`description`/`category`/`location` must be non-empty; a changed `beginAt` must be in the future; `endAt`, when provided, must be after `beginAt`.

---

### DELETE `/api/events/{eventId}`

Soft-deletes the event, all its tickets, and its image (`DeletedAt` is set). The row and image blobs remain in storage.

**Auth:** Bearer token required (event owner only)

**Input:** no body. Path parameter: `eventId` (GUID).

```http
DELETE /api/events/3fa85f64-5717-4562-b3fc-2c963f66afa6
Authorization: Bearer <accessToken>
```

**Success — 204 No Content**

No response body.

**Failure — 401 Unauthorized**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Invalid user credentials",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 403 Forbidden**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.3",
  "title": "Cannot delete not owned event",
  "status": 403,
  "detail": "User is not owner of 3fa85f64-5717-4562-b3fc-2c963f66afa6 event.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Event not found",
  "status": 404,
  "detail": "Event with id 3fa85f64-5717-4562-b3fc-2c963f66afa6 not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

### GET `/api/events/{eventId}/tickets`

Returns non-deleted tickets for an event, most expensive first.

The same handler is also exposed as `GET /api/tickets/event/{eventId}`; that alias requires a Bearer token (see [Tickets](#get-apiticketseventeventid)).

**Auth:** anonymous

**Input:** no body. Path parameter: `eventId` (GUID). Query: `page`, `pageSize`.

```http
GET /api/events/3fa85f64-5717-4562-b3fc-2c963f66afa6/tickets?page=1&pageSize=20
```

**Success — 200 OK**

```json
{
  "items": [
    {
      "id": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
      "targetEventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "price": 49.99,
      "code": "AB12CD",
      "stock": 100
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

Ordered by `price` descending, then `id`.

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Event not found",
  "status": 404,
  "detail": "Event with id 3fa85f64-5717-4562-b3fc-2c963f66afa6 not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Invalid pagination parameters",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["PageSize must be between 1 and 100."],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

## Tickets

### GET `/api/tickets/event/{eventId}`

Alias of `GET /api/events/{eventId}/tickets` with the same response, but this route requires authentication.

**Auth:** Bearer token required

**Input:** no body. Path parameter: `eventId` (GUID). Query: `page`, `pageSize`.

```http
GET /api/tickets/event/3fa85f64-5717-4562-b3fc-2c963f66afa6?page=1&pageSize=20
Authorization: Bearer <accessToken>
```

**Success — 200 OK**

```json
{
  "items": [
    {
      "id": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
      "targetEventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "price": 49.99,
      "code": "AB12CD",
      "stock": 100
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

Ordered by `price` descending, then `id`.

**Failure — 400 Bad Request**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 401 Unauthorized**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Event not found",
  "status": 404,
  "detail": "Event with id 3fa85f64-5717-4562-b3fc-2c963f66afa6 not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Invalid pagination parameters",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["Page must be greater than or equal to 1."],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

### POST `/api/tickets`

Creates a ticket for an event owned by the current user. The ticket code is generated by the server and cannot be supplied by the client.

**Auth:** Bearer token required (owner of the target event)

**Input**

```http
POST /api/tickets
Authorization: Bearer <accessToken>
```

```json
{
  "targetEventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "price": 49.99,
  "stock": 100
}
```

**Success — 201 Created**

`Location: /api/tickets/{id}`

```json
{
  "id": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
  "targetEventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "price": 49.99,
  "code": "AB12CD",
  "stock": 100
}
```

**Failure — 400 Bad Request**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 401 Unauthorized**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Invalid user credentials",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 403 Forbidden**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.3",
  "title": "Cannot add ticket to not owned event",
  "status": 403,
  "detail": "User is not owner of 3fa85f64-5717-4562-b3fc-2c963f66afa6 event.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Event not found",
  "status": 404,
  "detail": "Event with id 3fa85f64-5717-4562-b3fc-2c963f66afa6 not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Ticket validation failed",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["Price cannot be negative"],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 500 Internal Server Error**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "An error occurred while processing your request.",
  "status": 500,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Validation:** `price` and `stock` cannot be negative.

---

### GET `/api/tickets/{ticketId}`

Returns a single non-deleted ticket.

**Auth:** anonymous

**Input:** no body. Path parameter: `ticketId` (GUID).

```http
GET /api/tickets/7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e
```

**Success — 200 OK**

```json
{
  "id": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
  "targetEventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "price": 49.99,
  "code": "AB12CD",
  "stock": 100
}
```

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Ticket not found",
  "status": 404,
  "detail": "Ticket with id 7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

### PATCH `/api/tickets/{ticketId}`

Updates a ticket's price and/or stock. The ticket code cannot be changed.

**Auth:** Bearer token required (owner of the ticket's event)

**Input**

```http
PATCH /api/tickets/7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e
Authorization: Bearer <accessToken>
```

```json
{
  "price": 59.99,
  "stock": 80
}
```

Both fields are nullable/optional.

**Success — 200 OK**

```json
{
  "id": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
  "targetEventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "price": 59.99,
  "code": "AB12CD",
  "stock": 80
}
```

**Failure — 400 Bad Request**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 401 Unauthorized**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Invalid user credentials",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 403 Forbidden**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.3",
  "title": "Cannot modify not owned ticket",
  "status": 403,
  "detail": "User is not owner of 3fa85f64-5717-4562-b3fc-2c963f66afa6 event.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Ticket not found",
  "status": 404,
  "detail": "Ticket with id 7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Ticket validation failed",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["Stock cannot be negative"],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Validation:** `price` and `stock` cannot be negative.

---

### DELETE `/api/tickets/{ticketId}`

Soft-deletes a ticket (`DeletedAt` is set).

**Auth:** Bearer token required (owner of the ticket's event)

**Input:** no body. Path parameter: `ticketId` (GUID).

```http
DELETE /api/tickets/7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e
Authorization: Bearer <accessToken>
```

**Success — 204 No Content**

No response body.

**Failure — 401 Unauthorized**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Invalid user credentials",
  "status": 401,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 403 Forbidden**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.3",
  "title": "Cannot delete not owned ticket",
  "status": 403,
  "detail": "User is not owner of 3fa85f64-5717-4562-b3fc-2c963f66afa6 event.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Ticket not found",
  "status": 404,
  "detail": "Ticket with id 7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 409 Conflict**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.9",
  "title": "Ticket is in use",
  "status": 409,
  "detail": "Cannot delete a ticket that is referenced by an order",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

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
| PATCH | `/api/events/{eventId}/organizers` | Bearer | `organizers` |
| PUT | `/api/events/{eventId}/image` | Bearer | multipart `file` |
| DELETE | `/api/events/{eventId}/image` | Bearer | none |
| PATCH | `/api/events/{eventId}` | Bearer | event JSON (all optional) |
| DELETE | `/api/events/{eventId}` | Bearer | none |
| GET | `/api/events/{eventId}/tickets` | Anonymous | `page`, `pageSize` |
| GET | `/api/tickets/event/{eventId}` | Bearer | `page`, `pageSize` |
| POST | `/api/tickets` | Bearer | `targetEventId`, `price`, `stock` |
| GET | `/api/tickets/{ticketId}` | Anonymous | route `ticketId` |
| PATCH | `/api/tickets/{ticketId}` | Bearer | `price?`, `stock?` |
| DELETE | `/api/tickets/{ticketId}` | Bearer | none |
