---
name: crud-complet
description: Recepta pas a pas, amb plantilles de codi, per afegir una entitat nova amb el seu CRUD complet a EapRecull (entitat, configuració EF, DTOs, projecció, interfícies, serveis, registre DI, ViewModels i vistes). Fes-la servir quan calgui crear una entitat o un joc d'operacions Set/Create/Update/ActivaDesactiva nou.
---

# Guia per crear un CRUD complet

Ordre: Entitat → Configuració → DbContext + migració → DTO.i → DTO.o → Projecció →
Interfícies → Serveis → DI → ViewModels → Vistes.

Les regles que no depenen de la recepta —la migració, els serveis transversals, els ports
cap a l'exterior, la validació al formulari— són a `agents.md` i valen sempre.

### Pas 1: Crear l'Entitat

**Ubicació:** `DataModels/Models/{Entitat}.cs`

```csharp
using CommonInterfaces;

namespace DataModels.Models
{
    public class NovaEntitat : IIdEtiquetaDescripcio, IActivable, IModel
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string Codi { get; set; } = string.Empty;
        
        // IActiu
        public bool EsActiu { get; set; }
        public void SetActiu() => EsActiu = true;
        public void SetInactiu() => EsActiu = false;

        // IEtiquetaDescripcio
        public string Etiqueta => Nom;
        public string Descripcio => Codi;

        // Relacions (si escau)
        public List<AltraEntitat> Relacions { get; set; } = new();
    }
}
```

### Pas 2: Configurar l'Entitat (si té relacions)

**Ubicació:** `DataModels.Configuration/Configurations/{Entitat}.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DM = DataModels.Models;

namespace DataModels.Configuration.Configurations
{
    public class NovaEntitat : IEntityTypeConfiguration<DM.NovaEntitat>
    {
        public void Configure(EntityTypeBuilder<DM.NovaEntitat> builder)
        {
            builder.HasOne(m => m.Relacio!)
                   .WithMany(r => r.NovaEntitats);
        }
    }
}
```

### Pas 3: Registrar al DbContext i generar la migració

**Ubicació:** `DataLayer/AppDbContext.cs`

```csharp
public virtual DbSet<NovaEntitat> NovesEntitats => Set<NovaEntitat>();
```

**I tot seguit, la migració**: no és opcional i res no t'avisarà si te la saltes. El
procediment i les dues regles que no s'han de trencar són a `agents.md` §2.

### Pas 4: Crear els DTOs d'Entrada

**Ubicació:** `DTO.i/DTOs/`

```csharp
// NovaEntitatCreateParms.cs
namespace DTO.i.DTOs
{
    public class NovaEntitatCreateParms : IDtoi
    {
        public NovaEntitatCreateParms(string codi, string nom, bool esActiu)
        {
            Codi = codi;
            Nom = nom;
            EsActiu = esActiu;
        }
        public string Codi { get; }
        public string Nom { get; }
        public bool EsActiu { get; }
    }
}

// NovaEntitatUpdateParms.cs
namespace DTO.i.DTOs
{
    public class NovaEntitatUpdateParms : IDtoi, IId
    {
        public NovaEntitatUpdateParms(int id, string codi, string nom, bool esActiu)
        {
            Id = id;
            Codi = codi;
            Nom = nom;
            EsActiu = esActiu;
        }
        public int Id { get; }
        public string Codi { get; }
        public string Nom { get; }
        public bool EsActiu { get; }
    }
}
```

### Pas 5: Crear el DTO de Sortida

**Ubicació:** `DTO.o/DTOs/NovaEntitat.cs`

```csharp
using CommonInterfaces;
using DTO.o.Interfaces;

namespace DTO.o.DTOs
{
    public class NovaEntitat : IIdEtiquetaDescripcio, IActiu, IDTOo
    {
        public NovaEntitat(int id, string codi, string nom, bool esActiu, string etiqueta, string descripcio)
        {
            Id = id;
            Codi = codi;
            Nom = nom;
            EsActiu = esActiu;
            Etiqueta = etiqueta;
            Descripcio = descripcio;
        }

        public int Id { get; }
        public string Codi { get; }
        public string Nom { get; }
        public bool EsActiu { get; }
        public string Etiqueta { get; }
        public string Descripcio { get; }
    }
}
```

