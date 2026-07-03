/* =============================================================================
   seed_tpv.sql
   -----------------------------------------------------------------------------
   Makes the TPV usable on a fresh posdb:
     1. Creates the stored procedures the app calls but that were never part of
        the EF model (so EnsureCreated never created them):
            - ObtenirComanda    (read orders, shape must match the JoinComanda entity)
            - AfegirComanda     (append a dish to a table's active order)
            - BorrarComanda     (delete an order and its lines)
            - ObtenirReserva    (read reservations, shape must match the Reserva entity)
            - CrearReserva      (insert a reservation)
            - ObtenirCarta      (read the menu, shape must match the Carta entity)
            - AdminCrearPlat    (insert a menu dish)
            - AdminEsborrarPlat (delete a menu dish)
            - AdminEditarPreuPlat (update a dish's price)
            - ActualitzarPlat   (update all fields of a dish)
            - ObtenirTaula      (read a table, shape must match the Taula entity)
            - InsertarTaula     (create a table with a given number)
     2. Seeds demo data: menu (Carta), tables (Taula) and a couple of sample
        orders (Comanda + Detallcomanda) so the TPV shows something on load.

   Idempotent: procedures use CREATE OR ALTER; demo data is only inserted when
   the target table is empty.

   This file is embedded in the assembly (see ultimatum.csproj <EmbeddedResource>)
   and runs automatically at startup via DatabaseSeed.EnsureAsync, so a fresh
   posdb is provisioned without any manual step.

   To apply it by hand against the running container instead:
     podman cp pos-work/ultimatum/Data/seed_tpv.sql pos-work-db:/tmp/seed_tpv.sql
     podman exec pos-work-db /opt/mssql-tools18/bin/sqlcmd \
       -S localhost -U sa -P "$SA_PASSWORD" -C -d posdb -i /tmp/seed_tpv.sql
   ============================================================================= */

SET NOCOUNT ON;
GO

/* ---------- Stored procedure: read orders for the TPV ---------------------- */
-- Returns one row per order line, joined with its dish. Column names must match
-- the JoinComanda entity exactly (EF maps the result set by column name).
-- @idusuari is accepted for compatibility with the caller but not used to filter
-- (the tables have no per-user column).
CREATE OR ALTER PROCEDURE dbo.ObtenirComanda
    @idusuari NVARCHAR(450) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        c.idcomanda,
        c.numerocomanda,
        c.datacomanda,
        c.estatcomanda,
        c.platscomanda,
        d.iddetallcomanda,
        d.quantitatcomanda,
        d.numeroronda,
        ca.idcartaplat,
        ca.nomplat,
        ca.imatgeplat,
        ca.quantitatplat,
        ca.categoriaplat,
        ca.alergenplat,
        ca.preuplat,
        ca.ingredientsplat,
        ca.unitatplat,
        c.idtaulanumero
    FROM Comanda c
    INNER JOIN Detallcomanda d ON d.idcomanda = c.idcomanda
    INNER JOIN Carta ca        ON ca.idcartaplat = d.idcartaplat
    ORDER BY c.idtaulanumero, c.idcomanda, d.numeroronda, d.iddetallcomanda;
END
GO

