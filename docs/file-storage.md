# Azure image storage

Store covers and menu-item images are uploaded to a private Azure Blob Storage
container. The database stores file metadata and references; it never stores SAS
URLs. Public and store pages receive short-lived, read-only HTTPS SAS URLs when
their view models are created.

## Configuration

Set exactly one of these values outside source control:

- Local development: `AzureStorage__ConnectionString` (for example, in the
  ignored `.env` file or a user secret).
- Azure deployment: `AzureStorage__ServiceUri` to the HTTPS Blob service URI;
  the application authenticates using its managed identity.

`AzureStorage__ContainerName` defaults to `food-images`, and
`AzureStorage__ReadSasDurationMinutes` defaults to 15. Provision the container
with public access disabled before running the application. Startup checks the
container's access level and fails if it is public or unavailable.

The managed identity needs `Storage Blob Data Contributor` on the container or
storage account for blob operations, and `Storage Blob Delegator` on the storage
account to create user-delegation SAS URLs. Use least-privilege scopes and do
not put storage keys or connection strings in tracked configuration.

## Upload controls

Only store accounts can upload or remove images, and uploaded files are attached
only to resources owned by the authenticated store. Upload forms are
anti-forgery protected and rate limited. Files are capped at 5 MiB and accepted
only when Skia can decode them as JPEG, PNG, or WebP within the configured
dimension and pixel limits. Accepted files are re-encoded as WebP, removing
embedded metadata and client-provided filenames. SVG and other active content
are not accepted.

The application stores blobs under random generated names. Old files are marked for cleanup when replaced or removed. If a store owner is
deleted, the worker also detects that store's unreferenced image metadata and
cleans up its blobs. The worker retries blob deletion and removes metadata only
after the blob is gone. Failed uploads are also recorded as pending cleanup
before the blob operation starts.

The app also sends `Referrer-Policy: no-referrer` so SAS query strings are not
sent as referrers when a user follows links from a page displaying an image.

## Database setup

The `AddFileMetadata` EF migration removes existing cover/item URL columns and
adds nullable references to the metadata table. Existing external URL values
are intentionally discarded; stores can upload new images afterward. Apply
the migration with `dotnet ef database update` after configuring the SQL Server
connection string and Azure storage settings.
