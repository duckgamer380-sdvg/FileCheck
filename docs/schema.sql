CREATE TABLE "ValidationProfiles" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_ValidationProfiles" PRIMARY KEY AUTOINCREMENT,
    "Name" TEXT NOT NULL,
    "Format" TEXT NOT NULL,
    "RecordElements" TEXT NULL,
    "Description" TEXT NULL,
    "IsBuiltIn" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL
);


CREATE TABLE "ValidationRules" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_ValidationRules" PRIMARY KEY AUTOINCREMENT,
    "ProfileId" INTEGER NOT NULL,
    "FieldName" TEXT NOT NULL,
    "Title" TEXT NOT NULL,
    "Aliases" TEXT NULL,
    "DataType" TEXT NOT NULL,
    "IsRequired" INTEGER NOT NULL,
    "IsEnabled" INTEGER NOT NULL,
    "MinLength" INTEGER NULL,
    "MaxLength" INTEGER NULL,
    "Pattern" TEXT NULL,
    "MinValue" TEXT NULL,
    "MaxValue" TEXT NULL,
    "SortOrder" INTEGER NOT NULL,
    "Comment" TEXT NULL,
    CONSTRAINT "FK_ValidationRules_ValidationProfiles" FOREIGN KEY ("ProfileId") REFERENCES "ValidationProfiles" ("Id") ON DELETE CASCADE
);


CREATE TABLE "ValidationRuns" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_ValidationRuns" PRIMARY KEY AUTOINCREMENT,
    "FileName" TEXT NOT NULL,
    "FilePath" TEXT NULL,
    "Format" TEXT NOT NULL,
    "FileSizeBytes" INTEGER NOT NULL,
    "FileHash" TEXT NOT NULL,
    "CheckedAt" TEXT NOT NULL,
    "ProfileId" INTEGER NULL,
    "ProfileName" TEXT NOT NULL,
    "RuleCount" INTEGER NOT NULL,
    "StructureValid" INTEGER NOT NULL,
    "StructureSummary" TEXT NULL,
    "ErrorMessage" TEXT NULL,
    "TotalRecords" INTEGER NOT NULL,
    "ValidRecords" INTEGER NOT NULL,
    "WarningRecords" INTEGER NOT NULL,
    "ErrorRecords" INTEGER NOT NULL,
    "ErrorsCount" INTEGER NOT NULL,
    "WarningsCount" INTEGER NOT NULL,
    "Status" TEXT NOT NULL,
    CONSTRAINT "FK_ValidationRuns_ValidationProfiles" FOREIGN KEY ("ProfileId") REFERENCES "ValidationProfiles" ("Id") ON DELETE SET NULL
);


CREATE TABLE "ValidationIssues" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_ValidationIssues" PRIMARY KEY AUTOINCREMENT,
    "RunId" INTEGER NOT NULL,
    "Severity" TEXT NOT NULL,
    "Scope" TEXT NOT NULL,
    "Code" TEXT NOT NULL,
    "RecordNumber" INTEGER NULL,
    "LineNumber" INTEGER NULL,
    "FieldName" TEXT NULL,
    "Value" TEXT NULL,
    "Message" TEXT NOT NULL,
    "SortOrder" INTEGER NOT NULL,
    CONSTRAINT "FK_ValidationIssues_ValidationRuns" FOREIGN KEY ("RunId") REFERENCES "ValidationRuns" ("Id") ON DELETE CASCADE
);


CREATE INDEX "IX_ValidationIssues_Code" ON "ValidationIssues" ("Code");


CREATE INDEX "IX_ValidationIssues_RunId" ON "ValidationIssues" ("RunId");


CREATE INDEX "IX_ValidationIssues_Severity" ON "ValidationIssues" ("Severity");


CREATE INDEX "IX_ValidationProfiles_Format" ON "ValidationProfiles" ("Format");


CREATE UNIQUE INDEX "UX_ValidationProfiles_Name" ON "ValidationProfiles" ("Name");


CREATE INDEX "IX_ValidationRules_FieldName" ON "ValidationRules" ("FieldName");


CREATE INDEX "IX_ValidationRules_ProfileId" ON "ValidationRules" ("ProfileId");


CREATE INDEX "IX_ValidationRuns_CheckedAt" ON "ValidationRuns" ("CheckedAt");


CREATE INDEX "IX_ValidationRuns_FileHash" ON "ValidationRuns" ("FileHash");


CREATE INDEX "IX_ValidationRuns_ProfileId" ON "ValidationRuns" ("ProfileId");


CREATE INDEX "IX_ValidationRuns_Status" ON "ValidationRuns" ("Status");



