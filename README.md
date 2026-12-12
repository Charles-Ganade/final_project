# Lagoon Food Store Discovery Platform

Final Output for AppDev

## For Devteam

Check the [guide docs](./docs/README.md) please.

Store and menu image uploads use private Azure Blob Storage. See the [storage setup guide](./docs/file-storage.md) for Azure credentials, managed identity permissions, and migration instructions.

Password reset tokens expire after one hour. Configure `PasswordReset__PublicOrigin` with the public HTTPS origin (scheme and host only) so reset links do not trust the incoming request host.
