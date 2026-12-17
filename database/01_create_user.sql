-- ============================================================================
-- 01_create_user.sql
-- Oracle 19c User / Schema Setup untuk Task Management Assessment
-- Jalankan sebagai SYSDBA atau user dengan privilege DBA (mis. SYS / SYSTEM)
-- ============================================================================

-- Jika menggunakan PDB (mis. ORCLPDB), aktifkan session ke PDB terlebih dahulu:
-- ALTER SESSION SET CONTAINER = ORCLPDB;

-- Jika ingin membuat di CDB root tanpa prefix C## (hanya jika diperlukan):
-- ALTER SESSION SET "_ORACLE_SCRIPT" = true;

CREATE USER TASK_APP IDENTIFIED BY "TaskApp123!"
    DEFAULT TABLESPACE USERS
    TEMPORARY TABLESPACE TEMP
    QUOTA 100M ON USERS;

GRANT CREATE SESSION TO TASK_APP;
GRANT CREATE TABLE TO TASK_APP;
GRANT CREATE SEQUENCE TO TASK_APP;
GRANT CREATE VIEW TO TASK_APP;
GRANT CREATE TRIGGER TO TASK_APP;
GRANT CREATE PROCEDURE TO TASK_APP;

-- Opsional untuk verifikasi
-- SELECT username, account_status, default_tablespace FROM dba_users WHERE username = 'TASK_APP';
