CREATE TABLE "Groups" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Groups" PRIMARY KEY,
    "Name" TEXT COLLATE "NOCASE" NOT NULL,
    "Image" TEXT NULL,
    "IsDefault" INTEGER NOT NULL
);


CREATE TABLE "Invites" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Invites" PRIMARY KEY AUTOINCREMENT,
    "CodeHash" TEXT NOT NULL,
    "Name" TEXT NULL,
    "Email" TEXT NULL,
    "GroupId" INTEGER NOT NULL,
    "MaxUses" INTEGER NOT NULL,
    "UseCount" INTEGER NOT NULL,
    "Created" TEXT NOT NULL,
    "Expires" TEXT NULL,
    "CreatedByUserId" INTEGER NULL,
    "CreatedByName" TEXT NULL,
    "LastUsed" TEXT NULL,
    "LastUsedBy" TEXT NULL,
    "Type" TEXT NOT NULL
);


CREATE TABLE "Users" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Users" PRIMARY KEY AUTOINCREMENT,
    "Username" TEXT COLLATE "NOCASE" NOT NULL,
    "Email" TEXT COLLATE "NOCASE" NULL,
    "DisplayName" TEXT NULL,
    "PrincipalName" TEXT COLLATE "NOCASE" NULL,
    "OtherEmails" TEXT NULL,
    "DonorId" TEXT NULL,
    "DirectoryObjectId" TEXT NULL,
    "DirectorySignInDisabled" INTEGER NOT NULL,
    "IsLocalAccount" INTEGER NOT NULL DEFAULT 0,
    "PasswordHash" TEXT NULL,
    "PasswordFromDirectory" INTEGER NULL,
    "GroupId" INTEGER NOT NULL,
    "Image" TEXT NULL,
    "Locked" INTEGER NOT NULL,
    "Disabled" INTEGER NOT NULL,
    "Created" TEXT NOT NULL,
    "LastLogin" TEXT NULL,
    "TotpRecoveryCodes" TEXT NULL,
    "TotpLastStep" INTEGER NULL,
    "AuthSource" TEXT NOT NULL,
    "IdentifiersTrusted" INTEGER NOT NULL,
    "SecurityStamp" TEXT NOT NULL
);


CREATE TABLE "AccountTokens" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_AccountTokens" PRIMARY KEY AUTOINCREMENT,
    "Purpose" TEXT NOT NULL,
    "TokenHash" TEXT NOT NULL,
    "UserId" INTEGER NULL,
    "Email" TEXT NOT NULL,
    "SecurityStamp" TEXT NULL,
    "Username" TEXT NULL,
    "PasswordHash" TEXT NULL,
    "Created" TEXT NOT NULL,
    "Expires" TEXT NOT NULL,
    CONSTRAINT "FK_AccountTokens_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);


CREATE TABLE "ExternalLogins" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_ExternalLogins" PRIMARY KEY AUTOINCREMENT,
    "Provider" TEXT NOT NULL,
    "Issuer" TEXT NOT NULL,
    "Subject" TEXT NOT NULL,
    "UserId" INTEGER NOT NULL,
    "Linked" TEXT NOT NULL,
    "IdentifiersVouched" INTEGER NOT NULL,
    CONSTRAINT "FK_ExternalLogins_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);


CREATE TABLE "KnownDevices" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_KnownDevices" PRIMARY KEY AUTOINCREMENT,
    "UserId" INTEGER NOT NULL,
    "Key" TEXT NOT NULL,
    "FirstSeen" TEXT NOT NULL,
    "LastSeen" TEXT NOT NULL,
    CONSTRAINT "FK_KnownDevices_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);


