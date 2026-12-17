-- =====================================================================
--  Developer Team Performance Tracker
--  PostgreSQL schema, seed data, and stored functions
--  Universitas Gadjah Mada - IT Junior Project Practical Exam 2
-- =====================================================================
--  Run this whole file once against a fresh database, e.g.:
--      createdb devtracker
--      psql -U postgres -d devtracker -f setup.sql
--  or paste it into the pgAdmin Query Tool connected to "devtracker".
-- =====================================================================

-- ------------------------------------------------------------------
-- 1. Tables (matching the ERD in Figure 1)
-- ------------------------------------------------------------------
DROP TABLE IF EXISTS developer CASCADE;
DROP TABLE IF EXISTS project   CASCADE;

CREATE TABLE project (
    id_project   SERIAL       PRIMARY KEY,
    project_name VARCHAR(100) NOT NULL,
    client       VARCHAR(100) NOT NULL,
    budget       NUMERIC(18,2) NOT NULL CHECK (budget >= 0)
);

CREATE TABLE developer (
    id_dev            SERIAL       PRIMARY KEY,
    id_project        INT          NOT NULL REFERENCES project(id_project),
    dev_name          VARCHAR(100) NOT NULL,
    -- contract_status: 'fulltime' or 'freelance'
    contract_status   VARCHAR(20)  NOT NULL CHECK (contract_status IN ('fulltime','freelance')),
    features_completed INT         NOT NULL DEFAULT 0 CHECK (features_completed >= 0),
    bug_count         INT          NOT NULL DEFAULT 0 CHECK (bug_count >= 0)
);

-- ------------------------------------------------------------------
-- 2. Seed the fixed projects (Figure 2 project data)
-- ------------------------------------------------------------------
INSERT INTO project (project_name, client, budget) VALUES
    ('Web Company Profile', 'CV Sejahtera',            8000000),
    ('QR Parking System',   'Transportation Agency',  15000000),
    ('IoT Agriculture App', 'Tani Maju Indonesia',    25000000),
    ('E-Commerce Startup',  'PT Maju Mundur',        100000000),
    ('AI Fraud Detection',  'Unicorn Fintech',       150000000);

-- ------------------------------------------------------------------
-- 3. Seed at least 5 developers (spec requirement #5)
-- ------------------------------------------------------------------
INSERT INTO developer (id_project, dev_name, contract_status, features_completed, bug_count) VALUES
    (1, 'Budi Santoso',   'fulltime',  10, 2),
    (1, 'Siti Aminah',    'freelance',  5, 1),
    (2, 'Andi Wijaya',    'fulltime',   8, 3),
    (3, 'Rina Kartika',   'freelance', 12, 4),
    (4, 'Dewi Lestari',   'fulltime',  15, 1),
    (5, 'Joko Prasetyo',  'freelance',  9, 0);

-- =====================================================================
-- 4. Stored FUNCTIONS (Part B, requirement #6)
--    At least 2 functions so no raw SQL is embedded in C#.
-- =====================================================================

-- 4a. Return every developer joined with its project.
--     The C# app calls this instead of writing a SELECT ... JOIN.
CREATE OR REPLACE FUNCTION fn_get_developers()
RETURNS TABLE (
    id_dev             INT,
    dev_name           VARCHAR,
    contract_status    VARCHAR,
    id_project         INT,
    project_name       VARCHAR,
    client             VARCHAR,
    budget             NUMERIC,
    features_completed INT,
    bug_count          INT
)
LANGUAGE sql
AS $$
    SELECT d.id_dev, d.dev_name, d.contract_status,
           p.id_project, p.project_name, p.client, p.budget,
           d.features_completed, d.bug_count
    FROM developer d
    JOIN project   p ON p.id_project = d.id_project
    ORDER BY d.id_dev;
$$;

-- 4b. Return the list of fixed projects (for the two dropdowns / project table).
CREATE OR REPLACE FUNCTION fn_get_projects()
RETURNS TABLE (
    id_project   INT,
    project_name VARCHAR,
    client       VARCHAR,
    budget       NUMERIC
)
LANGUAGE sql
AS $$
    SELECT p.id_project, p.project_name, p.client, p.budget
    FROM project p
    ORDER BY p.id_project;
$$;

-- 4c. How much of a project's budget is already committed as total salary.
--     Used by the app to enforce "insert/edit must not exceed budget".
--     p_exclude_dev lets an UPDATE ignore the row being edited.
--     Mirrors the Part B salary formulas so the guard is authoritative in the DB too.
CREATE OR REPLACE FUNCTION fn_project_committed_salary(
    p_id_project  INT,
    p_exclude_dev INT DEFAULT NULL
)
RETURNS NUMERIC
LANGUAGE sql
AS $$
    SELECT COALESCE(SUM(
        CASE
            WHEN d.contract_status = 'fulltime' THEN
                5000000 +  -- base salary
                GREATEST(0, 10 * d.features_completed - 5 * d.bug_count) * 20000
            ELSE  -- freelance
                CASE
                    WHEN d.features_completed = 0 THEN 0
                    ELSE
                        (CASE
                            WHEN GREATEST(0, 100 * (1 - (2.0 * d.bug_count) / (3.0 * d.features_completed))) >= 80
                                THEN 500000
                            WHEN GREATEST(0, 100 * (1 - (2.0 * d.bug_count) / (3.0 * d.features_completed))) >= 50
                                THEN 400000
                            ELSE 250000
                        END) * d.features_completed
                END
        END
    ), 0)
    FROM developer d
    WHERE d.id_project = p_id_project
      AND (p_exclude_dev IS NULL OR d.id_dev <> p_exclude_dev);
$$;

-- ------------------------------------------------------------------
-- Quick self-test (optional):
--   SELECT * FROM fn_get_developers();
--   SELECT * FROM fn_get_projects();
--   SELECT fn_project_committed_salary(1);
-- ------------------------------------------------------------------