### Pas 6: Crear la Projecció

**Ubicació:** `DTO.Projections/NovaEntitat.cs`

```csharp
using System;
using System.Linq.Expressions;
using Dtoo = DTO.o.DTOs;
using Models = DataModels.Models;

namespace DTO.Projections
{
    public static class NovaEntitat
    {
        public static Expression<Func<Models.NovaEntitat, Dtoo.NovaEntitat>> ToDto
            =>
            model
            =>
            new(
                model.Id, 
                model.Codi, 
                model.Nom, 
                model.EsActiu, 
                model.Etiqueta, 
                model.Descripcio
            );
    }
}
```

### Pas 7: Crear les Interfícies del Servei

**Ubicació:** `BusinessLayer.Abstract/Services/`

```csharp
// INovaEntitatSet.cs
using BusinessLayer.Abstract.Generic;
using Parms = DTO.i.DTOs;
using Dtoo = DTO.o.DTOs;

namespace BusinessLayer.Abstract.Services
{
    public interface INovaEntitatSet : ISet<Parms.EsActiuParms, Dtoo.NovaEntitat>
    {
    }
}

// INovaEntitatCreate.cs
namespace BusinessLayer.Abstract.Services
{
    public interface INovaEntitatCreate : ICreate<Dtoo.NovaEntitat, Parms.NovaEntitatCreateParms>
    {
    }
}

// INovaEntitatUpdate.cs
namespace BusinessLayer.Abstract.Services
{
    public interface INovaEntitatUpdate : IUpdate<Dtoo.NovaEntitat, Parms.NovaEntitatUpdateParms>
    {
    }
}

// INovaEntitatActivaDesactiva.cs
namespace BusinessLayer.Abstract.Services
{
    public interface INovaEntitatActivaDesactiva : IActivaDesactiva<Dtoo.NovaEntitat>
    {
    }
}
```

### Pas 8: Implementar els Serveis

**Ubicació:** `BusinessLayer/Services/`

