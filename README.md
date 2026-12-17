# Task Ledger — Full-Stack Task Management App

Full-stack task management application built with **Angular 21**, **.NET 10 Web API**, and **Oracle Database 19c**.

## Project Structure

```text
ITC/
├── database/
│   ├── 01_create_user.sql      # Oracle user/schema setup (TASK_APP)
│   ├── 02_create_schema.sql    # Tables (USERS, TASKS, TASK_HISTORY), constraints & indexes
│   └── 03_seed_data.sql        # Optional sample data
├── backend/
│   ├── TaskManager.slnx
│   └── TaskManager.Api/        # .NET 10 Web API (Clean layered architecture + Dapper + Oracle)
└── frontend/                   # Angular 21 standalone app (Signals, Reactive Forms, responsive UI)
```

## Features Covered

### Frontend (Angular)
- Task list displaying title, description, status (`PENDING`, `IN_PROGRESS`, `DONE`), and last updated time
- Add, edit, inline status update, delete (with inline confirmation), status filter tabs with live counts, and search
- JWT-based Sign In & Create Account pages with route guards and HTTP auth interceptor
- Responsive layout for desktop and mobile
- **Bonus:** Smooth CSS transitions/animations for task creation, status updates, modal dialogs, and history drawer (`prefers-reduced-motion` respected)

### Backend (.NET 10 Web API)
- RESTful CRUD endpoints for tasks scoped strictly to the authenticated user
- JWT Bearer authentication with BCrypt password hashing (`/api/auth/register`, `/api/auth/login`, `/api/auth/me`)
- Input validation (`DataAnnotations` + domain status checks) and standardized `ProblemDetails` global exception handling (including Oracle error mapping)
- **Bonus:** Per-IP rate limiting (`auth` and `api` policies) and structured HTTP request duration logging

### Database (Oracle 19c)
- Relational schema with `USERS`, `TASKS`, and `TASK_HISTORY`
- Data integrity: identity primary keys, unique email constraint, foreign keys (`ON DELETE CASCADE`), status/action `CHECK` constraints
- Indexing: `IX_TASKS_USER_ID`, `IX_TASKS_USER_STATUS`, `IX_TASKS_USER_CREATED`, `IX_TASK_HISTORY_TASK_ID`, `IX_TASK_HISTORY_USER_ID`
- **Bonus:** Transactional `TASK_HISTORY` audit log recording every creation and update (`GET /api/tasks/{id}/history`)

---

## Quick Start

### 1. Setup Oracle Database
1. Run `database/01_create_user.sql` as `SYS` or `SYSTEM` (uncomment `ALTER SESSION SET CONTAINER = ORCLPDB;` if using a PDB).
2. Connect as `TASK_APP` (`TaskApp123!`) and run `database/02_create_schema.sql`.
3. *(Optional)* Update the connection string in `backend/TaskManager.Api/appsettings.Development.json` if your Oracle service name is not `localhost:1521/ORCL`.

### 2. Run Backend (.NET 10)
```powershell
dotnet run --project backend/TaskManager.Api
```
The API listens on `http://localhost:5231`.
- Health check: `GET http://localhost:5231/api/health`
- OpenAPI spec (Development): `GET http://localhost:5231/openapi/v1.json`

### 3. Run Frontend (Angular)
```powershell
cd frontend
npm start
```
Open `http://localhost:4200` in your browser, create an account, and start managing tasks.

---

## API Endpoints

| Method | Endpoint | Auth | Description |
| :--- | :--- | :---: | :--- |
| `GET` | `/api/health` | Public | Verifies API and Oracle DB connectivity |
| `POST` | `/api/auth/register` | Public | Register a new user and return JWT |
| `POST` | `/api/auth/login` | Public | Authenticate user and return JWT |
| `GET` | `/api/auth/me` | Bearer | Get current authenticated user profile |
| `GET` | `/api/tasks?status=&search=` | Bearer | List user tasks with optional status/search filters |
| `GET` | `/api/tasks/{id}` | Bearer | Get a single task by ID |
| `POST` | `/api/tasks` | Bearer | Create a task (writes `CREATED` audit log) |
| `PUT` | `/api/tasks/{id}` | Bearer | Update a task (writes `UPDATED` / `STATUS_CHANGED` audit log) |
| `DELETE` | `/api/tasks/{id}` | Bearer | Delete a task |
| `GET` | `/api/tasks/{id}/history` | Bearer | Get chronological audit history for a task |
