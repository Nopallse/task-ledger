-- ============================================================================
-- 03_seed_data.sql
-- Data awal opsional untuk pengujian (Jalankan sebagai TASK_APP)
-- Catatan: Untuk login dari API, sebaiknya register user melalui endpoint
-- /api/auth/register agar PASSWORD_HASH sesuai algoritma hashing .NET backend.
-- ============================================================================

INSERT INTO USERS (NAME, EMAIL, PASSWORD_HASH)
VALUES ('Demo User', 'demo@taskapp.local', 'PLACEHOLDER_HASH_REPLACE_VIA_REGISTER');

INSERT INTO TASKS (USER_ID, TITLE, DESCRIPTION, STATUS)
SELECT ID, 'Setup Oracle 19c Schema', 'Membuat tabel USERS, TASKS, dan TASK_HISTORY beserta index.', 'DONE'
FROM USERS WHERE EMAIL = 'demo@taskapp.local';

INSERT INTO TASKS (USER_ID, TITLE, DESCRIPTION, STATUS)
SELECT ID, 'Bangun REST API .NET', 'Implementasi CRUD tasks, JWT auth, validation, dan rate limiting.', 'IN_PROGRESS'
FROM USERS WHERE EMAIL = 'demo@taskapp.local';

INSERT INTO TASKS (USER_ID, TITLE, DESCRIPTION, STATUS)
SELECT ID, 'Bangun UI Angular', 'Membuat daftar task responsif dengan filter dan animasi status.', 'PENDING'
FROM USERS WHERE EMAIL = 'demo@taskapp.local';

INSERT INTO TASK_HISTORY (TASK_ID, USER_ID, ACTION, NEW_TITLE, NEW_STATUS, DETAILS)
SELECT t.ID, t.USER_ID, 'CREATED', t.TITLE, t.STATUS, 'Seed task awal'
FROM TASKS t
JOIN USERS u ON u.ID = t.USER_ID
WHERE u.EMAIL = 'demo@taskapp.local';

COMMIT;