/* ---------- Stored procedure: append a dish to a table's order ------------- */
-- Reuses the table's active order (estatcomanda = 1) or opens a new one, then
-- inserts the order line. @quantitatplat is the ordered quantity for the line.
CREATE OR ALTER PROCEDURE dbo.AfegirComanda
    @idcartaplat   INT,
    @quantitatplat INT,
    @idtaulanumero INT,
    @numeroronda   INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @idcomanda INT;

    SELECT TOP (1) @idcomanda = idcomanda
    FROM Comanda
    WHERE idtaulanumero = @idtaulanumero
      AND estatcomanda = 1
    ORDER BY idcomanda DESC;

    IF @idcomanda IS NULL
    BEGIN
        DECLARE @numerocomanda INT =
            ISNULL((SELECT MAX(numerocomanda) FROM Comanda), 0) + 1;

        INSERT INTO Comanda
            (numerocomanda, datacomanda, estatcomanda, idtaulanumero, platscomanda, Taulaidtaulanumero)
        VALUES
            (@numerocomanda, SYSDATETIME(), 1, @idtaulanumero, 0, @idtaulanumero);

        SET @idcomanda = CAST(SCOPE_IDENTITY() AS INT);
    END

    INSERT INTO Detallcomanda
        (idcomanda, idcartaplat, numeroronda, quantitatcomanda, Comandaidcomanda, Cartaidcartaplat)
    VALUES
        (@idcomanda, @idcartaplat, @numeroronda, @quantitatplat, @idcomanda, @idcartaplat);

    UPDATE Comanda
    SET platscomanda = (SELECT ISNULL(SUM(quantitatcomanda), 0)
                        FROM Detallcomanda WHERE idcomanda = @idcomanda)
    WHERE idcomanda = @idcomanda;
END
GO

/* ---------- Stored procedure: read reservations ---------------------------- */
-- Returns every reservation, newest first. Column names must match the Reserva
-- entity exactly (EF maps the FromSqlRaw result set by column name).
CREATE OR ALTER PROCEDURE dbo.ObtenirReserva
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        idreserva,
        nomreserva,
        correureserva,
        telefonreserva,
        datareserva,
        horarireserva,
        quantitatreserva,
        observacionsreserva
    FROM Reserva
    ORDER BY datareserva DESC, idreserva DESC;
END
GO

/* ---------- Stored procedure: insert a reservation ------------------------- */
CREATE OR ALTER PROCEDURE dbo.CrearReserva
    @nomreserva          NVARCHAR(MAX),
    @correureserva       NVARCHAR(MAX) = NULL,
    @telefonreserva      NVARCHAR(MAX) = NULL,
    @datareserva         DATETIME2,
    @horarireserva       NVARCHAR(MAX) = NULL,
    @quantitatreserva    INT,
    @observacionsreserva NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO Reserva
        (nomreserva, correureserva, telefonreserva, datareserva, horarireserva, quantitatreserva, observacionsreserva)
    VALUES
        (@nomreserva, @correureserva, @telefonreserva, @datareserva, @horarireserva, @quantitatreserva, @observacionsreserva);
END
GO

/* ---------- Stored procedure: delete an order ------------------------------ */
-- Removes an order and its lines. Detallcomanda rows are deleted first so the
-- foreign key back to Comanda does not block the delete.
CREATE OR ALTER PROCEDURE dbo.BorrarComanda
    @idcomanda INT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM Detallcomanda
    WHERE idcomanda = @idcomanda OR Comandaidcomanda = @idcomanda;

    DELETE FROM Comanda
    WHERE idcomanda = @idcomanda;
END
GO

/* ---------- Stored procedure: read the menu -------------------------------- */
-- Returns every dish. Column names must match the Carta entity exactly.
CREATE OR ALTER PROCEDURE dbo.ObtenirCarta
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        idcartaplat,
        nomplat,
        imatgeplat,
        quantitatplat,
        categoriaplat,
        alergenplat,
        preuplat,
        ingredientsplat,
        unitatplat
    FROM Carta
    ORDER BY categoriaplat, nomplat;
END
GO

/* ---------- Stored procedure: create a dish -------------------------------- */
-- @idusuari is accepted for audit compatibility with the caller but not stored
-- (Carta has no per-user column). New dishes default to quantitatplat = 1.
CREATE OR ALTER PROCEDURE dbo.AdminCrearPlat
    @nomcarta        NVARCHAR(MAX),
    @preu            DECIMAL(18, 2),
    @idusuari        NVARCHAR(450) = NULL,
    @imatge          NVARCHAR(MAX) = NULL,
    @categoriaplat   NVARCHAR(MAX) = NULL,
    @alergenplat     NVARCHAR(MAX) = NULL,
    @ingredientsplat NVARCHAR(MAX) = NULL,
    @unitatplat      INT = 1
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO Carta
        (nomplat, imatgeplat, quantitatplat, categoriaplat, alergenplat, preuplat, ingredientsplat, unitatplat)
    VALUES
        (@nomcarta, @imatge, 1, @categoriaplat, @alergenplat, @preu, @ingredientsplat, @unitatplat);
