# Inventario de Repuestos para Motos

![CI](https://github.com/RigoMarquez/inventario-repuestos-motos/actions/workflows/ci.yml/badge.svg)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-336791)
![License](https://img.shields.io/badge/license-Proprietary-lightgrey)

Sistema de escritorio para gestionar el inventario, las compras y las ventas de un negocio de repuestos de motocicleta. Nació como una herramienta real para un negocio familiar en Colombia y hoy se usa a diario en mostrador.

El objetivo no es solo "llevar el stock": es que el **costo real de cada repuesto** (incluyendo flete e IVA) y el **dinero de cada venta** cuadren con las facturas.

![Panel principal](docs/screenshots/01-panel.png)

> Capturas de la interfaz. La del catálogo tiene precios y marcas difuminados; la de venta muestra un ejemplo con descuento.

---

## El problema

En una tienda de repuestos de moto conviven tres cosas que suelen descuadrar:

1. **El mismo repuesto tiene un código distinto en cada proveedor.** Cada proveedor nombra la misma pieza de forma diferente.
2. **El costo no es el precio de la factura.** Hay que repartir flete, IVA e impuesto al consumo entre las líneas, y cada proveedor arma la factura distinto.
3. **El stock y el dinero tienen que contar la misma historia.** Si entra mercancía sin movimiento, o se anula una venta sin devolver el stock, los números dejan de ser confiables.

El sistema resuelve eso con un **SKU propio**, una tabla de equivalencias por proveedor, un **costo promedio ponderado**, movimientos de inventario para todo cambio y un recibo térmico para el mostrador.

---

## Funcionalidades

### Inventario
- Catálogo con SKU propio, marca, categoría, stock, stock mínimo, precio de venta y costo promedio.
- Categorías en árbol y compatibilidad con modelos de motocicleta (N:M).
- Alertas de bajo stock.
- Ajustes manuales de inventario con historial: sumar/restar, con costo opcional.
- Todo cambio de stock genera un `InventoryMovement` (entrada, salida, ajuste positivo o negativo).

### Compras
- Registro manual de compras.
- **Importación de facturas PDF con IA** (Gemini): extrae cabecera y líneas, y las lleva a una vista previa editable antes de confirmar.
- Reglas por proveedor para interpretar la factura: si el descuento es real, si el total de línea ya incluye IVA y si el flete viene como línea de producto.
- **Paquetes**: un código de proveedor puede representar una caja, un par o un kit. Se expande a sus componentes con porcentaje de costo y unidades por paquete.
- Costo real por unidad con flete e IVA prorrateados **proporcional al valor de la línea**.
- Costo promedio ponderado con el stock previo.

### Ventas
- Una sola ventana de venta reutilizable.
- Cantidad editable directamente en la tabla.
- Formas de pago: efectivo, transferencia y tarjeta.
- **Descuento por venta**: monto en pesos o porcentaje, sin tocar el precio del catálogo.
- Recibo térmico de 58 mm.
- Anulación de ventas: no se borra nada, se marca como anulada, se devuelve el stock y se conserva el número de factura.

### Auditoría
- Cada venta, compra y ajuste deja rastro en `InventoryMovements`.
- Consultas SQL de verificación para comprobar que `StockActual` coincide con la suma de movimientos.
- Precisión decimal `numeric(18,4)` y fechas en UTC.

---

## Stack

| Capa | Tecnología |
|---|---|
| Lenguaje | C# 12 / .NET 8 |
| Interfaz | WPF + MVVM (`INotifyPropertyChanged`) |
| Persistencia | EF Core 8 + Npgsql |
| Base de datos | PostgreSQL 17 |
| IA | Gemini API (lectura de PDFs) |
| Pruebas | xUnit + EF Core InMemory |
| CI | GitHub Actions (`windows-latest`) |

---

## Arquitectura

```mermaid
flowchart LR
    V[Views WPF] --> VM[ViewModels]
    VM --> S[Services]
    S --> DB[(AppDbContext / EF Core)]
    DB --> PG[(PostgreSQL 17)]
    S --> AI[Gemini API]
    PDF[Factura PDF] --> AI
    AI --> S
```

| Carpeta | Responsabilidad |
|---|---|
| `Models/` | Entidades del dominio y enums. |
| `Data/` | `AppDbContext`, configuración de EF, índices y precisión decimal. |
| `Services/` | Reglas de negocio: productos, compras, ventas, inventario, proveedores. |
| `ViewModels/` | Estado y comandos de cada pantalla. |
| `Views/` | XAML y code-behind. |
| `Import/` | Importador de facturas: preview, resolución de referencias, paquetes y creación rápida de productos. |
| `DTOs/` | Objetos planos para pantallas. |
| `Migrations/` | Migraciones de EF Core. |
| `InventarioRepuestos.Tests/` | Pruebas unitarias con xUnit. |

### Modelo de datos

```mermaid
erDiagram
    CATEGORY ||--o{ CATEGORY : "subcategorías"
    CATEGORY ||--o{ PRODUCT : contiene

    PRODUCT ||--o{ PRODUCT_COMPATIBILITY : compatible
    MOTORCYCLE_MODEL ||--o{ PRODUCT_COMPATIBILITY : modelo

    SUPPLIER ||--o{ SUPPLIER_PRODUCT_REFERENCE : tiene
    PRODUCT ||--o{ SUPPLIER_PRODUCT_REFERENCE : referencia
    SUPPLIER_PRODUCT_REFERENCE ||--o{ SUPPLIER_PRODUCT_REFERENCE_COMPONENT : compone
    PRODUCT ||--o{ SUPPLIER_PRODUCT_REFERENCE_COMPONENT : componente

    SUPPLIER ||--o{ PURCHASE_ORDER : emite
    PURCHASE_ORDER ||--|{ PURCHASE_ORDER_ITEM : contiene
    PRODUCT ||--o{ PURCHASE_ORDER_ITEM : comprado

    SALE ||--|{ SALE_ITEM : contiene
    PRODUCT ||--o{ SALE_ITEM : vendido

    PRODUCT ||--o{ INVENTORY_MOVEMENT : historial
    PURCHASE_ORDER ||--o{ INVENTORY_MOVEMENT : genera
    SALE ||--o{ INVENTORY_MOVEMENT : genera

    PRODUCT {
        int Id
        string Sku
        string Nombre
        string Marca
        decimal StockActual
        decimal StockMinimo
        decimal PrecioVenta
        decimal CostoPromedio
        bool Activo
    }

    SUPPLIER_PRODUCT_REFERENCE {
        int Id
        int SupplierId
        int ProductId "nullable"
        string ReferenciaProveedor
    }

    SUPPLIER_PRODUCT_REFERENCE_COMPONENT {
        int Id
        int SupplierProductReferenceId
        int ProductId
        decimal UnidadesPorPaquete
        decimal PorcentajeCosto
    }

    PURCHASE_ORDER {
        int Id
        int SupplierId
        string NumeroFactura
        decimal Flete
        decimal Impuesto
        decimal ImpuestoConsumo
        decimal RetencionFuente
        decimal Estado
    }

    PURCHASE_ORDER_ITEM {
        int Id
        int ProductId
        decimal Cantidad
        decimal TotalFactura
        decimal CostoUnitarioFinal
    }

    SALE {
        int Id
        string NumeroFactura
        decimal Subtotal
        decimal Descuento
        decimal Total
        bool EstaAnulada
    }

    SALE_ITEM {
        int Id
        int ProductId
        decimal Cantidad
        decimal PrecioUnitario
    }

    INVENTORY_MOVEMENT {
        int Id
        int ProductId
        int Tipo
        decimal Cantidad
        string Origen
        int SaleId "nullable"
        int PurchaseOrderId "nullable"
    }
```

---

## Cómo se calcula el costo real

### 1. Prorrateo de flete e IVA

Cada línea de la factura tiene un `TotalFactura` (lo que el proveedor cobró por esa línea). El flete, el IVA y el impuesto al consumo se reparten **proporcional al valor de cada línea**, no por unidad:

```text
CostoUnitarioFinal = (TotalFactura / Cantidad) * factor

factor = 1 + (Flete + OtrosGastos + [IVA + ImpConsumo si la línea no los incluye])
             / Σ(TotalFactura de todas las líneas)
```

**Ejemplo:** dos líneas de $100.000, flete $10.000 e IVA $19.000 (el proveedor no incluye IVA en la línea):

```text
factor = 1 + (10.000 + 19.000) / 200.000 = 1,145

Línea A: 1 unidad  ->  (100.000 / 1) * 1,145 = 114.500
Línea B: 2 unidades ->  (100.000 / 2) * 1,145 =  57.250

Σ(CostoUnitarioFinal * Cantidad) = 114.500 + 114.500 = 229.000
(= 200.000 de mercancía + 29.000 de flete e IVA)
```

Si el proveedor ya incluye el IVA en el total de la línea, ese IVA **no se vuelve a repartir** (`factor` no lo suma). Si no hay flete ni impuestos, `factor = 1`.

### 2. Costo promedio ponderado

Al comprar, el costo del producto se mezcla con el stock que ya había:

```text
CostoPromedio = (StockViejo * CostoPromedioViejo + CantidadNueva * CostoNuevo)
                / (StockViejo + CantidadNueva)
```

Un ajuste manual **sin costo** solo sube el stock y no toca el promedio. Un ajuste **con costo** recalcula el promedio. Restar unidades nunca cambia el promedio. Vender tampoco.

### 3. Paquetes

Un código de proveedor puede ser una caja de 10 bujías, un par de direccionales o un kit de dos piezas. La referencia se expande en componentes:

```text
Cantidad     = CantidadFactura * UnidadesPorPaquete
TotalFactura = TotalLinea * PorcentajeCosto / 100
```

El residuo de redondeo se asigna al último componente para que la suma quede exacta. Si una referencia vieja no tiene componentes, se usa un componente sintético (1 unidad, 100%) para no romper el comportamiento anterior.

### 4. Descuentos en la venta

```text
Subtotal = Σ(Cantidad * PrecioUnitario)
Total    = Subtotal - Descuento
```

El descuento puede ingresarse como **monto en pesos** o como **porcentaje**. Se guarda el monto exacto en `Sale.Descuento`; el recibo muestra únicamente el porcentaje. El precio del producto en el catálogo **no se modifica**.

---

## Importador de facturas con IA

```mermaid
sequenceDiagram
    actor U as Usuario
    participant V as ImportPreviewView
    participant AI as Gemini API
    participant S as SupplierService
    participant DB as PostgreSQL

    U->>V: Selecciona el PDF de la factura
    V->>AI: PDF + prompt con el JSON esperado
    AI-->>V: Cabecera, líneas y modelos sugeridos
    V->>S: Busca la referencia del proveedor
    S-->>V: Producto o componentes del paquete
    V->>U: Vista previa editable
    U->>V: Confirma
    V->>DB: Compra + ítems + stock + movimientos
```

Puntos importantes:

- La IA **no confirma nada sola**: siempre se revisa la vista previa y se puede cancelar.
- La IA no sabe de paquetes; la expansión se hace después, con las referencias del proveedor.
- Si una línea apunta a un producto inactivo, se avisa en naranja y se pregunta antes de confirmar.
- Si un código no se reconoce, se puede buscar un producto manualmente o crearlo en el momento.
- El importador nunca re-importa una factura ya cargada: la vista previa es solo eso, una vista previa.

---

## Cómo ejecutarlo

### Requisitos

- Windows 10/11 (WPF no corre en Linux/macOS).
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
- PostgreSQL 17.
- Visual Studio 2022 (opcional, para las migraciones y para editar).
- Una API key de Gemini (solo si vas a usar la importación de facturas).

### Pasos

1. Clona el repositorio y entra a la carpeta:

```bash
git clone https://github.com/RigoMarquez/inventario-repuestos-motos.git
cd inventario-repuestos-motos
```

2. Crea la base de datos en PostgreSQL:

```sql
CREATE DATABASE inventario_repuestos;
```

3. Copia el archivo de ejemplo y completa tus datos:

```bash
copy appsettings.example.json appsettings.json
```

`appsettings.json` está en `.gitignore`: no se sube al repositorio. El encabezado del recibo (nombre, dirección y teléfono) se toma de la sección `Negocio`, así que los datos reales quedan solo en tu archivo local.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=inventario_repuestos;Username=postgres;Password=TU_CLAVE"
  },
  "GeminiApiKey": "TU_API_KEY_DE_GEMINI",
  "Negocio": {
    "Nombre": "MI NEGOCIO",
    "Direccion": "Dirección de ejemplo",
    "Telefono": "000 000 0000"
  }
}
```

4. Aplica las migraciones:

```bash
dotnet tool install --global dotnet-ef --version 8.*
dotnet ef database update --project InventarioRepuestos.csproj
```

También se puede hacer desde Visual Studio, en la Consola del Administrador de paquetes:

```powershell
Update-Database
```

5. Ejecuta la aplicación:

```bash
dotnet run --project InventarioRepuestos.csproj
```

6. (Opcional) Corre las pruebas:

```bash
dotnet test
```

---

## Pruebas

El proyecto incluye una suite de pruebas con **xUnit** y **EF Core InMemory**:

```bash
dotnet test
```

Cobertura actual:

- **Descuentos**: total neto, venta sin descuento, descuento negativo, descuento igual o mayor al subtotal, stock insuficiente sin dejar productos descontados a medias.
- **Costo promedio**: ajuste positivo sin costo, ajuste con costo, ajuste negativo, ajuste mayor al stock.
- **Prorrateo**: flete e IVA por valor, proveedor con IVA incluido, línea en cero.
- **Inventario**: movimiento generado por cada ajuste y por cada venta.

Resultado esperado:

```text
Correctas! - Con error: 0, Superado: 13, Omitido: 0, Total: 13
```

Las pruebas usan **EF Core InMemory**, que no soporta transacciones. La transacción y el rollback se validan contra PostgreSQL; la suite cubre la lógica de negocio (descuentos, costos, prorrateo y stock).

El workflow de GitHub Actions compila la solución y corre las pruebas en `windows-latest`.

---

## Capturas

| Catálogo | Registrar venta |
|---|---|
| ![Catálogo](docs/screenshots/02-catalogo.png) | ![Registrar venta](docs/screenshots/03-registrar-venta.png) |

### Ejemplo de recibo

```text
        MI NEGOCIO
   Dirección de ejemplo
     Tel: 000 000 0000
