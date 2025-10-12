# WorldBuilder - Feature Documentation

## Volume and Chapter Management

### Overview
The main writing tab now includes a comprehensive volume and chapter management system with a hierarchical sidebar that allows you to organize your novel into volumes and chapters.

### Key Features

#### 1. Hierarchical Structure
- **Volumes** (📚) - Top-level containers for grouping chapters
  - Can contain multiple chapters
  - Automatically numbered (Volume 1, Volume 2, etc.)
  - Expandable/collapsible in the tree view
  
- **Chapters** (📄) - Individual writing units
  - Belong to a parent volume
  - Automatically numbered within each volume (Chapter 1, Chapter 2, etc.)
  - Each chapter has its own title and content

#### 2. Sidebar Navigation
Located on the left side of the Main Writing tab:
- **Tree View Display**: Shows volumes and chapters in a hierarchical structure
- **Visual Icons**: 📚 for volumes, 📄 for chapters
- **Easy Navigation**: Click any chapter to load its content
- **Width**: 280px fixed width with a light gray background (#F5F5F5)

#### 3. Management Controls
Two rows of buttons at the bottom of the sidebar:

**Volume Controls:**
- `Add Volume` - Creates a new volume
- `Delete` - Removes the selected volume (and all its chapters)

**Chapter Controls:**
- `Add Chapter` - Creates a new chapter
  - If a volume is selected: adds to that volume
  - If a chapter is selected: adds to the chapter's parent volume
  - If nothing is selected: adds to the most recent volume
  - If no volumes exist: automatically creates "Volume 1" first
- `Delete` - Removes the selected chapter

#### 4. Writing Area
The main content area includes:
- **Title Field**: Edit the chapter title (updates the tree view in real-time)
- **Content Editor**: Large text area for writing
  - Spell checking enabled
  - Text wrapping enabled
  - Scrollable for long content
  - Disabled when no chapter is selected

#### 5. Smart Behavior

**Content Preservation:**
- Each chapter's content is preserved separately
- Switching between chapters automatically saves and loads content
- No data loss when navigating between chapters

**Intelligent Chapter Creation:**
- Automatically creates a volume if none exists when adding a chapter
- Smart target detection based on current selection
- Auto-expands parent volume when adding a new chapter
- Auto-selects newly created chapter for immediate editing

**State Management:**
- Editor is disabled when no chapter is selected
- Clear visual feedback about what's being edited
- Real-time title updates in the tree view

### Data Models

#### Volume.cs
```csharp
public class Volume
{
    public string Title { get; set; }
    public ObservableCollection<Chapter> Chapters { get; set; }
}
```

#### Chapter.cs
```csharp
public class Chapter
{
    public string Title { get; set; }
    public string Content { get; set; }
}
```

### Usage Workflow

1. **Start a New Novel**
   - Click "Add Volume" to create your first volume
   - Click "Add Chapter" to create your first chapter
   - Start writing!

2. **Organize Multiple Books/Parts**
   - Create multiple volumes for different books in a series
   - Or use volumes to separate parts of a single novel
   - Each volume can contain as many chapters as needed

3. **Write and Navigate**
   - Click any chapter in the sidebar to load it
   - Edit the title inline at the top
   - Write your content in the main text area
   - All changes are automatically saved to the data model

4. **Manage Structure**
   - Reorganize by adding/deleting volumes and chapters
   - Structure remains visible and accessible at all times
   - No need to save manually (in-memory for MVP)

### Technical Implementation

- **XAML TreeView** with HierarchicalDataTemplate for volumes
- **ObservableCollection** for reactive updates
- **INotifyPropertyChanged** for real-time UI updates
- **Event handlers** for all user interactions
- **Helper methods** for TreeView item manipulation
- **State management** to prevent recursive updates

### Integration with Other Features

The volume and chapter system works alongside:
- **Characters Tab**: Reference character profiles while writing specific chapters
- **Plot Outline Tab**: Follow your plot points as you write each chapter
- **Settings Tab**: Refer to location details while writing scenes

### Future Enhancement Ideas

Currently not implemented (for future versions):
- Drag-and-drop chapter reordering
- Chapter numbering customization
- Word count per chapter
- Chapter notes/summary field
- Export individual chapters
- Chapter templates
- Search across all chapters
- Chapter status tracking (draft, review, final)

