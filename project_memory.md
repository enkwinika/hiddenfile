# Project Memory - hiddenfile

This document serves as the comprehensive source of truth for the **hiddenfile** project, capturing all technical decisions, architectural patterns, and implementation details.

## 1. Project Identity
- **Current Name**: hiddenfile
- **Previous Name**: Nexovate Vault
- **Core Purpose**: Enterprise-grade anonymous secure sharing platform for files and text snippets.
- **Privacy Principle**: No personal data (email/phone) required for registration or recipient access.

## 2. Technical Stack
- **Framework**: ASP.NET Core MVC (Targeting .NET 10.0 / .NET 8 compatible)
- **Styling**: Tailwind CSS v4 (using `@tailwindcss/cli` for builds)
- **Database**: Microsoft SQL Server (MSSQL)
- **ORM**: Entity Framework Core 8 / 10
- **Authentication**: ASP.NET Core Identity (Customized)
- **Storage**: Local Disk (Dev: `App_Data/Uploads`) / Azure Blob (Prod)
- **Encryption**: AES-256 for data at rest.

## 3. Database Configuration
- **Local Instance**: `EUGINE-LEN\MSSQLSERVERX` (Database: `hiddenfile_db`)
- **Live Server (Release Mode)**: `dazzler.aserv.co.za,1434` (Database: `hiddenl7j7j8_db`)
- **Live Credentials**: User `hiddenl7j7j8_su`, Password `zGT39YZ*7PzDP!`
- **Live Deployment**: `Web.Release.config` uses XML transforms to inject the live DB connection string on build/publish.
- **Migration & Setup**: The endpoint `/Admin/Setup` (in `AdminController`) exists to safely trigger EF database initialization (`db.Database.Initialize(true)`) and create all tables on the live server without requiring CLI access.

## 4. Key Architectural Decisions
### 4.1 Authentication (Custom Minimalist)
- **Mechanism**: Custom authentication using a manual `Users` table and `FormsAuthentication`.
- **Identity Removal**: `Microsoft.AspNet.Identity` has been completely removed to reduce complexity.
- **User Identifier**: `Username` only.
- **Security**: Passwords are hashed using **PBKDF2** (implemented in `PasswordHasher.cs`).
- **Custom User**: `ApplicationUser` now a standard POCO entity with `Id`, `UserName`, and `PasswordHash`.

### 4.2 Sharing Logic
- **Tokens**: 32-character cryptographically random hex strings.
- **Encryption**: Files and text are encrypted using **AES-256**.
- **IV Management**: Every file and text share has a unique Initialization Vector (IV) stored in the database.
- **Self-Destruction**: Configurable via `ExpiresAt` (DateTime) and `AccessLimit` (Counter).
- **File Cleanup**: Storage bloat is prevented by `CleanupExpiredSharesAsync`, which physically deletes expired `.enc` files silently whenever a user logs in or out. Physical deletion also occurs instantly if a file expires precisely at the moment of access.
- **Upload Validation**: Enforces tier limits natively in the UI with self-dismissing alerts and automatically prevents duplicate file uploads in the frontend batch.

### 4.3 Folder Structure
- `Data/`: `AppDbContext.cs` and migrations.
- `Models/Entities/`: Database entity models.
- `Models/ViewModels/`: View-specific data structures.
- `Services/`: Interfaces and Implementations for `FileService` and `ShareService`.
- `Views/Auth/`: Login and Register screens.
- `Views/Share/`: Share creation and owner details.
- `Views/Recipient/`: Public-facing view and PIN entry.
- `legacy/`: Contains the original .NET Framework files (excluded from build).

## 5. UI / UX Design System
- **Theme**: Premium Dark Mode (`bg-black`, `bg-gray-900`).
- **Typography**: Inter (via Google Fonts).
- **Aesthetics**: Glassmorphism, subtle gradients (`indigo-500` to `purple-500`), and micro-animations (hover scales).
- **Branding**: Official "HiddenFile" logo (white squircle with an abstract document icon) acting as both the primary navigation logo and browser favicon.
- **Icons**: Custom SVG icons (Heroicons-based).

## 6. Security Features
- **PIN Protection**: Uses `IPasswordHasher<Share>` to securely hash PINs.
- **Session Management**: Session tracking enabled for PIN validation consistency.
- **Exclusion of Legacy Code**: All old boilerplate files are moved to `legacy/` to prevent interference and security risks.

## 7. Email / SMTP Configuration
- **Host**: `mail.hiddenfile.co.za`
- **Port**: `587` (SMTP non-SSL/TLS)
- **SSL/TLS**: Configured dynamically via `SmtpEnableSsl` in `Web.config` (set to `false` on the live server to bypass certificate mismatch errors on port 587).
- **Username**: `support@hiddenfile.co.za`
- **Sender**: `support@hiddenfile.co.za`
- **Password**: `zGT39YZ*7PzDP!`
- **Alerts**: The system sends an automatic notification email to `enkwinika@gmail.com` whenever a user opens the home page. It is processed in the background using `HostingEnvironment.QueueBackgroundWorkItem` to prevent thread termination by IIS.

## 8. Source Control & Repository
- **Remote Origin**: `https://github.com/enkwinika/hiddenfile.git`
- **Default Branch**: `main`
- **Git Ignore Policy**: Build artifacts (`bin/`, `obj/`), user settings (`.vs/`, `*.user`), package folders (`packages/`, `node_modules/`), and transient files are ignored. The `Uploads/` folder is ignored except for `Uploads/Web.config` to preserve folder access restrictions.

## Access Tiers & Limitations

### 1. Anonymous (Guest)
- **Login**: Not required.
- **Content**: Text, Images, and PDF only.
- **Size Limit**: 20MB (Single file per share).
- **Delivery**: Manual link copy only (No email option).
- **Expiration**: Fixed 12 hours.
- **Usage**: One-time use (Link immediately self-destructs / revokes on first access. Physical files are deleted after a 5-minute grace period to allow download completion).

### 2. Registered (Premium/Free)
- **Login**: Required (Username only).
- **Content**: Text, Images, and PDF.
- **Batch Limit**: Up to 5 files per share.
- **Delivery**: Manual link copy + Email link option.
- **Expiration**: Default 24 hours (Customizable).
- **Usage**: Multiple uses allowed (Customizable).

### 3. Paid (Enterprise)
- **Features**: All Registered features +
- **Content**: Any file format allowed.
- **History**: Full share history and management dashboard.
- **Capacity**: Increased storage and larger file sizes.

---

## Roadmap & Status
- [x] Reverted to .NET Framework 4.7.2.
- [x] Established Premium UI with Tailwind CSS v4.
- [x] Implemented Identity (Username-only) and Data Layer (EF 6).
- [x] Implementation of Tiered Sharing Logic (Anonymous, Registered, Paid).
- [x] File Cleanup & Expiry Service (Triggered automatically on Auth/Access).
- [x] Live Deployment Configuration & SMTP Integration.
- [ ] Audit Logging.
