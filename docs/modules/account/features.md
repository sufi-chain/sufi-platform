# Account Features

Use this page to map the Account module's visible behavior to the pages, contracts, and APIs you will touch when extending authentication flows in a host application.

## User-facing workflows

- login, including two-factor and OTP
- registration, including OTP
- forgot password and reset password
- email and phone confirmation
- profile, password, two-factor, and linked-account settings

## API-backed account capabilities

The source includes HTTP API controllers for:

- account, OTP, and two-factor operations
- profile-related operations
- captcha
- dynamic claims
- linked users

## Platform role

The Account module provides the end-user-facing access and self-service experience that complements the administrative capabilities of the Identity module.