--------------------------------
Factura N°: V-000028
Fecha: 26/10/2026 03:07
Atendido por: Demo
Forma de pago: Efectivo
--------------------------------
Código  Producto          Cant.   Total
IMCMO3  CILINDRO MOTOR       x1  $120.000
--------------------------------
Subtotal:                        $120.000
Descuento:                          4,17%
TOTAL:                           $115.000
Total artículos: 1
Recibido:                        $120.000
Cambio:                            $5.000
        ¡Gracias por su compra!
```

---

## Decisiones de diseño

- **Costo por valor, no por unidad.** Repartir el IVA por igual entre unidades castiga los repuestos baratos (un tornillo de $740 terminaba costando ~$3.164). El reparto proporcional al valor de la línea refleja mejor lo que se pagó.
- **Anular, no borrar.** Una venta anulada conserva su número de factura y su historial; el stock se devuelve con un movimiento de ajuste positivo. Borrar rompe la trazabilidad del dinero.
- **Una sola ventana de venta.** Evita ventas paralelas y estados inconsistentes. Si se abre desde el catálogo, el producto se acumula en la venta en curso.
- **Paquetes con porcentaje por componente.** Permite que una caja de 10 bujías o un par de direccionales tenga un solo código de proveedor, sin inventar productos duplicados.
- **Fechas en UTC, visualización en hora local.** PostgreSQL usa `timestamptz`; la interfaz y el recibo convierten a `America/Bogota`.
- **Decimales `numeric(18,4)`.** El dinero y las cantidades no se manejan con `double`.
- **Transacción explícita al registrar una venta.** La venta se guarda en dos pasos (para obtener el Id y armar el número de factura); la transacción evita que quede a medias si el segundo paso falla.
- **La IA es una asistente, no la fuente de verdad.** Todo pasa por una vista previa y por las reglas del proveedor antes de tocar stock o costos.

### Simplificaciones conscientes

- El `AppDbContext` se comparte como instancia estática (`App.DbContext`). Para una aplicación más grande convendría un contenedor de inyección de dependencias y contextos por unidad de trabajo.
- No hay autenticación de usuarios: el campo "Usuario" es informativo, para saber quién atendió la venta.
- La aplicación es de un solo puesto; la sincronización entre varios PCs queda en el roadmap.

---

## Roadmap

- Tarjetas del Dashboard: ventas del día, total vendido, compras recientes y gráfico de ventas.
- Entidad **Cliente** con descuento habitual.
- Varios puestos de trabajo con una base de datos central.
- Copia de seguridad externa automática (USB/Drive).
- Instalador y actualizaciones.

---

## Licencia

© 2026 Rigoberto Márquez Fernández. Todos los derechos reservados.

Código publicado solo como portafolio.
