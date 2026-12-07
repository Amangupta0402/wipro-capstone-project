# Architecture
Clean Architecture: Api -> Infrastructure -> Application -> Domain (Shared = DTOs/roles).
See `Technology_Stack_and_Architecture.pdf` for the stack, role matrix and Azure topology.

Booking flow: `POST /api/events/{id}/book` -> BookingService validates (published, not started, not already registered) -> counts confirmed seats ->
Confirmed or Waitlisted -> event RowVersion touched -> SaveChanges (concurrency conflict => retry up to 3x) -> notification queued.
Cancel: booking cancelled; if it was Confirmed the oldest waitlisted booking is promoted in the same transaction.

Endpoints: `/api/auth/*`, `/api/users`, `/api/categories`, `/api/events` (+ `/mine`, `/{id}/publish|cancel|book`), `/api/bookings` (`/mine`, `/{id}`, `/{id}/attendance`), `/api/notifications`, `/api/reports/dashboard`, `/api/reports/events/{id}/attendance[.csv]`, `/health`.
