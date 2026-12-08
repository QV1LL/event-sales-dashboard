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
- All endpoints that require authentication also require a verified email (`EmailConfirmed = true`). An otherwise valid token for an unverified account receives `403 Forbidden`. Anonymous endpoints remain accessible without a token.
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

### Common: OrderItemResponse

```json
{
  "id": "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d",
  "ticketId": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
  "eventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "ticketCode": "AB12CD",
  "priceOnAdd": 49.99,
  "quantity": 3,
  "lineTotal": 149.97
}
```

`priceOnAdd` is the ticket price at the moment the order was created; `lineTotal` is `priceOnAdd * quantity`.

### Common: OrderResponse

```json
{
  "id": "8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c",
  "customerId": "c1d2e3f4-a5b6-4c7d-8e9f-0a1b2c3d4e5f",
  "status": "Pending",
  "purchasedAt": null,
  "createdAt": "2026-12-07T12:00:00+00:00",
  "total": 149.97,
  "items": [
    {
      "id": "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d",
      "ticketId": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
      "eventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "ticketCode": "AB12CD",
      "priceOnAdd": 49.99,
      "quantity": 3,
      "lineTotal": 149.97
    }
  ]
}
```

`status` is one of `Pending`, `Paid`, `Cancelled`, or `Refunded`. `purchasedAt` is set when the order is paid. `total` is the sum of all item `lineTotal` values.

---

## Auth

### POST `/api/auth/signup/start`

Starts the signup flow. No account is created at this step. A one-time signup token is stored and a link is emailed to the supplied address.

**Auth:** anonymous

**Input**

```json
{
  "email": "john@example.com",
  "clientConfirmUrl": "https://app.example.com/finish-signup"
}
```

`clientConfirmUrl` must be an absolute `http` or `https` URL. The email link is built as `{clientConfirmUrl}?token={token}`, or with `&token=` if the URL already has a query string. Tokens expire after **1 hour**. Starting signup again for the same email invalidates previous unused tokens.

**Success — 200 OK**

```json
{
  "message": "If this email can be registered, a signup link has been sent."
}
```

**Failure — 409 Conflict**

Returned when an account already exists for the email.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.9",
  "title": "User already exists",
  "status": 409,
  "detail": "A user with the provided email already exists.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Signup validation failed",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["A valid email is required."],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

The same `422` is returned with `errors: ["A valid clientConfirmUrl is required."]` for a missing or non-http(s) URL.

**Failure — 500 Internal Server Error**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Signup email delivery failed",
  "status": 500,
  "detail": "Please try again later.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

### POST `/api/auth/signup/verify`

Validates a signup link without consuming it, so the frontend can display the finish-signup form. The token remains usable until it expires or is consumed by `signup/complete`.

**Auth:** anonymous

**Input**

```json
{
  "token": "9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08"
}
```

**Success — 200 OK**

```json
{
  "email": "john@example.com",
  "message": "Signup link is valid."
}
```

**Failure — 400 Bad Request**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Invalid signup link",
  "status": 400,
  "detail": "Invalid or expired signup link.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

Returned for missing, unknown, expired, or already-consumed tokens.

---

### POST `/api/auth/signup/complete`

Creates the account from the email stored in the signup token, marks the email confirmed, consumes the token, issues an access token, and sets the refresh-token cookie.

**Auth:** anonymous

**Input**

```json
{
  "token": "9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08",
  "username": "john",
  "password": "P@ssw0rd!"
}
```

