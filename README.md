# SDM InfraOps

📋 **About**  
**Skyline.DataMiner.SDM.InfraOps** is the umbrella name for this Standard Data Model (SDM) repository, which provides a strongly‑typed, high‑performance API for managing your infrastructure within the DataMiner ecosystem.  
It is delivered as a consumer-facing composition package and separate domain packages:

- **Asset Management** — Assets, Ports, Classes, Types, Holders, Locations  
- **Facility Management** — Facility metadata, geospatial attributes, hierarchical facility structures  
- **Plan & Build** — Jobs and planning data
- **InfraOps Properties** — Property definitions and values

---

## 🚀 Key Features

### Strongly‑Typed Infrastructure Modeling
- 🔧 Rich models for Assets, Device Types, Data Ports, Power Ports, Locations, and more  
- 🧩 Clear domain boundaries for Asset & Facility management  
- 🏷️ Reference‑safe relationships between SDM entities   

### Multi‑Context Integration
- 🤖 Automation helpers  
  - engine.GetAssetManagementApiHelper()  
  - engine.GetFacilityManagementApiHelper()
- 🔌 Protocol helpers  
  - protocol.GetAssetManagementApiHelper()  
  - protocol.GetFacilityManagementApiHelper()
- 🧠 GQI helpers  
  - args.DMS.GetAssetManagementApiHelper()  
  - args.DMS.GetFacilityManagementApiHelper()

### Developer Experience
- 🧪 Extensive unit test suite (CRUD, Filters, Paging, Bulk)  
- 🧱 Eight NuGets separating common logic from host‑specific entry points  
- 🔧 Customizable repositories via Extensions and Middleware partial classes  

## 📦 NuGet Packages

### Complete InfraOps composition
- Skyline.DataMiner.SDM.InfraOps.Common

### Asset Management
- Skyline.DataMiner.SDM.AssetManagement.Common  
- Skyline.DataMiner.SDM.AssetManagement.Automation  
- Skyline.DataMiner.SDM.AssetManagement.Protocol  
- Skyline.DataMiner.SDM.AssetManagement.GQI  

### Facility Management
- Skyline.DataMiner.SDM.FacilityManagement.Common  
- Skyline.DataMiner.SDM.FacilityManagement.Automation  
- Skyline.DataMiner.SDM.FacilityManagement.Protocol  
- Skyline.DataMiner.SDM.FacilityManagement.GQI  

### Network Discovery
- Skyline.DataMiner.SDM.NetworkDiscovery.Common  
- Skyline.DataMiner.SDM.NetworkDiscovery.GQI  

The repository also contains Plan & Build, InfraOps Properties, and lower-level Core packages. Install `Skyline.DataMiner.SDM.InfraOps.Common` when a consumer needs a single composition containing all domain helpers or cross-domain workflows such as complete Asset deletion.

See [ADR 0001: InfraOps package boundaries and composition](docs/adr/0001-infraops-package-boundaries-and-composition.md) for package ownership, dependency direction, cross-domain seams, and deletion recovery decisions.


## 🧬 Model Schema

### Asset Models

Asset, DeviceType, DataPort, PowerPort schemas...

## 🔧 Core Usage

### ▶️ Create
```csharp
var api = engine.GetAssetManagementApiHelper();
var asset = new Asset { AssetName = "Core Switch A1" };
var created = api.Assets.Create(asset);
```

### 🔄 CreateOrUpdate
```csharp
api.Assets.CreateOrUpdate(asset);
api.Assets.CreateOrUpdate(new[] { assetA, assetB });
```

### 📄 ReadPaged
```csharp
var results = api.Assets.ReadPaged(filter, 100);
```

### ❌ Delete
```csharp
var infraOps = InfraOpsApiComposition.Create(connection);
infraOps.AssetManagement.Assets.Delete(assetToDelete);
```

### 📝 Best Practices
Use bulk operations, typed exposers, paged reads, GUIDs, helper caching, etc.

## 🤝 Contributing
We welcome contributions from the community!
1. Open an Issue
2. Fork the Repository
3. Follow Coding Guidelines
4. Submit a Pull Request


## About DataMiner
https://aka.dataminer.services/about-dataminer

## About Skyline Communications
https://aka.dataminer.services/about-skyline
