# Scheduling and Availability

## Schedule update algorithm

`DoctorScheduleService.UpdateAsync` rejects null collections, invalid enum/day times, end ≤ start, times outside a day, overlapping intervals on the same day, invalid leave ranges, or reasons over 500 characters. It loads the selected doctor and future active appointments. Each appointment is converted from stored UTC to Cairo; the update is rejected when it falls outside every proposed interval or intersects proposed leave. On success existing rows are removed and replaced, leave is converted Cairo-local → UTC, then one `SaveChangesAsync` persists the replacement.

## Exact availability algorithm

`AvailabilityService.GetAvailableSlotsAsync(doctorId,date)`:

1. Load an approved doctor with schedules/days off; otherwise return empty.
2. Select all intervals whose `DayOfWeek` matches the requested Cairo calendar date and order by start.
3. Convert Cairo day boundaries to UTC and load active appointments beginning that day.
4. Use doctor duration if it is 15/20/30/45/60, otherwise 30.
5. For each interval, advance a cursor by duration while a complete slot fits.
6. Convert candidate start/end to UTC.
7. Block if start is not future, intersects any day off, or overlaps a booked interval using `start < bookedEnd && end > bookedStart`.
8. Return unblocked values in 24-hour form and display labels in 12-hour form.

## Worked cases

- 09:00–11:00, 30 minutes, no conflicts → 09:00, 09:30, 10:00, 10:30 (future only).
- Existing 09:30–10:00 → that slot is omitted; adjacent slots remain because boundary equality is not overlap.
- Day off 09:45–10:15 → both 09:30 and 10:00 candidates overlap and are omitted.
- Intervals 09:00–11:00 and 15:00–17:00 → both are independently enumerated; the midday gap produces no slots.
- 09:00–11:00 and 10:30–12:00 update → rejected by same-day ordered overlap validation.

## Supported and unsupported

Supported: multiple intervals/day, variable fixed duration, partial-day leave, future appointment preservation, Cairo/UTC conversion. Not modeled: per-date schedule overrides other than leave, breaks other than multiple intervals, appointment-specific duration, capacity >1, buffers, recurring leave, DST ambiguity policy beyond `TimeZoneInfo`, or cross-midnight intervals.

`AccountService.UpdateProfileAsync` duplicates schedule validation/replacement and does **not** run `DoctorScheduleService`'s future-appointment compatibility check; this is an inconsistent alternate path.