**Success — 200 OK**

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "message": "Account created successfully."
}
```

Also sets `Set-Cookie: refreshToken=...; HttpOnly; Secure; SameSite=Lax; Path=/api/auth`.

**Failure — 400 Bad Request**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Invalid signup link",
  "status": 400,
  "detail": "Invalid or expired signup link.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 409 Conflict**

Returned when the username or email is already taken. The signup token remains valid so the user can retry with a different username.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.9",
  "title": "User already exists",
  "status": 409,
  "detail": "A user with the provided email or username already exists.",
  "errors": ["DuplicateUserName"],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 422 Unprocessable Entity**

Returned for invalid username or password. The signup token remains valid so the user can retry.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "User registration failed",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["Passwords must have at least one non alphanumeric character."],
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

### POST `/api/auth/confirm-email`

Legacy endpoint for accounts created before the `signup/*` flow. Confirms a user's email address using the `userId` and `token` query parameters from the confirmation email link.

**Auth:** anonymous

**Input**

```json
{
  "userId": "c1d2e3f4-a5b6-4c7d-8e9f-0a1b2c3d4e5f",
  "token": "CfDJ8..."
}
```

`token` is the Base64Url-encoded Identity confirmation token from the link.

**Success — 200 OK**

```json
{
  "message": "Email confirmed successfully."
}
```

If the email is already confirmed, the endpoint also returns `200 OK` with `"Email is already confirmed."`.

**Failure — 400 Bad Request**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Email confirmation failed",
  "status": 400,
  "detail": "Invalid or expired confirmation link.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

The same `400` is returned when the user does not exist, the token is missing or malformed, or Identity rejects the token. Identity error descriptions are included in `detail` for rejected tokens.

---

### POST `/api/auth/resend-confirmation-email`

Legacy endpoint for accounts created before the `signup/*` flow. Sends a new confirmation email if an unconfirmed account exists for the supplied email. The response is intentionally generic to avoid revealing whether the account exists.

**Auth:** anonymous

**Input**

```json
{
  "email": "john@example.com",
  "clientConfirmUrl": "https://app.example.com/confirm-email"
}
```

**Success — 200 OK**

```json
{
  "message": "If an unconfirmed account exists for this email, a confirmation link has been sent."
}
```

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Confirmation email validation failed",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["Email and clientConfirmUrl are required."],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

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

Unconfirmed accounts cannot log in and receive the same `401 Invalid credentials` response.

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

**Auth:** Bearer token required (verified email required)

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

**Auth:** Bearer token required (verified email required)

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

**Auth:** Bearer token required (verified email required; event owner only)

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

**Auth:** Bearer token required (verified email required; event owner only)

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

**Auth:** Bearer token required (verified email required; event owner only)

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

**Auth:** Bearer token required (verified email required; event owner only)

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

**Auth:** Bearer token required (verified email required; event owner only)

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

The same handler is also exposed as `GET /api/tickets/event/{eventId}`; that alias requires a Bearer token and a verified email (see [Tickets](#get-apiticketseventeventid)).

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

Alias of `GET /api/events/{eventId}/tickets` with the same response, but this route requires authentication and a verified email.

**Auth:** Bearer token required (verified email required)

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

**Auth:** Bearer token required (verified email required; owner of the target event)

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

**Auth:** Bearer token required (verified email required; owner of the ticket's event)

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

**Auth:** Bearer token required (verified email required; owner of the ticket's event)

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

## Orders

Orders are owned by the authenticated user, and every order route requires a Bearer token and a verified email. Creating an order reserves stock for each referenced ticket. The order state machine is:

| From | To | Effect |
|---|---|---|
| `Pending` | `Paid` | sets `purchasedAt` |
| `Pending` | `Cancelled` | releases reserved stock |
| `Paid` | `Refunded` | releases reserved stock |

`status` is serialized as a string: `Pending`, `Paid`, `Cancelled`, or `Refunded`. Invalid transitions return `409 Conflict`.

Pagination follows the same `page` / `pageSize` rules as Events. Malformed query values fail model binding and return the common `400` ProblemDetails body.

### GET `/api/orders/my`

Returns non-deleted orders for the current user, newest `createdAt` first.

**Auth:** Bearer token required (verified email required)

**Input:** no body. Query: `page`, `pageSize`.

```http
GET /api/orders/my?page=1&pageSize=20
Authorization: Bearer <accessToken>
```

**Success — 200 OK**

```json
{
  "items": [
    {
      "id": "8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c",
      "customerId": "c1d2e3f4-a5b6-4c7d-8e9f-0a1b2c3d4e5f",
      "status": "Paid",
      "purchasedAt": "2026-12-07T12:05:00+00:00",
      "createdAt": "2026-12-07T12:00:00+00:00",
      "total": 149.97,
      "items": [
        {
          "id": "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d",
          "ticketId": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
          "eventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
          "ticketCode": "AB12CD",
          "priceOnAdd": 49.99,
          "quantity": 3,
          "lineTotal": 149.97
        }
      ]
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

Ordered by `createdAt` descending, then `id`.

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
  "errors": ["PageSize must be between 1 and 100."],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

### GET `/api/orders/{orderId}`

Returns a single non-deleted order owned by the current user, including its items.

**Auth:** Bearer token required (verified email required; owner of the order)

**Input:** no body. Path parameter: `orderId` (GUID).

```http
GET /api/orders/8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c
Authorization: Bearer <accessToken>
```

**Success — 200 OK**

```json
{
  "id": "8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c",
  "customerId": "c1d2e3f4-a5b6-4c7d-8e9f-0a1b2c3d4e5f",
  "status": "Paid",
  "purchasedAt": "2026-12-07T12:05:00+00:00",
  "createdAt": "2026-12-07T12:00:00+00:00",
  "total": 149.97,
  "items": [
    {
      "id": "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d",
      "ticketId": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
      "eventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "ticketCode": "AB12CD",
      "priceOnAdd": 49.99,
      "quantity": 3,
      "lineTotal": 149.97
    }
  ]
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
  "title": "Cannot access not owned order",
  "status": 403,
  "detail": "User is not owner of 8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c order.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Order not found",
  "status": 404,
  "detail": "Order with id 8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

### POST `/api/orders`

Creates a `Pending` order for the current user and reserves stock for every referenced ticket. The order total and each item's `priceOnAdd` are captured from the tickets at creation time.

Duplicate `ticketId` entries in the request are grouped and their quantities are summed. At least one item is required, and every quantity must be greater than zero.

**Auth:** Bearer token required (verified email required)

**Input**

```http
POST /api/orders
Authorization: Bearer <accessToken>
Content-Type: application/json
```

```json
{
  "items": [
    {
      "ticketId": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
      "quantity": 3
    }
  ]
}
```

**Success — 201 Created**

`Location: /api/orders/{id}`

```json
{
  "id": "8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c",
  "customerId": "c1d2e3f4-a5b6-4c7d-8e9f-0a1b2c3d4e5f",
  "status": "Pending",
  "purchasedAt": null,
  "createdAt": "2026-12-07T12:00:00+00:00",
  "total": 149.97,
  "items": [
    {
      "id": "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d",
      "ticketId": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
      "eventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "ticketCode": "AB12CD",
      "priceOnAdd": 49.99,
      "quantity": 3,
      "lineTotal": 149.97
    }
  ]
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

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Ticket not found",
  "status": 404,
  "detail": "Ticket(s) with id 7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 409 Conflict**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.9",
  "title": "Order cannot be created",
  "status": 409,
  "detail": "Not enough stock for ticket AB12CD",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 422 Unprocessable Entity**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.20",
  "title": "Order validation failed",
  "status": 422,
  "detail": "One or more validation errors occurred.",
  "errors": ["Order must contain at least one item"],
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

The same title and status are returned with `errors: ["Quantity must be greater than zero"]` when any item has a non-positive quantity.

**Failure — 500 Internal Server Error**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "An error occurred while processing your request.",
  "status": 500,
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

### POST `/api/orders/{orderId}/pay`

Moves a `Pending` order to `Paid` and sets `purchasedAt`.

**Auth:** Bearer token required (verified email required; owner of the order)

**Input:** no body. Path parameter: `orderId` (GUID).

```http
POST /api/orders/8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c/pay
Authorization: Bearer <accessToken>
```

**Success — 200 OK**

```json
{
  "id": "8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c",
  "customerId": "c1d2e3f4-a5b6-4c7d-8e9f-0a1b2c3d4e5f",
  "status": "Paid",
  "purchasedAt": "2026-12-07T12:05:00+00:00",
  "createdAt": "2026-12-07T12:00:00+00:00",
  "total": 149.97,
  "items": [
    {
      "id": "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d",
      "ticketId": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
      "eventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "ticketCode": "AB12CD",
      "priceOnAdd": 49.99,
      "quantity": 3,
      "lineTotal": 149.97
    }
  ]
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
  "title": "Cannot modify not owned order",
  "status": 403,
  "detail": "User is not owner of 8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c order.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Order not found",
  "status": 404,
  "detail": "Order with id 8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 409 Conflict**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.9",
  "title": "Invalid order state",
  "status": 409,
  "detail": "Only pending orders can be paid",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

### POST `/api/orders/{orderId}/cancel`

Cancels a `Pending` order and releases the stock reserved when it was created.

**Auth:** Bearer token required (verified email required; owner of the order)

**Input:** no body. Path parameter: `orderId` (GUID).

```http
POST /api/orders/8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c/cancel
Authorization: Bearer <accessToken>
```

**Success — 200 OK**

```json
{
  "id": "8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c",
  "customerId": "c1d2e3f4-a5b6-4c7d-8e9f-0a1b2c3d4e5f",
  "status": "Cancelled",
  "purchasedAt": null,
  "createdAt": "2026-12-07T12:00:00+00:00",
  "total": 149.97,
  "items": [
    {
      "id": "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d",
      "ticketId": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
      "eventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "ticketCode": "AB12CD",
      "priceOnAdd": 49.99,
      "quantity": 3,
      "lineTotal": 149.97
    }
  ]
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
  "title": "Cannot cancel not owned order",
  "status": 403,
  "detail": "User is not owner of 8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c order.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Order not found",
  "status": 404,
  "detail": "Order with id 8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 409 Conflict**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.9",
  "title": "Invalid order state",
  "status": 409,
  "detail": "Only pending orders can be cancelled",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

### POST `/api/orders/{orderId}/refund`

Refunds a `Paid` order and releases the stock reserved for it. `purchasedAt` is preserved.

**Auth:** Bearer token required (verified email required; owner of the order)

**Input:** no body. Path parameter: `orderId` (GUID).

```http
POST /api/orders/8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c/refund
Authorization: Bearer <accessToken>
```

**Success — 200 OK**

```json
{
  "id": "8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c",
  "customerId": "c1d2e3f4-a5b6-4c7d-8e9f-0a1b2c3d4e5f",
  "status": "Refunded",
  "purchasedAt": "2026-12-07T12:05:00+00:00",
  "createdAt": "2026-12-07T12:00:00+00:00",
  "total": 149.97,
  "items": [
    {
      "id": "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d",
      "ticketId": "7d1c9e5a-4b2f-4a1e-9c3d-8f6a2b1c0d4e",
      "eventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "ticketCode": "AB12CD",
      "priceOnAdd": 49.99,
      "quantity": 3,
      "lineTotal": 149.97
    }
  ]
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
  "title": "Cannot refund not owned order",
  "status": 403,
  "detail": "User is not owner of 8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c order.",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Order not found",
  "status": 404,
  "detail": "Order with id 8a2f1c3d-4b5e-4f6a-9b7c-8d9e0f1a2b3c not found",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

**Failure — 409 Conflict**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.9",
  "title": "Invalid order state",
  "status": 409,
  "detail": "Only paid orders can be refunded",
  "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
}
```

---

## Endpoint Summary

| Method | Route | Auth | Input |
|---|---|---|---|
| POST | `/api/auth/signup/start` | Anonymous | email, clientConfirmUrl |
| POST | `/api/auth/signup/verify` | Anonymous | token |
| POST | `/api/auth/signup/complete` | Anonymous | token, username, password |
| POST | `/api/auth/confirm-email` | Anonymous | userId, token |
| POST | `/api/auth/resend-confirmation-email` | Anonymous | email, clientConfirmUrl |
| POST | `/api/auth/login` | Anonymous | email, password |
| POST | `/api/auth/refresh` | Cookie | none |
| GET | `/api/events` | Anonymous | `page`, `pageSize` |
| GET | `/api/events/active` | Anonymous | `page`, `pageSize` |
| GET | `/api/events/my` | Bearer + verified email | `page`, `pageSize` |
| GET | `/api/events/{id}` | Anonymous | route `id` |
| POST | `/api/events` | Bearer + verified email | event JSON |
| PATCH | `/api/events/{eventId}/organizers` | Bearer + verified email | `organizers` |
| PUT | `/api/events/{eventId}/image` | Bearer + verified email | multipart `file` |
| DELETE | `/api/events/{eventId}/image` | Bearer + verified email | none |
| PATCH | `/api/events/{eventId}` | Bearer + verified email | event JSON (all optional) |
| DELETE | `/api/events/{eventId}` | Bearer + verified email | none |
| GET | `/api/events/{eventId}/tickets` | Anonymous | `page`, `pageSize` |
| GET | `/api/tickets/event/{eventId}` | Bearer + verified email | `page`, `pageSize` |
| POST | `/api/tickets` | Bearer + verified email | `targetEventId`, `price`, `stock` |
| GET | `/api/tickets/{ticketId}` | Anonymous | route `ticketId` |
| PATCH | `/api/tickets/{ticketId}` | Bearer + verified email | `price?`, `stock?` |
| DELETE | `/api/tickets/{ticketId}` | Bearer + verified email | none |
| GET | `/api/orders/my` | Bearer + verified email | `page`, `pageSize` |
| GET | `/api/orders/{orderId}` | Bearer + verified email | route `orderId` |
| POST | `/api/orders` | Bearer + verified email | `items` |
| POST | `/api/orders/{orderId}/pay` | Bearer + verified email | none |
| POST | `/api/orders/{orderId}/cancel` | Bearer + verified email | none |
| POST | `/api/orders/{orderId}/refund` | Bearer + verified email | none |
