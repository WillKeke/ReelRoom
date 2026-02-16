# Security

This project is intentionally open for review and contribution.

## Scope
- Core threat model and current controls are documented in `docs/SECURITY.md`.
- This includes request/input validation, host authorization, connection limits, and header hardening.

## Reporting a vulnerability
- For high-impact issues (RCE, data leakage, auth bypass, etc.), use GitHub Security Advisories on this repository.
- For other bugs or feature requests, use GitHub Issues with a clear reproduction path and impact notes.

## Safe disclosure guidance
- Provide a short summary, affected endpoint/action, and concrete reproduction steps.
- Include request/URL examples and expected vs actual output.
- If available, include a minimal proof-of-concept and logs.

## Runtime notes for contributors
- The project is MVP-grade and does not use persistent storage.
- If you add persistence, authentication, or hosted state, re-run the security review documented in `docs/SECURITY.md`.
