# Mohid Portfolio

A modern personal portfolio website built with **ASP.NET Core .NET 8** to showcase my software development projects, technical skills, education, and professional experience.

## 🌐 Live Portfolio

**Live Website:** https://mohidportfolio.runasp.net

## 📋 About the Project

**Mohid Portfolio** is a full-stack personal portfolio web application developed using **ASP.NET Core MVC, C#, .NET 8, Entity Framework Core, and SQL Server**.

The application provides a professional platform to showcase my projects, technical skills, education, work experience, and resume. It also includes an administrative dashboard for managing portfolio content and contact messages.

## ✨ Features

* Responsive personal portfolio website
* Professional profile and introduction
* Projects showcase
* Featured projects
* Technical skills management
* Education management
* Professional experience management
* Resume management
* Contact form
* Contact message management
* Admin authentication
* Admin dashboard
* Project CRUD management
* Skill CRUD management
* Experience management
* Education management
* Project image uploads
* SQL Server database integration
* Entity Framework Core migrations
* Responsive UI
* Production deployment

## 🛠️ Technology Stack

### Backend

* **C#**
* **ASP.NET Core MVC**
* **.NET 8**
* **Entity Framework Core**
* **SQL Server**

### Frontend

* **HTML5**
* **CSS3**
* **JavaScript**
* **Bootstrap**
* **Razor Views**

### Tools & Development

* **Visual Studio**
* **SQL Server Express**
* **SQL Server Management Studio (SSMS)**
* **Git**
* **GitHub**

## 🏗️ Project Structure

```text
MohidPortfolio
│
├── Controllers
│   ├── AdminController.cs
│   └── HomeController.cs
│
├── Data
│
├── Filters
│
├── Migrations
│
├── Models
│
├── Services
│
├── Views
│
├── wwwroot
│
├── .gitignore
├── appsettings.json
├── Program.cs
├── MohidPortfolio.csproj
├── MohidPortfolio.slnx
└── README.md
```

## 🗄️ Database

The application uses **Microsoft SQL Server** with **Entity Framework Core** for data access and database management.

Entity Framework Core migrations are included in the repository to manage database schema changes during development.

The local development connection uses SQL Server Express.

> **Security:** Database credentials, SMTP passwords, API keys, and other sensitive production configuration should never be committed to a public repository.

## ⚙️ Getting Started

### Prerequisites

Before running the project locally, make sure you have:

* .NET 8 SDK
* Visual Studio 2022 or later
* SQL Server / SQL Server Express
* SQL Server Management Studio (optional)
* Git

### 1. Clone the Repository

```bash
git clone https://github.com/mohidhere/Mohid-Portfolio-.git
```

### 2. Open the Project

Open the solution/project in **Visual Studio**.

### 3. Configure the Database

Update the local connection string in your local configuration:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=MohidPortfolioDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

### 4. Apply Entity Framework Migrations

Open the Package Manager Console or terminal and run:

```bash
dotnet ef database update
```

### 5. Build the Project

```bash
dotnet build
```

### 6. Run the Application

```bash
dotnet run
```

Or run the project directly from Visual Studio.

## 🔐 Configuration & Security

The repository contains only non-sensitive configuration required for development.

Sensitive information such as:

* Email passwords
* SMTP credentials
* API keys
* Production database credentials
* Authentication secrets

should be stored using environment variables, User Secrets, or secure hosting configuration.

Development-specific configuration files are excluded through `.gitignore`.

## 👨‍💻 Developer

### Muhammad Mohid Khan

**Junior Software Developer | .NET Developer**

I build web applications using **C#, ASP.NET Core, .NET, Entity Framework Core, and SQL Server**, with a focus on clean architecture, practical functionality, responsive interfaces, and maintainable code.

### 🔗 Links

* **Portfolio:** https://mohidportfolio.runasp.net
* **GitHub:** https://github.com/mohidhere
* **LinkedIn:** https://linkedin.com/in/muhammad-mohid-khan

## 🎯 Project Purpose

This project demonstrates practical experience in:

* ASP.NET Core MVC development
* C# programming
* .NET 8
* Entity Framework Core
* SQL Server
* CRUD operations
* MVC architecture
* Authentication and authorization
* Database migrations
* Form handling
* File/image uploads
* Admin dashboard development
* Responsive web design
* Git and GitHub
* Application deployment

## 📈 What I Learned

Through this project, I gained practical experience in developing and maintaining a complete web application, including:

* Designing an MVC-based application
* Working with Entity Framework Core
* Managing SQL Server databases
* Implementing CRUD functionality
* Building an admin management system
* Handling contact forms and uploaded media
* Debugging application and database issues
* Preparing an application for production deployment
* Using Git and GitHub for source control

## 📄 License

This project is a personal portfolio and demonstration project created by Muhammad Mohid Khan.