CREATE TABLE "Sessions" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Sessions" PRIMARY KEY,
    "UserId" INTEGER NOT NULL,
    "Created" TEXT NOT NULL,
    "Expires" TEXT NOT NULL,
    "LastSeen" TEXT NOT NULL,
    "IpAddress" TEXT NULL,
    "UserAgent" TEXT NULL,
    "Revoked" INTEGER NOT NULL,
    "ScreenLocked" INTEGER NOT NULL,
    "Method" TEXT NULL,
    "PasswordExpires" TEXT NULL,
    "Amr" TEXT NULL,
    "Acr" TEXT NULL,
    "AuthTime" TEXT NULL,
    "ProviderSid" TEXT NULL,
    "SecondFactor" TEXT NULL,
    "IdTokenHint" TEXT NULL,
    "ProviderCheckedAt" TEXT NULL,
    "ConfirmedProvider" TEXT NULL,
    "ConfirmedAt" TEXT NULL,
    CONSTRAINT "FK_Sessions_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);


CREATE TABLE "UserIdentifiers" (
    "UserId" INTEGER NOT NULL,
    "Kind" TEXT NOT NULL,
    "Key" TEXT NOT NULL,
    CONSTRAINT "PK_UserIdentifiers" PRIMARY KEY ("UserId", "Kind", "Key"),
    CONSTRAINT "FK_UserIdentifiers_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);


INSERT INTO "Groups" ("Id", "Image", "IsDefault", "Name")
VALUES (0, NULL, 0, 'Admin');
SELECT changes();

INSERT INTO "Groups" ("Id", "Image", "IsDefault", "Name")
VALUES (1, NULL, 0, 'Co-Admin');
SELECT changes();

INSERT INTO "Groups" ("Id", "Image", "IsDefault", "Name")
VALUES (2, NULL, 0, 'Super User');
SELECT changes();

INSERT INTO "Groups" ("Id", "Image", "IsDefault", "Name")
VALUES (3, NULL, 0, 'Power User');
SELECT changes();

INSERT INTO "Groups" ("Id", "Image", "IsDefault", "Name")
VALUES (4, NULL, 1, 'User');
SELECT changes();

INSERT INTO "Groups" ("Id", "Image", "IsDefault", "Name")
VALUES (999, NULL, 0, 'Guest');
SELECT changes();



CREATE INDEX "IX_AccountTokens_Expires" ON "AccountTokens" ("Expires");


CREATE UNIQUE INDEX "IX_AccountTokens_TokenHash" ON "AccountTokens" ("TokenHash");


CREATE INDEX "IX_AccountTokens_UserId" ON "AccountTokens" ("UserId");


CREATE UNIQUE INDEX "IX_ExternalLogins_Provider_Issuer_Subject" ON "ExternalLogins" ("Provider", "Issuer", "Subject");


CREATE UNIQUE INDEX "IX_ExternalLogins_UserId_Provider" ON "ExternalLogins" ("UserId", "Provider");


CREATE UNIQUE INDEX "IX_Groups_Name" ON "Groups" ("Name");


CREATE UNIQUE INDEX "IX_Invites_CodeHash" ON "Invites" ("CodeHash");


CREATE INDEX "IX_Invites_CreatedByUserId" ON "Invites" ("CreatedByUserId");


CREATE UNIQUE INDEX "IX_KnownDevices_UserId_Key" ON "KnownDevices" ("UserId", "Key");


CREATE INDEX "IX_Sessions_ProviderSid" ON "Sessions" ("ProviderSid");


CREATE INDEX "IX_Sessions_UserId" ON "Sessions" ("UserId");


CREATE INDEX "IX_UserIdentifiers_Key" ON "UserIdentifiers" ("Key");


CREATE UNIQUE INDEX "IX_Users_DirectoryObjectId" ON "Users" ("DirectoryObjectId");


CREATE INDEX "IX_Users_Email" ON "Users" ("Email");


CREATE UNIQUE INDEX "IX_Users_PrincipalName" ON "Users" ("PrincipalName");


CREATE UNIQUE INDEX "IX_Users_Username" ON "Users" ("Username");


