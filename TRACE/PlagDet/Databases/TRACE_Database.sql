
USE [master];
GO

IF DB_ID('PlagDetDB') IS NULL
BEGIN
    CREATE DATABASE [PlagDetDB];
END
GO

USE [PlagDetDB];
GO

/* =========================================
   DOCUMENTS TABLE
========================================= */

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

CREATE TABLE [dbo].[Documents]
(
    [DocumentID] INT IDENTITY(1,1) NOT NULL,
    [UserID] INT NOT NULL,
    [FileName] NVARCHAR(255) NOT NULL,
    [FilePath] NVARCHAR(500) NOT NULL,
    [FileType] NVARCHAR(50) NULL,
    [UploadedAt] DATETIME2(7) NULL,

    CONSTRAINT [PK_Documents]
        PRIMARY KEY CLUSTERED ([DocumentID] ASC)
);
GO

/* =========================================
   MATCHED SOURCES TABLE
========================================= */

CREATE TABLE [dbo].[MatchedSources]
(
    [SourceID] INT IDENTITY(1,1) NOT NULL,
    [ResultID] INT NOT NULL,
    [SourceTitle] NVARCHAR(255) NOT NULL,
    [SourceURL] NVARCHAR(1000) NULL,
    [SimilarityPercentage] DECIMAL(5,2) NOT NULL,
    [MatchedText] NVARCHAR(MAX) NULL,

    CONSTRAINT [PK_MatchedSources]
        PRIMARY KEY CLUSTERED ([SourceID] ASC)
);
GO

/* =========================================
   PASSWORD RESET TOKENS TABLE
========================================= */

CREATE TABLE [dbo].[PasswordResetTokens]
(
    [TokenID] INT IDENTITY(1,1) NOT NULL,
    [UserID] INT NOT NULL,
    [TokenHash] NVARCHAR(64) NOT NULL,
    [CreatedAt] DATETIME2(7) NOT NULL,
    [ExpiresAt] DATETIME2(7) NOT NULL,
    [UsedAt] DATETIME2(7) NULL,

    CONSTRAINT [PK_PasswordResetTokens]
        PRIMARY KEY CLUSTERED ([TokenID] ASC)
);
GO

/* =========================================
   PLAGIARISM RESULTS TABLE
========================================= */

CREATE TABLE [dbo].[PlagiarismResults]
(
    [ResultID] INT IDENTITY(1,1) NOT NULL,
    [DocumentID] INT NOT NULL,
    [SimilarityPercentage] DECIMAL(5,2) NOT NULL,
    [Status] NVARCHAR(50) NOT NULL,
    [CheckedAt] DATETIME2(7) NULL,

    CONSTRAINT [PK_PlagiarismResults]
        PRIMARY KEY CLUSTERED ([ResultID] ASC)
);
GO

/* =========================================
   SCAN HISTORY TABLE
========================================= */

CREATE TABLE [dbo].[ScanHistory]
(
    [HistoryID] INT IDENTITY(1,1) NOT NULL,
    [UserID] INT NOT NULL,
    [DocumentID] INT NOT NULL,
    [ResultID] INT NOT NULL,
    [ScanDate] DATETIME2(7) NULL,

    CONSTRAINT [PK_ScanHistory]
        PRIMARY KEY CLUSTERED ([HistoryID] ASC)
);
GO

/* =========================================
   TRANSLATIONS TABLE
========================================= */

CREATE TABLE [dbo].[Translations]
(
    [TranslationID] INT IDENTITY(1,1) NOT NULL,
    [ResultID] INT NOT NULL,
    [OriginalText] NVARCHAR(MAX) NOT NULL,
    [TranslatedText] NVARCHAR(MAX) NOT NULL,
    [TargetLanguage] NVARCHAR(100) NOT NULL,
    [TranslatedAt] DATETIME2(7) NULL,

    CONSTRAINT [PK_Translations]
        PRIMARY KEY CLUSTERED ([TranslationID] ASC)
);
GO

