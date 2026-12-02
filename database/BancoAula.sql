IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201030751_CriacaoInicial'
)
BEGIN
    CREATE TABLE [Agencias] (
        [Id] int NOT NULL IDENTITY,
        [Nome] nvarchar(max) NOT NULL,
        [Cidade] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Agencias] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201030751_CriacaoInicial'
)
BEGIN
    CREATE TABLE [Clientes] (
        [Id] int NOT NULL IDENTITY,
        [Nome] nvarchar(max) NOT NULL,
        [Cpf] nvarchar(max) NOT NULL,
        [Email] nvarchar(max) NOT NULL,
        [Cidade] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Clientes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201030751_CriacaoInicial'
)
BEGIN
    CREATE TABLE [Contas] (
        [Id] int NOT NULL IDENTITY,
        [ClienteId] int NOT NULL,
        [AgenciaId] int NOT NULL,
        [Numero] nvarchar(max) NOT NULL,
        [Tipo] nvarchar(max) NOT NULL,
        [Saldo] decimal(12,2) NOT NULL,
        [Ativa] bit NOT NULL,
        CONSTRAINT [PK_Contas] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Contas_Agencias_AgenciaId] FOREIGN KEY ([AgenciaId]) REFERENCES [Agencias] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Contas_Clientes_ClienteId] FOREIGN KEY ([ClienteId]) REFERENCES [Clientes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201030751_CriacaoInicial'
)
BEGIN
    CREATE TABLE [Transacoes] (
        [Id] int NOT NULL IDENTITY,
        [ContaId] int NOT NULL,
        [Descricao] nvarchar(max) NOT NULL,
        [Tipo] nvarchar(max) NOT NULL,
        [Valor] decimal(12,2) NOT NULL,
        [DataHora] datetime2 NOT NULL,
        CONSTRAINT [PK_Transacoes] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Transacoes_Contas_ContaId] FOREIGN KEY ([ContaId]) REFERENCES [Contas] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201030751_CriacaoInicial'
)
BEGIN
    CREATE INDEX [IX_Contas_AgenciaId] ON [Contas] ([AgenciaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201030751_CriacaoInicial'
)
BEGIN
    CREATE INDEX [IX_Contas_ClienteId] ON [Contas] ([ClienteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201030751_CriacaoInicial'
)
BEGIN
    CREATE INDEX [IX_Transacoes_ContaId] ON [Transacoes] ([ContaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201030751_CriacaoInicial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201030751_CriacaoInicial', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202030750_UnicidadeCpfENumeroConta'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Contas]') AND [c].[name] = N'Numero');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Contas] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Contas] ALTER COLUMN [Numero] nvarchar(32) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202030750_UnicidadeCpfENumeroConta'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Clientes]') AND [c].[name] = N'Cpf');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Clientes] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Clientes] ALTER COLUMN [Cpf] nvarchar(11) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202030750_UnicidadeCpfENumeroConta'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Contas_Numero] ON [Contas] ([Numero]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202030750_UnicidadeCpfENumeroConta'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Clientes_Cpf] ON [Clientes] ([Cpf]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202030750_UnicidadeCpfENumeroConta'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202030750_UnicidadeCpfENumeroConta', N'10.0.13');
END;

COMMIT;
GO

