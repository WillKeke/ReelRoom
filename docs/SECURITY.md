# Security Posture

This document summarizes security review status for the current MVP before open-source release.

## Threats Reviewed
- Ambient web attacks (XSS/HTML injection)
- Request/connection abuse (rate limiting, message size)
- Host/permission confusion
- Resource exhaustion (oversized payloads, spam events)
- Session/data leakage between users
- Supply-chain/dependency risks

## Current Controls
- Host-only commands are gated with `RoomAuthorization.TryValidateHost` on every host action:
  - `HostSetVideo`
  - `HostPlay`
  - `HostPause`
  - `HostSeek`
  - `HostHeartbeat`
- Host key validation is done with fixed-time comparison in join flow to reduce timing disclosure for host-key guesses.
- Room IDs and host keys are generated with cryptographically secure random hex values
  - `RoomValidation.NewRoomId()` => 16 hex chars
  - `RoomValidation.NewHostKey()` => 32 hex chars
- Room IDs are normalized and validated on API and hub entry points before any state lookup.
- YouTube input is server-side validated:
  - only youtube URLs or raw video IDs are accepted
  - accepted IDs match `^[A-Za-z0-9_-]{11}$`
- SignalR and API request boundaries:
  - `MaximumReceiveMessageSize` set on the hub (`16KB`)
  - global fixed-window rate limiter (`60 req/min` per IP)
  - `MaximumParallelInvocationsPerClient` set to `3`
- HTTP hardening headers are in `Program.cs`:
  - `X-Content-Type-Options: nosniff`
  - `X-Frame-Options: DENY`
  - `Referrer-Policy: no-referrer`
  - `Permissions-Policy: camera=(), microphone=(), geolocation=(), payment=()`
  - `Cross-Origin-Opener-Policy: same-origin`
  - `Cross-Origin-Resource-Policy: same-origin`
  - `Content-Security-Policy` (self + YouTube frame/script/connect domains)
- Request body is capped (`64KB`) to reduce oversized payload risk.
- Dependency check:
  - `dotnet list <project> package --vulnerable --include-transitive` was run for main/test projects and reported no vulnerable packages.

## Remaining Risks (Known / Accepted)
- No user authentication (design decision). Anyone with a room URL can join as guest and contribute chat/reactions.
- No durable identity system or audit logging.
- Participants currently receive host-status metadata (`IsHost`) and participant lists are broadcast to all room users.
- No anti-CSRF layer because actions are stateful but anonymous and no browser cookies are required.
- Room state is in-memory only; persistence and tamper-proof history are intentionally absent in this MVP.
- Running behind untrusted reverse proxies requires production review for forwarded headers/trusted host validation.
- Room participant snapshots intentionally exclude SignalR transport identifiers (`ConnectionId`) after hardening.

## Recommended for Production Hardening
- Add observability/logging for abuse spikes and repeated invalid inputs.
- Add per-connection rate limiting for SignalR method calls (chat/reaction/chatty operations) if usage grows.
- Add explicit host key rotation/revocation flow.
- Decide a retention policy for chat/reaction history instead of in-memory-only state.
