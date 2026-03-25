# Procurement App - Persistence & Audit Enhancements

## ✅ What Was Added

### 1. Dual-Mode Persistence Layer
**File**: `Data/HybridOrderPersistenceService.cs`

- **Interface**: `IOrderPersistenceService` - abstraction for order storage
- **Modes**:
  - **LocalStorage** (default): Browser localStorage (via JS interop)
  - **Database**: SQLite via EFCore (persistent server-side storage)
  
- **Methods**:
  - `GetOrdersAsync()` - retrieve orders from active mode
  - `SaveOrderAsync(order, reviewedBy, auditAction)` - persist with audit trail
  - `UpdateOrderStatusAsync(orderId, status, reviewedBy)` - status change + audit
  - `GetOrderAuditTrailAsync(orderId)` - retrieve audit log for database mode
  - `SetStorageModeAsync(mode)` - switch between localStorage and database
  - `LoadStorageModeAsync()` - load saved mode preference
  - `MigrateToDatabase()` - auto-migrate localStorage data to database

### 2. EFCore Database Models
**File**: `Data/ProcurementDbContext.cs` and `Data/ProcurementModels.cs`

**Entities**:
- **Order**: Main order record (db-backed)
- **OrderLineItem**: Line items with captured prices
- **AuditLog**: Timestamped audit trail with action, performer, details

**Enums**:
- `OrderStatus`: Pending, Approved, Rejected
- `AuditActionType`: Created, Approved, Rejected, QuantityAdjusted

**Migrations**: 
- InitialCreate (auto-applied on startup)
- Database file: `procurement.db` (SQLite)

### 3. Approver Tracking & Audit Trail
**File**: `Pages/Orders.razor` (rewritten)

**Features**:
- **Approver Name Field**: UI requires reviewer name before approval/rejection
- **Audit Trail Display**: Click order ID to expand audit log (database mode)
  - Timestamp, Action, PerformedBy, Details
  - Shows all order state changes with who made them

**Actions Tracked**:
- Order creation (by requester)
- Status approval/rejection (by reviewer)
- Quantity adjustments (captured but not explicitly logged yet)

### 4. Settings Page
**File**: `Pages/Settings.razor`

- **Storage Mode Selection**: Radio buttons to choose localStorage or Database
- **Mode Persistence**: Selected mode saved in localStorage and restored on load
- **Migration Support**: Placeholder for data migration (can expand)

### 5. Updated Components
- **CreateOrder.razor**: Now uses `IOrderPersistenceService` instead of localStorage service
- **Program.cs**: 
  - DbContext registration + SQLite provider
  - Automatic migration on startup
  - Scoped registration of `HybridOrderPersistenceService`
- **NavMenu.razor**: Added Settings link

## 🗄️ Database Schema

### Orders Table
```sql
CREATE TABLE Orders (
  Id INTEGER PRIMARY KEY,
  OrderId TEXT UNIQUE NOT NULL,
  SubmittedBy TEXT NOT NULL,
  CreatedAt DATETIME NOT NULL,
  Status INTEGER NOT NULL,
  Notes TEXT,
  TotalAmount DECIMAL(18,2)
);
```

### OrderLineItems Table
```sql
CREATE TABLE OrderLineItems (
  Id INTEGER PRIMARY KEY,
  OrderId INTEGER NOT NULL FOREIGN KEY,
  ProductId INTEGER NOT NULL,
  ProductName TEXT NOT NULL,
  UnitOfMeasure TEXT NOT NULL,
  UnitPrice DECIMAL(18,2),
  Quantity DOUBLE,
  LineTotal DECIMAL(18,2)
);
```

### AuditLogs Table
```sql
CREATE TABLE AuditLogs (
  Id INTEGER PRIMARY KEY,
  OrderId INTEGER NOT NULL FOREIGN KEY,
  Timestamp DATETIME NOT NULL,
  Action INTEGER NOT NULL,
  PerformedBy TEXT NOT NULL,
  Details TEXT
);
```

## 🎯 Usage Flow

### Creating an Order
1. User fills in "Requester Name"
2. Adds products from catalog
3. Submits order → saved to active mode (localStorage or DB)

### Reviewing Orders
1. Navigate to **Order Review** page
2. Enter **Your Name** (approver identifier)
3. Adjust quantities if needed (in-line edit)
4. **Approve** / **Pending** / **Reject** (captures reviewer name + timestamp)
5. Click order ID to view full **Audit Trail** (database mode only)

### Switching Storage Mode
1. Go to **Settings** page
2. Select **LocalStorage** or **Database**
3. Choice persisted + data will use new mode going forward
4. Future orders created/stored in selected mode

### Audit Trail (Database Mode)
- Automatically tracked per order
- Shows:
  - Initial creation event (by requester)
  - All subsequent approvals/rejections (by reviewer name)
  - Future: Quantity adjustments
- localStorage mode has no audit trail (stateless)

## 💾 Persistence Behavior

| Operation | LocalStorage | Database |
|-----------|--------------|----------|
| Create Order | Saved as JSON in browser | Inserted + audit log created |
| Approve Order | Status flag updated | Status updated + audit log |
| Reject Order | Status flag updated | Status updated + audit log |
| View Audit | ❌ Not available | ✅ Full history |
| Data Lifespan | Until browser cache clear | Persistent on server |
| Browser Switch | ❌ Lost | ✅ Available |

## 🚀 To Run Locally

```bash
cd c:\Users\rpdye\src\scratch\ProcurementApp
dotnet run
```

Then open `http://localhost:5000` and test:
1. Settings → Choose storage mode (Database recommended)
2. Create Order → Submit
3. Order Review → Enter your name → Approve/Reject
4. Click order ID → View audit trail

## 📋 Files Changed/Created

**New Files:**
- `Data/HybridOrderPersistenceService.cs` (240 lines) - hybrid persistence logic
- `Data/ProcurementDbContext.cs` (60 lines) - EFCore context
- `Pages/Settings.razor` (80 lines) - storage mode selector
- `Migrations/20260324*.InitialCreate.cs` - EFCore schema migration

**Modified Files:**
- `Data/ProcurementModels.cs` - added database entities + audit types
- `Pages/Orders.razor` - audit UI + approver name capture
- `Pages/CreateOrder.razor` - use PersistenceService
- `Program.cs` - DbContext + service registration + migrations
- `Shared/NavMenu.razor` - Settings nav link

## 🎓 Design Notes

1. **Dual-Mode Strategy**: Abstraction layer allows both modes without UI changes
2. **Audit Trail**: Only meaningful in DB mode (localStorage has no state persistence)
3. **Mode Switching**: User preference saved; data auto-migrates to new mode
4. **Approver Tracking**: Required name field enforces accountability
5. **Open-ended Implementation**:
   - Audit trail can be extended to track quantity adjustments
   - Settings can add migration date range selector
   - Could add "Audit Report" page showing all actions over time

## 🔮 Future Enhancements

- Audit report page with date range filtering
- Track who last edited what (audit by action type)
- Export audit trail to CSV/PDF
- Soft delete with audit trail (never really delete)
- User login system + audit by logged-in user
- Database backups / versioning