```csharp
// NovaEntitatSet.cs
using BusinessLayer.Abstract.Services;
using BusinessLayer.Common;
using Parms = DTO.i.DTOs;
using Dtoo = DTO.o.DTOs;
using Project = DTO.Projections;
using Models = DataModels.Models;
using Microsoft.EntityFrameworkCore;
using DataLayer;
using System.Linq;
using System.Linq.Expressions;
using System;

namespace BusinessLayer.Services
{
    public class NovaEntitatSet :
        BLSet<Models.NovaEntitat, Parms.EsActiuParms, Dtoo.NovaEntitat>,
        INovaEntitatSet
    {
        public NovaEntitatSet(IDbContextFactory<AppDbContext> appDbContextFactory) 
            : base(appDbContextFactory) { }

        protected override IQueryable<Models.NovaEntitat> GetModels(Parms.EsActiuParms request)
            =>
            GetAllModels()
            .Where(i => !request.EsActiu.HasValue || i.EsActiu == request.EsActiu)
            .OrderBy(c => c.Nom);

        protected override Expression<Func<Models.NovaEntitat, Dtoo.NovaEntitat>> ToDto
            => Project.NovaEntitat.ToDto;
    }
}

// NovaEntitatCreate.cs
namespace BusinessLayer.Services
{
    public class NovaEntitatCreate :
        BLCreate<Models.NovaEntitat, Parms.NovaEntitatCreateParms, Dtoo.NovaEntitat>,
        INovaEntitatCreate
    {
        public NovaEntitatCreate(IDbContextFactory<AppDbContext> appDbContextFactory) 
            : base(appDbContextFactory) { }

        protected override Task PreInitialize(NovaEntitatCreateParms parm)
            =>
            new RuleChecker<NovaEntitatCreateParms>(parm)
            .AddCheck(p => string.IsNullOrEmpty(p.Nom), "No es pot deixar el Nom en blanc")
            .AddCheck(RuleEstaRepetit, "Ja existeix una entitat amb aquest nom")
            .Check();

        protected virtual Task<bool> RuleEstaRepetit(NovaEntitatCreateParms parm)
            => GetCollection().AnyAsync(x => x.Nom == parm.Nom);

        protected override Task<Models.NovaEntitat> InitializeModel(NovaEntitatCreateParms parm)
            =>
            Task.FromResult(new Models.NovaEntitat()
            {
                Codi = parm.Codi,
                Nom = parm.Nom,
                EsActiu = parm.EsActiu,
            });

        protected override Task PostAdd(Models.NovaEntitat model, NovaEntitatCreateParms parm)
            => Task.CompletedTask;

        protected override Expression<Func<Models.NovaEntitat, Dtoo.NovaEntitat>> ToDto
            => Project.NovaEntitat.ToDto;
    }
}

// NovaEntitatUpdate.cs
namespace BusinessLayer.Services
{
    public class NovaEntitatUpdate :
        BLUpdate<Models.NovaEntitat, Parms.NovaEntitatUpdateParms, Dtoo.NovaEntitat>,
        INovaEntitatUpdate
    {
        public NovaEntitatUpdate(IDbContextFactory<AppDbContext> appDbContextFactory) 
            : base(appDbContextFactory) { }

        protected override Task PreUpdate(Models.NovaEntitat model, NovaEntitatUpdateParms parm)
            =>
            new RuleChecker<Models.NovaEntitat, NovaEntitatUpdateParms>(model, parm)
            .AddCheck((m, p) => string.IsNullOrEmpty(p.Nom), "No es pot deixar el Nom en blanc")
            .Check();

        protected override Task UpdateModel(Models.NovaEntitat model, NovaEntitatUpdateParms parm)
        {
            model.Codi = parm.Codi;
            model.Nom = parm.Nom;
            model.EsActiu = parm.EsActiu;
            return Task.CompletedTask;
        }

        protected override Task PostUpdate(Models.NovaEntitat model, NovaEntitatUpdateParms parm)
            => Task.CompletedTask;

        protected override void ResetReferences(Models.NovaEntitat model) { }

        protected override Expression<Func<Models.NovaEntitat, Dtoo.NovaEntitat>> ToDto
            => Project.NovaEntitat.ToDto;
    }
}

// NovaEntitatActivaDesactiva.cs
namespace BusinessLayer.Services
{
    public class NovaEntitatActivaDesactiva :
        BLActivaDesactiva<Models.NovaEntitat, Dtoo.NovaEntitat>,
        INovaEntitatActivaDesactiva
    {
        public NovaEntitatActivaDesactiva(IDbContextFactory<AppDbContext> appDbContextFactory) 
            : base(appDbContextFactory) { }

        protected override Task Pre(Models.NovaEntitat model) => Task.CompletedTask;
        protected override Task Post(Models.NovaEntitat model) => Task.CompletedTask;

        protected override Expression<Func<Models.NovaEntitat, Dtoo.NovaEntitat>> ToDto
            => Project.NovaEntitat.ToDto;
    }
}
```

### Pas 9: Registrar al Contenidor DI

**Ubicació:** `BusinessLayer/DI/Injection.cs`

```csharp
// Afegir dins BusinessLayerConfigureServices:
services.AddTransient<INovaEntitatSet, NovaEntitatSet>();
services.AddTransient<INovaEntitatCreate, NovaEntitatCreate>();
services.AddTransient<INovaEntitatUpdate, NovaEntitatUpdate>();
services.AddTransient<INovaEntitatActivaDesactiva, NovaEntitatActivaDesactiva>();
```

### Pas 10: Crear els ViewModels i Vistes (Opcional)

Seguir el patró existent:
- `NovaEntitatSetViewModel.cs` - Amb `ObservableCollectionExtended<NovaEntitatRowViewModel>`
- `NovaEntitatCreateViewModel.cs` - Amb propietats reactives i `SubmitCommand`
- `NovaEntitatUpdateViewModel.cs` - Similar a Create però carrega dades existents
- `NovaEntitatRowViewModel.cs` - Wrapper del DTO per mostrar a la llista

Vistes AXAML corresponents a `UI.ER.AvaloniaUI/Pages/`.
