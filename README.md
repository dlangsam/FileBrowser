# File Browser SPA

A single-page application for browsing, searching, uploading, and downloading files from a configurable server directory. Built with C# .NET Web API and vanilla JavaScript.

## Features

- Browse directories and files
- Search files and folders recursively
- Upload files with validation
- Download files
- Display file/folder counts and total size
- Deep-linkable URLs (state preserved in URL)
- Path validation security (prevents directory traversal)
- Browser back/forward navigation support

## Requirements

- .NET 10.0 SDK or later
- Any modern web browser

## Setup and Run

### 1. Build the Project

```bash
dotnet build
```

### 2. Run the Application

```bash
dotnet run
```

The application will start on `https://localhost:7146` (or the port shown in the terminal).

### 3. Open in Browser

Navigate to `https://localhost:7146` in your web browser.

## Configuration

### Set the Home Directory

The browsable home directory is configured in `appsettings.json`:

```json
{
  "FileSystem": {
    "HomeDirectory": "./BrowsableFiles",
    "MaxUploadSizeBytes": 104857600,
    "AllowedExtensions": [
      ".txt",
      ".pdf",
      ".docx",
      ".xlsx",
      ".jpg",
      ".jpeg",
      ".png",
      ".gif",
      ".bmp"
    ]
  }
}
```

**To change the home directory:**

**Option 1: Edit appsettings.json**

1. Open `appsettings.json`
2. Update the `HomeDirectory` value to your desired path (relative or absolute)
3. Restart the application

**Option 2: Command Line Override**

```bash
dotnet run --FileSystem:HomeDirectory="/path/to/your/directory"
```

**Examples:**

- Relative path: `"./BrowsableFiles"`
- Absolute path: `"/Users/username/Documents"`
- Windows path: `"C:\\Users\\username\\Documents"`

### Upload Restrictions

- **Max file size:** 100MB (configurable via `MaxUploadSizeBytes`)
- **Allowed file types:** .txt, .pdf, .docx, .xlsx, .jpg, .jpeg, .png, .gif, .bmp (configurable via `AllowedExtensions`)

## Running Tests

The project includes unit tests for the API endpoints and security validation.

### Run All Tests

```bash
dotnet test TestProject.Tests/TestProject.Tests.csproj
```

### Test Coverage

- **PathValidator Tests** (4 tests)
  - Valid paths within home directory
  - Directory traversal prevention
  - Paths outside base directory
  - Nested paths

- **FilesController Tests** (13 tests)
  - Browse: valid paths, invalid paths, directory traversal, non-existent directories
  - Download: valid files, invalid paths, directory traversal, non-existent files
  - Search: valid queries, no results, empty queries, directory traversal, non-existent directories

## Project Structure

### Backend (C#)

```
Controllers/
  FilesController.cs          - API endpoints (Browse, Search, Upload, Download)

Models/
  BrowseResponse.cs           - Browse API response DTO
  SearchResponse.cs           - Search API response DTO
  FileItemDto.cs              - File/folder item DTO
  StatsDto.cs                 - Statistics DTO

Services/
  PathValidator.cs            - Security validation (prevents directory traversal)

Configuration/
  FileSystemOptions.cs        - Configuration model

TestProject.Tests/
  PathValidatorTests.cs       - Security validation tests
  FilesControllerTests.cs     - API endpoint tests
```

### Frontend (JavaScript)

```
wwwroot/
  index.html                  - SPA shell
  styles.css                  - Styling
  app.js                      - Application logic
    - File browsing
    - Search functionality
    - Upload/download
    - Hash-based routing
    - Deep-linking support
```

## API Endpoints

| Method | Endpoint                                  | Description             |
| ------ | ----------------------------------------- | ----------------------- |
| GET    | `/api/files/browse?path={path}`           | List directory contents |
| GET    | `/api/files/search?query={q}&path={path}` | Search files/folders    |
| GET    | `/api/files/download?path={path}`         | Download a file         |
| POST   | `/api/files/upload`                       | Upload a file           |

## Deep-Linking

The application state is maintained in the URL:

- **Browse:** `#/browse?path=Documents/Reports`
- **Search:** `#/search?query=invoice`
- **Home:** `#/`

You can copy these URLs and open them in a new tab to maintain the same view.

## Security

- **Path Validation:** All file paths are validated to prevent directory traversal attacks (e.g., `../../etc/passwd`)
- **Upload Validation:** File types and sizes are validated both client-side and server-side
- **Filename Sanitization:** Uploaded filenames are sanitized to remove invalid characters

## Architecture

- **Dependency Injection:** Configuration injected via `IOptions<FileSystemOptions>`
- **DTO Pattern:** API responses use Data Transfer Objects
- **Service Layer:** PathValidator handles security validation
- **Client-Side Routing:** Hash-based routing for deep-linking
- **Vanilla JavaScript:** No frameworks (React, Angular, etc.)

## Dependencies

### Runtime

- ASP.NET Core 10.0
- No external NuGet packages required

### Testing

- xUnit
- Microsoft.AspNetCore.Mvc.Testing

## Troubleshooting

### Port Already in Use

If port 7146 is already in use, the application will use a different port. Check the terminal output for the actual URL.

### Directory Not Found

Make sure the `HomeDirectory` path in `appsettings.json` exists. The application will create the `./BrowsableFiles` directory if it doesn't exist.

### Upload Fails

- Check that the file type is in the allowed extensions list
- Check that the file size is under 100MB
- Make sure you have write permissions to the target directory
