````markdown
# 🌌 ASP.NET Web API Backend

This is the **backend API** for the application, built with **ASP.NET Core 9.0**.

> ⚡ Optimized for **development and testing** with Dockerized SQL Server.

---

## 📋 Prerequisites

Make sure you have the following installed before running the project:

- **.NET 9.0 SDK** – [Download here](https://dotnet.microsoft.com/download/dotnet/9.0)  
- **Docker Desktop** – [Download here](https://www.docker.com/products/docker-desktop) (for SQL Server database)

---

## 🚀 Getting Started

Follow these steps to run the application locally.

---

### 🟢 Step 1: Start the Database

The project uses **SQL Server** in Docker. Run the following in the project root:

```bash
docker-compose up -d
```

**⚠️ Database Credentials**

| Setting   | Value           |
|-----------|-----------------|
| Server    | localhost,1433  |
| Database  | DZH             |
| User ID   | sa              |
| Password  | Root1234!       |

> Make sure these match if you set up the database manually.

---

### 🔧 Step 2: Generate Migrations (Optional)

If you are setting up the project for the first time or adding new entities:

```bash
dotnet ef migrations add InitialCreate
```

> ✅ Skip this step if migrations are already included in the project.

---

### 🚀 Step 3: Run the API

1. Restore dependencies:

```bash
dotnet restore
```

2. Run the application:

```bash
dotnet run
```

> The application will automatically apply any pending migrations.

3. Seed the database (optional):

```bash
dotnet run -- --seed
```

> This populates the database with **initial test data**.

---

## 📚 API Documentation

Swagger UI is available once the API is running:

- **URL:** `https://localhost:<YOUR_PORT>/swagger`

> Explore all endpoints directly from your browser.

---

## 🛑 Step 4: Stop the Database

Stop Docker containers when finished:

```bash
docker-compose down
```

---

## 🧰 Project Structure

```
/Backend
│
├─ Controllers/   # API controllers
├─ Models/        # Data models
├─ Data/          # EF Core DbContext & Migrations
├─ Services/      # Business logic
├─ Program.cs     # App entry point
└─ appsettings.json
```

---

## 💡 Tips
 
- Make sure Docker is running **before starting the API**.  


---