END
GO

/* ---------- Stored procedure: delete a dish -------------------------------- */
-- @idusuari is accepted for audit compatibility but not used. The delete is
-- blocked by the foreign key if the dish is still referenced by an order line.
CREATE OR ALTER PROCEDURE dbo.AdminEsborrarPlat
    @idcartaplat INT,
    @idusuari    NVARCHAR(450) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM Carta
    WHERE idcartaplat = @idcartaplat;
END
GO

/* ---------- Stored procedure: update a dish's price ------------------------ */
CREATE OR ALTER PROCEDURE dbo.AdminEditarPreuPlat
    @idcartaplat INT,
    @noupreu     DECIMAL(18, 2)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE Carta
    SET preuplat = @noupreu
    WHERE idcartaplat = @idcartaplat;
END
GO

/* ---------- Stored procedure: update all fields of a dish ------------------ */
CREATE OR ALTER PROCEDURE dbo.ActualitzarPlat
    @idcartaplat     INT,
    @nomplat         NVARCHAR(MAX) = NULL,
    @preuplat        DECIMAL(18, 2) = NULL,
    @imatgeplat      NVARCHAR(MAX) = NULL,
    @categoriaplat   NVARCHAR(MAX) = NULL,
    @alergenplat     NVARCHAR(MAX) = NULL,
    @ingredientsplat NVARCHAR(MAX) = NULL,
    @unitatplat      INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE Carta
    SET nomplat         = @nomplat,
        preuplat        = @preuplat,
        imatgeplat      = @imatgeplat,
        categoriaplat   = @categoriaplat,
        alergenplat     = @alergenplat,
        ingredientsplat = @ingredientsplat,
        unitatplat      = @unitatplat
    WHERE idcartaplat = @idcartaplat;
END
GO

/* ---------- Stored procedure: read one table ------------------------------- */
-- Looks up by idtaulanumero (the app treats the table number as its id).
-- Column names must match the Taula entity exactly.
CREATE OR ALTER PROCEDURE dbo.ObtenirTaula
    @idtaulanumero INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        idtaulanumero,
        taulanumero,
        quantitattaula,
        totalpagartaula,
        capacitattaula,
        formataula,
        pagamenttaula
    FROM Taula
    WHERE idtaulanumero = @idtaulanumero;
END
GO

/* ---------- Stored procedure: create a table ------------------------------- */
-- The caller passes the desired table number, which becomes the row's
-- idtaulanumero (that is the value the app filters and displays). IDENTITY_INSERT
-- lets us set it explicitly. Idempotent: does nothing if the table already exists.
CREATE OR ALTER PROCEDURE dbo.InsertarTaula
    @idtaulanumero INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM Taula WHERE idtaulanumero = @idtaulanumero)
    BEGIN
        SET IDENTITY_INSERT Taula ON;

        INSERT INTO Taula
            (idtaulanumero, taulanumero, quantitattaula, totalpagartaula, capacitattaula, formataula, pagamenttaula)
        VALUES
            (@idtaulanumero, @idtaulanumero, 0, 0, 0, 0, 0);

        SET IDENTITY_INSERT Taula OFF;
    END
END
GO

