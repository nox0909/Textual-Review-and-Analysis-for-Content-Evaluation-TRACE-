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
| Database Management | SQL Server Management Studio 22 |
| ORM | Entity Framework Core |
| Development Environment | Visual Studio |
| Document Processing | NPOI and PdfPig |
| Plagiarism Search | Tavily API |
| Translation | MyMemory Translation API |

## Project Structure

```text
TRACE/
└── PlagDet/
    ├── Controllers/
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

- Visual Studio with ASP.NET and web development workload.
- .NET 10 SDK.
- Microsoft SQL Server.
- SQL Server Management Studio (SSMS).
- Git (optional, for cloning the repository).

## Installation and Setup

### 1. Clone the Repository

Clone the group repository:

```bash
git clone https://github.com/nox0909/Textual-Review-and-Analysis-for-Content-Evaluation-TRACE-.git
```

### 2. Open the Project

Navigate to:

```text
TRACE/PlagDet/PlagDet.csproj
```

Open `PlagDet.csproj` using Visual Studio.

### 3. Configure the Database

Open `appsettings.json` and configure the connection string for your local SQL Server instance.

Example:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=PlagDetDB;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

Make sure your SQL Server instance is running and accessible.

### 4. Configure API Keys

TRACE uses external services for plagiarism searching and translation.

Configure the required API credentials locally using .NET User Secrets or environment variables.

**Do not commit API keys, passwords, or other private credentials to GitHub.**

### 5. Restore Dependencies

Open the Package Manager Console or terminal in the project directory and run:

```bash
dotnet restore
```

### 6. Apply Database Migrations

If the project contains Entity Framework Core migrations, run:

```bash
dotnet ef database update
```

If migrations are not included, the database schema must be created using the project's database setup.

### 7. Run the Application

Run the following command from the project directory:

```bash
dotnet run
```

Alternatively, open the project in Visual Studio and click the Run button.

## Important Notes

- Each group member must configure their own SQL Server connection.
- Required API credentials must be configured locally.
- Plagiarism similarity results are estimates and should be reviewed before making conclusions.
- Internet access is required for external search and translation services.

## Project Information

**Project Name:** TRACE – Textual Review and Analysis for Content Evaluation

**Project Type:** Web-Based Application

**Framework:** ASP.NET Core MVC

**Purpose:** Plagiarism Detection and Content Similarity Analysis

**Project:** Final Project for ADET

## Contributors

See the Contributors section of this GitHub repository for the project team members.
