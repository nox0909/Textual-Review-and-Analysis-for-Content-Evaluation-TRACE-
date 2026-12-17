# TRACE – Textual Review and Analysis for Content Evaluation

TRACE is a web-based plagiarism detection and content similarity analysis application developed as a final project for Application Development and Emerging Technologies (ADET).

It allows users to upload documents, check content similarity, review matched sources, and translate document content into another language.

## Features

- **User Authentication** – User registration, login, logout, and password reset.
- **Document Management** – Upload, preview, and delete documents.
- **Plagiarism Detection** – Analyze document content and identify potentially matching passages.
- **Web Source Checking** – Search for potentially similar content online.
- **Translation** – Translate document content into supported languages, including Filipino.
- **Scan History** – View previous plagiarism scans and their results.
- **Translation History** – Access previously translated documents.
- **Dashboard** – View recent activity and access application features.
- **Account Settings** – Manage account information and password.

## Technologies Used

| Category | Technology |
|---|---|
| Backend | C# |
| Framework | ASP.NET Core MVC |
| Frontend | HTML, CSS, JavaScript |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core 10 |
| Development Environment | Visual Studio / Visual Studio Code |
| Document Processing | NPOI and PdfPig |
| Plagiarism Search | Tavily API |
| Translation | MyMemory Translation API |

## Project Structure

```text
TRACE/
└── PlagDet/
    ├── Controllers/
    ├── Data/
    ├── Migrations/
    ├── Models/
    ├── Properties/
    ├── Services/
    ├── Views/
    ├── wwwroot/
    ├── PlagDet.csproj
    ├── PlagDet.slnx
    ├── Program.cs
    ├── appsettings.json
    └── appsettings.Development.json
```

## Requirements

Before running TRACE, make sure you have:

- .NET 10 SDK
- Visual Studio Code or Visual Studio
- C# Dev Kit extension (recommended for VS Code)
- Microsoft SQL Server (installed and running)
- Git
- Internet connection

**Note:** SQL Server Management Studio (SSMS) is optional. It is a database management tool, not the database engine itself.

## Installation and Setup

### 1. Clone the Repository

Open a terminal and run:

```bash
git clone https://github.com/nox0909/Textual-Review-and-Analysis-for-Content-Evaluation-TRACE-.git
```

### 2. Open the Project

Open the cloned repository in VS Code.

Navigate to:

```text
TRACE/PlagDet
```

Open this folder in VS Code. Make sure you are in the directory containing `PlagDet.csproj`.

### 3. Configure Your SQL Server Connection

Each group member must configure their own SQL Server connection locally.

Open a terminal inside the `PlagDet` project folder and run:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR-SERVER-NAME;Database=PlagDetDB;Trusted_Connection=True;TrustServerCertificate=True;"
```

Replace `YOUR-SERVER-NAME` with your own SQL Server instance name.

This stores your connection string locally without changing the shared project configuration.

### 4. Configure the Tavily API Key

TRACE uses the Tavily API for web source searching.

Each group member must configure their own API key locally.

Open a terminal inside the `PlagDet` project folder and run:

```bash
dotnet user-secrets set "Tavily:ApiKey" "YOUR-TAVILY-API-KEY"
```

Replace `YOUR-TAVILY-API-KEY` with your actual Tavily API key.

If the project does not already have a `UserSecretsId` in `PlagDet.csproj`, run this command once before setting the secrets:

```bash
dotnet user-secrets init
```

Never upload API keys, passwords, or private credentials to GitHub.

### 5. Restore Dependencies

In the terminal, make sure you are inside the `PlagDet` folder, then run:

```bash
dotnet restore
```

### 6. Run the Application

Run:

```bash
dotnet run
```

Open the local URL displayed in the terminal.

## Automatic Database Creation

TRACE uses Entity Framework Core migrations.

When the application starts, it automatically executes:

```csharp
db.Database.Migrate();
```

This means:

- The `PlagDetDB` database is created if it does not exist and the SQL Server connection permits database creation.
- The required database tables are created automatically.
- Pending migrations are applied automatically.
- Group members do not need to manually execute the SQL database script in SSMS.
- Existing databases with the migration already applied will not have that migration applied again.

Each group member must have a working SQL Server instance and a valid database connection.

## Important Notes

- Each group member must configure their own SQL Server connection.
- Each group member must provide their own Tavily API key.
- Internet access is required for external search and translation services.
- MyMemory translation is an external service.
- Plagiarism similarity results are estimates and should be reviewed before making conclusions.
- Do not commit API keys, passwords, database backups, or private credentials to GitHub.

## Project Information

**Project Name:** TRACE – Textual Review and Analysis for Content Evaluation

**Project Type:** Web-Based Application

**Framework:** ASP.NET Core MVC

**Purpose:** Plagiarism Detection and Content Similarity Analysis

**Project:** Final Project for ADET

## Contributors

See the Contributors section of this GitHub repository for the project team members.