/* =========================================
   USERS TABLE
========================================= */

CREATE TABLE [dbo].[Users]
(
    [UserID] INT IDENTITY(1,1) NOT NULL,
    [Username] NVARCHAR(50) NOT NULL,
    [Email] NVARCHAR(100) NOT NULL,
    [PasswordHash] NVARCHAR(255) NOT NULL,
    [CreatedAt] DATETIME2(7) NULL,

    CONSTRAINT [PK_Users]
        PRIMARY KEY CLUSTERED ([UserID] ASC),

    CONSTRAINT [UQ_Users_Email]
        UNIQUE NONCLUSTERED ([Email] ASC)
);
GO

/* =========================================
   UNIQUE INDEX
========================================= */

CREATE UNIQUE NONCLUSTERED INDEX
    [IX_PasswordResetTokens_TokenHash]
ON [dbo].[PasswordResetTokens] ([TokenHash] ASC);
GO

/* =========================================
   DEFAULT VALUES
========================================= */

ALTER TABLE [dbo].[Documents]
ADD DEFAULT (GETDATE()) FOR [UploadedAt];
GO

ALTER TABLE [dbo].[PlagiarismResults]
ADD DEFAULT (GETDATE()) FOR [CheckedAt];
GO

ALTER TABLE [dbo].[ScanHistory]
ADD DEFAULT (GETDATE()) FOR [ScanDate];
GO

ALTER TABLE [dbo].[Translations]
ADD DEFAULT (GETDATE()) FOR [TranslatedAt];
GO

ALTER TABLE [dbo].[Users]
ADD DEFAULT (GETDATE()) FOR [CreatedAt];
GO

/* =========================================
   FOREIGN KEY RELATIONSHIPS
========================================= */

ALTER TABLE [dbo].[Documents]
ADD CONSTRAINT [FK_Documents_Users]
FOREIGN KEY ([UserID])
REFERENCES [dbo].[Users] ([UserID]);
GO

ALTER TABLE [dbo].[MatchedSources]
ADD CONSTRAINT [FK_MatchedSources_PlagiarismResults]
FOREIGN KEY ([ResultID])
REFERENCES [dbo].[PlagiarismResults] ([ResultID]);
GO

ALTER TABLE [dbo].[PasswordResetTokens]
ADD CONSTRAINT [FK_PasswordResetTokens_Users]
FOREIGN KEY ([UserID])
REFERENCES [dbo].[Users] ([UserID])
ON DELETE CASCADE;
GO

ALTER TABLE [dbo].[PlagiarismResults]
ADD CONSTRAINT [FK_PlagiarismResults_Documents]
FOREIGN KEY ([DocumentID])
REFERENCES [dbo].[Documents] ([DocumentID]);
GO

ALTER TABLE [dbo].[ScanHistory]
ADD CONSTRAINT [FK_ScanHistory_Documents]
FOREIGN KEY ([DocumentID])
REFERENCES [dbo].[Documents] ([DocumentID]);
GO

ALTER TABLE [dbo].[ScanHistory]
ADD CONSTRAINT [FK_ScanHistory_PlagiarismResults]
FOREIGN KEY ([ResultID])
REFERENCES [dbo].[PlagiarismResults] ([ResultID]);
GO

ALTER TABLE [dbo].[ScanHistory]
ADD CONSTRAINT [FK_ScanHistory_Users]
FOREIGN KEY ([UserID])
REFERENCES [dbo].[Users] ([UserID]);
GO

ALTER TABLE [dbo].[Translations]
ADD CONSTRAINT [FK_Translations_PlagiarismResults]
FOREIGN KEY ([ResultID])
REFERENCES [dbo].[PlagiarismResults] ([ResultID]);
GO

PRINT 'TRACE database tables and relationships created successfully!';
GO
