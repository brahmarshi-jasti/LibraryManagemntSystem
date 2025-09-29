# Library Management System

A comprehensive microservices-based library management system built with .NET 8, featuring book management, user management, loan tracking, and administrative dashboards.

## 🏗️ Architecture

This system follows a microservices architecture pattern with the following components:

### **Microservices**
- **Book Service** (`/src/Services/LibraryManagement.BookService`) - Manages book inventory and catalog
- **User Service** (`/src/Services/LibraryManagement.UserService`) - Handles user registration and management
- **Loan Service** (`/src/Services/LibraryManagement.LoanService`) - Manages book loans and returns

### **Web Applications**
- **Main Web App** (`/src/Web/LibraryManagement.Web`) - Customer-facing web interface
- **Admin Dashboard** (`/src/Web/LibraryManagement.AdminDashboard`) - Administrative interface using Blazor

### **Infrastructure**
- **Shared Library** (`/src/Shared/LibraryManagement.Shared`) - Common DTOs and models
- **Infrastructure Layer** (`/src/Infrastructure/LibraryManagement.Infrastructure`) - Data access and caching

## 🛠️ Technology Stack

- **.NET 8** - Core framework
- **ASP.NET Core** - Web API and MVC
- **Entity Framework Core** - ORM for database operations
- **SQL Server** - Primary database
- **Redis** - Distributed caching
- **Elasticsearch** - Logging and search
- **Docker** - Containerization
- **Serilog** - Structured logging
- **AutoMapper** - Object mapping
- **FluentValidation** - Input validation
- **Swagger/OpenAPI** - API documentation
- **Prometheus** - Metrics collection
- **Blazor Server** - Admin dashboard UI

## 🚀 Getting Started

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop)
- [SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) (or use Docker container)

### Quick Start with Docker

1. **Clone the repository**
   ```bash
   git clone https://github.com/brahmarshi-jasti/LibraryManagemntSystem.git
   cd LibraryManagementSystem
   ```

2. **Start all services using Docker Compose**
   ```bash
   docker-compose up -d
   ```

3. **Access the applications**
   - Main Web App: http://localhost:8080
   - Admin Dashboard: http://localhost:8081
   - Book Service API: http://localhost:5001/swagger
   - User Service API: http://localhost:5002/swagger
   - Loan Service API: http://localhost:5003/swagger

### Manual Setup

1. **Database Setup**
   ```bash
   # Start SQL Server (if using Docker)
   docker run -e "ACCEPT_EULA=Y" -e "SA_PASSWORD=LibraryAdmin123!" -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest
   
   # Start Redis
   docker run -d -p 6379:6379 redis:7-alpine
   
   # Start Elasticsearch
   docker run -d -p 9200:9200 -e "discovery.type=single-node" -e "xpack.security.enabled=false" docker.elastic.co/elasticsearch/elasticsearch:8.11.0
   ```

2. **Run Database Migrations**
   ```bash
   cd src/Services/LibraryManagement.BookService
   dotnet ef database update
   
   cd ../LibraryManagement.UserService
   dotnet ef database update
   
   cd ../LibraryManagement.LoanService
   dotnet ef database update
   ```

3. **Start the services**
   ```bash
   # Terminal 1 - Book Service
   cd src/Services/LibraryManagement.BookService
   dotnet run
   
   # Terminal 2 - User Service
   cd src/Services/LibraryManagement.UserService
   dotnet run
   
   # Terminal 3 - Loan Service
   cd src/Services/LibraryManagement.LoanService
   dotnet run
   
   # Terminal 4 - Web App
   cd src/Web/LibraryManagement.Web
   dotnet run
   
   # Terminal 5 - Admin Dashboard
   cd src/Web/LibraryManagement.AdminDashboard
   dotnet run
   ```

## 📁 Project Structure

```
LibraryManagementSystem/
├── docker-compose.yml                 # Docker composition
├── LibraryManagementSystem.sln       # Solution file
├── src/
│   ├── Infrastructure/
│   │   └── LibraryManagement.Infrastructure/
│   │       ├── Data/                  # Database context
│   │       └── Services/              # Infrastructure services
│   ├── Services/                      # Microservices
│   │   ├── LibraryManagement.BookService/
│   │   ├── LibraryManagement.UserService/
│   │   └── LibraryManagement.LoanService/
│   ├── Shared/
│   │   └── LibraryManagement.Shared/  # Common DTOs and models
│   └── Web/
│       ├── LibraryManagement.Web/     # Customer web app
│       └── LibraryManagement.AdminDashboard/ # Admin interface
```

## 🔧 Configuration

### Connection Strings

Update `appsettings.json` in each service:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=LibraryManagementDB;User Id=sa;Password=LibraryAdmin123!;TrustServerCertificate=true;",
    "Redis": "localhost:6379",
    "Elasticsearch": "http://localhost:9200"
  }
}
```

### Service URLs

Configure service URLs in web applications:

```json
{
  "ApiServices": {
    "BookService": "http://localhost:5001",
    "UserService": "http://localhost:5002",
    "LoanService": "http://localhost:5003"
  }
}
```

## 📊 Monitoring & Observability

- **Health Checks**: Available at `/health` endpoint on each service
- **Metrics**: Prometheus metrics at `/metrics` endpoint
- **Logging**: Structured logging with Serilog to Elasticsearch
- **API Documentation**: Swagger UI available in development mode

## 🧪 Testing

```bash
# Run all tests
dotnet test

# Run specific project tests
dotnet test src/Services/LibraryManagement.BookService.Tests
```

## 🚢 Deployment

### Docker Deployment

```bash
# Build and deploy all services
docker-compose up --build -d

# Scale specific services
docker-compose up --scale bookservice=3 -d
```

### Kubernetes Deployment

Kubernetes manifests are available in the `/k8s` directory (if you plan to add them).

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add some amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

## 📝 API Documentation

### Book Service Endpoints
- `GET /api/books` - Get all books with pagination
- `GET /api/books/{id}` - Get book by ID
- `POST /api/books` - Create new book
- `PUT /api/books/{id}` - Update book
- `DELETE /api/books/{id}` - Delete book

### User Service Endpoints
- `GET /api/users` - Get all users with pagination
- `GET /api/users/{id}` - Get user by ID
- `POST /api/users` - Create new user
- `PUT /api/users/{id}` - Update user
- `DELETE /api/users/{id}` - Delete user

### Loan Service Endpoints
- `GET /api/loans` - Get all loans with pagination
- `GET /api/loans/{id}` - Get loan by ID
- `POST /api/loans` - Create new loan
- `PUT /api/loans/{id}/return` - Return book

## 🔒 Security

- Input validation using FluentValidation
- CORS configuration for web applications
- Structured logging for audit trails
- Health checks for service monitoring

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 👥 Authors

- **Brahmarshi Jasti** - *Initial work* - [brahmarshi-jasti](https://github.com/brahmarshi-jasti)

## 🙏 Acknowledgments

- Built with .NET 8 and modern microservices patterns
- Inspired by domain-driven design principles
- Uses industry-standard logging and monitoring practices