/* ---------- Demo menu (Carta) ---------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM Carta)
BEGIN
    INSERT INTO Carta (nomplat, imatgeplat, quantitatplat, categoriaplat, alergenplat, preuplat, ingredientsplat, unitatplat)
    VALUES
        (N'Edamame',             N'', 1, N'Entrants',      N'Soja',              4.50,  N'Soja, sal',                         1),
        (N'Gyoza de pollastre',  N'', 1, N'Entrants',      N'Gluten',            6.00,  N'Pollastre, massa, verdures',        5),
        (N'Sopa de miso',        N'', 1, N'Entrants',      N'Soja',              3.50,  N'Miso, tofu, alga wakame',           1),
        (N'Maki salmó (8u)',     N'', 1, N'Maki',          N'Peix',              7.00,  N'Arròs, salmó, alga nori',           8),
        (N'California roll (8u)',N'', 1, N'Maki',          N'Peix, ou, gluten',  8.50,  N'Surimi, alvocat, cogombre',         8),
        (N'Nigiri salmó (2u)',   N'', 1, N'Nigiri',        N'Peix',              5.00,  N'Arròs, salmó',                      2),
        (N'Nigiri tonyina (2u)', N'', 1, N'Nigiri',        N'Peix',              5.50,  N'Arròs, tonyina',                    2),
        (N'Sashimi mixt (9u)',   N'', 1, N'Sashimi',       N'Peix',             12.00,  N'Salmó, tonyina, llobarro',          9),
        (N'Yakisoba',            N'', 1, N'Plats calents', N'Gluten, soja',      9.50,  N'Fideus, verdures, salsa',           1),
        (N'Mochi (2u)',          N'', 1, N'Postres',       N'Gluten',            4.00,  N'Mochi de te verd i maduixa',        2);
END
GO

/* ---------- Demo tables (Taula) -------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM Taula)
BEGIN
    INSERT INTO Taula (taulanumero, quantitattaula, totalpagartaula, capacitattaula, formataula, pagamenttaula)
    VALUES
        (1, 0, 0, 2, 0, 0),
        (2, 0, 0, 2, 0, 0),
        (3, 0, 0, 4, 0, 0),
        (4, 0, 0, 4, 0, 0),
        (5, 0, 0, 6, 0, 0),
        (6, 0, 0, 6, 0, 0);
END
GO

/* ---------- Demo orders (via the SP, so the logic is exercised) ------------ */
IF NOT EXISTS (SELECT 1 FROM Comanda)
BEGIN
    DECLARE @maki   INT = (SELECT idcartaplat FROM Carta WHERE nomplat = N'Maki salmó (8u)');
    DECLARE @eda    INT = (SELECT idcartaplat FROM Carta WHERE nomplat = N'Edamame');
    DECLARE @mochi  INT = (SELECT idcartaplat FROM Carta WHERE nomplat = N'Mochi (2u)');
    DECLARE @yaki   INT = (SELECT idcartaplat FROM Carta WHERE nomplat = N'Yakisoba');
    DECLARE @nigsal INT = (SELECT idcartaplat FROM Carta WHERE nomplat = N'Nigiri salmó (2u)');
    DECLARE @cali   INT = (SELECT idcartaplat FROM Carta WHERE nomplat = N'California roll (8u)');

    -- Taula 1: two rounds
    EXEC dbo.AfegirComanda @idcartaplat = @maki,  @quantitatplat = 2, @idtaulanumero = 1, @numeroronda = 1;
    EXEC dbo.AfegirComanda @idcartaplat = @eda,   @quantitatplat = 1, @idtaulanumero = 1, @numeroronda = 1;
    EXEC dbo.AfegirComanda @idcartaplat = @mochi, @quantitatplat = 2, @idtaulanumero = 1, @numeroronda = 2;

    -- Taula 3: one round
    EXEC dbo.AfegirComanda @idcartaplat = @yaki,   @quantitatplat = 1, @idtaulanumero = 3, @numeroronda = 1;
    EXEC dbo.AfegirComanda @idcartaplat = @nigsal, @quantitatplat = 2, @idtaulanumero = 3, @numeroronda = 1;
    EXEC dbo.AfegirComanda @idcartaplat = @cali,   @quantitatplat = 1, @idtaulanumero = 3, @numeroronda = 1;
END
GO
