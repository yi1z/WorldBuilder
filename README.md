# WorldBuilder - Novel Writing Tool

A Windows desktop application for novel writing with an interactive system to help you organize your creative work.

## Features

### 📝 Main Writing
- Rich text editor with spell checking
- Clean, distraction-free interface for writing your novel
- **Volume and Chapter Management** - Organize your novel hierarchically
  - Create multiple volumes to group related chapters
  - Add chapters within each volume
  - Sidebar navigation with tree view structure
  - Automatic chapter numbering
  - Switch between chapters with instant content loading
  - Edit chapter titles inline
  - Each chapter stores its own content separately

### 👥 Characters
- Create and manage character profiles
- Add character names and detailed descriptions
- Quick access list view for easy navigation
- Real-time updates as you type

### 📋 Plot Outline
- Organize your story structure with plot points
- Add titles and descriptions for each plot point
- Track story progression and key events
- Easy add/delete functionality

### 🌍 Settings
- Document locations and world settings
- Create detailed descriptions of places in your story
- Organize all world-building elements in one place

## Getting Started

### Prerequisites
- .NET 9.0 SDK or later
- Windows 10 or later

### Running the Application

```bash
cd WorldBuilder
dotnet run
```

### Building the Application

```bash
cd WorldBuilder
dotnet build
```

## Usage

1. **Main Writing Tab**: 
   - Click "Add Volume" to create a new volume for your novel
   - Click "Add Chapter" to create chapters within a volume (automatically creates a volume if none exists)
   - Select a chapter from the sidebar tree to start writing
   - Edit the chapter title and content in the main area
   - Navigate between chapters by clicking on them in the sidebar
   - Delete volumes or chapters using the "Delete" buttons when selected

2. **Characters Tab**: Click "Add" to create new characters, select them to edit details

3. **Plot Outline Tab**: Add plot points to structure your story

4. **Settings Tab**: Document locations and world settings

## Project Structure

```
WorldBuilder/
├── Models/
│   ├── Volume.cs          # Volume data model (contains chapters)
│   ├── Chapter.cs         # Chapter data model (title and content)
│   ├── Character.cs       # Character data model
│   ├── PlotPoint.cs       # Plot point data model
│   └── Setting.cs         # Location/setting data model
├── MainWindow.xaml        # Main UI layout
├── MainWindow.xaml.cs     # UI logic and event handlers
├── App.xaml               # Application resources
└── WorldBuilder.csproj    # Project configuration
```

## Future Enhancements

This is an MVP version. Future enhancements may include:
- Save/Load project functionality
- Export to various formats (PDF, DOCX, etc.)
- Timeline view for plot events
- Character relationship mapping
- Chapter organization
- Word count tracking
- Dark mode theme
- And more!

## Technology Stack

- .NET 9.0
- WPF (Windows Presentation Foundation)
- C# 12

## License

This project is open source and available for personal and commercial use.