# ASP.NET Web API Backend

This is the backend API for the application, built with ASP.NET Core 9.0.

## 📋 Prerequisites

Before running the application, ensure you have the following installed:

* **[.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)** (Required)
* **[Docker Desktop](https://www.docker.com/products/docker-desktop)** (For running the database)

## 🚀 Getting Started

Follow these steps to get the application running locally.

### Step 1: Start the Database

The application requires a SQL Server database. Use the included Docker Compose file to start it.

1.  Open your terminal in the root directory.
2.  Run the following command:
    ```bash
    docker-compose up -d
    ```

**⚠️ Important: Database Credentials**
The `appsettings.json` and Docker container are configured to use the following credentials. If you are setting up the database manually, please ensure these match:

| Setting | Value |
| :--- | :--- |
| **Server** | `localhost,1433` |
| **Database** | `DZH` |
| **User ID** | `sa` |
| **Password** | `Root1234!` |

Once the database container is running:

1.  Run the migrations:
    ```bash
    dotnet ef database update
    ```

<<<<<<< HEAD
2. Run the seeders:
   ```bash
    dotnet run -- --seed
    ```

=======
>>>>>>> 8a1098f43ded4d71e1a590bfacee2d5ccac28632
### Step 2: Run the API

 You can start the Web API.

1.  Restore the dependencies:
    ```bash
    dotnet restore
    ```

2.  Run the application:
    ```bash
    dotnet run
    ```

## 📚 API Documentation

Once the application is running, you can view the Swagger UI to test the endpoints:

* **Swagger UI:** `https://localhost:<YOUR_PORT>/swagger`