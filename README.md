# LICOS - Backend API
LICOS (Lab Internal Competition Organization System) is a robust backend system designed to manage academic and professional competitions. This project provides a centralized API for handling the entire competition lifecycle, from registration to automated scoring and certificate issuance.
## Key Features
- **Competition Management**: Comprehensive CRUD operations for competitions with support for both Individual and Team modes.
- **Dynamic Slot Tracking**: Real-time management of registration slots, including waitlist logic and capacity verification.
- **Automated Scoring & Ranking**: Engine to process score reports, calculate rankings, and finalize results based on configurable criteria.
- **Certificate Generation**: Automated PDF certificate generation using **QuestPDF** with QR code verification.
- **Role-Based Access Control (RBAC)**: Secure authentication and authorization for Organizers, Mentors, and Participants using **JWT Bearer Tokens**.
- **Data Export/Import**: Support for exporting competition results to Excel via **ClosedXML**.
- **Media Management**: Integrated with **Cloudinary** for handling images and competition assets.
## Tech Stack
- **Framework**: .NET 8.0 (ASP.NET Core Web API)
- **Database**: SQL Server
- **ORM**: Entity Framework Core 9.0
- **Authentication**: JWT (JSON Web Tokens) & Google OAuth
- **Libraries**: 
  - **QuestPDF**: High-performance PDF generation.
  - **ClosedXML**: Excel report generation.
  - **CloudinaryDotNet**: Cloud-based image management.
  - **Bogus**: Data seeding and simulation.
  - **QRCoder**: QR code generation for verification.
## Architecture
The project follows a **Layered Architecture** with:
- **Controllers**: Handling HTTP requests and responses.
- **Services**: Containing core business logic and competition rules.
- **Repositories**: Abstracting data access logic via the Repository Pattern.
- **DTOs**: Ensuring clean data contracts between the API and client.
## Setup & Installation
1. **Prerequisites**: .NET 8 SDK, SQL Server.
2. **Configuration**: Update the connection string and Cloudinary credentials in `appsettings.json`.
3. **Database Migration**:
   ```bash
   dotnet ef database update
