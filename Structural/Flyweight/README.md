# Flyweight Pattern

> A C# / .NET example of putting thousands of parcels on a delivery map without loading thousands of icons: markers that look the same share one immutable style, and each marker keeps only what is unique to it.

## 1. Intent

Use **sharing** to support large numbers of similar objects efficiently.

The idea is to split an object's data in two:

| Kind of state | Question to ask | In this project |
|---|---|---|
| **Intrinsic** (shared) | Is it the same for many objects? | Status, speed, color, icon |
| **Extrinsic** (unique) | Is it different for each object? | Parcel id, latitude, longitude |

> **Note:** Here the flyweight is `MarkerStyle`, the flyweight factory is `MarkerStyleFactory`, and the object that uses a shared style (the *context*) is `ParcelMarker`. Icons are **simulated**: the loader returns 4 KB of empty bytes instead of reading an image file.

## 2. Problem

A shop shows every parcel as a pin on a map. The first version stores everything in the pin:

```csharp
public class ParcelMarker
{
    public string ParcelId { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Color { get; set; }
    public byte[] Icon { get; set; }        // 4 KB, loaded again for every pin
}
```

It works with 50 parcels. With 10,000 it does not scale:

- **The same icon is in memory thousands of times.** 10,000 pins x 4 KB is about 40 MB, although there are only a few different icons.
- **The same icon is loaded thousands of times**, which makes the map slow to open.
- **The unique data is tiny.** An id and two numbers are a small fraction of each pin. Almost all the memory is copies.

| Change request | Without a flyweight |
|---|---|
| Show 100,000 parcels | About 400 MB of icons, nearly all of them copies |
| Use sharper icons (64 x 64) | Four times the memory, for every pin |
| Open a second map | Every icon is loaded and stored again |

## 3. Real-World Scenario

An online store has a delivery map for its support team. Each pin shows where a parcel is. Its **color** depends on the status (pending, in transit, out for delivery, delivered, delayed) and its **icon** on the status and the delivery speed (standard or express).

That is 5 statuses x 2 speeds = **at most 10 different looks**, however many parcels there are. When a parcel is delivered, its pin must change, and no other pin may change with it.

## 4. Implementation

**The flyweight.** Only shared data, and no way to change it:

```csharp
public sealed class MarkerStyle
{
    public ParcelStatus Status { get; }
    public DeliverySpeed Speed { get; }
    public string Color { get; }
    public ReadOnlyMemory<byte> Icon { get; }

    internal MarkerStyle(ParcelStatus status, DeliverySpeed speed, string color, byte[] icon) { /* ... */ }

    // What differs per marker is passed in and never stored.
    public string Draw(string parcelId, double latitude, double longitude)
        => string.Create(
            CultureInfo.InvariantCulture,
            $"[{Color}, {Speed}] {parcelId} at ({latitude:F4}, {longitude:F4})");
}
```

**The factory.** The same key always returns the same object. This is what makes the sharing happen:

```csharp
public sealed class MarkerStyleFactory
{
    private readonly ConcurrentDictionary<(ParcelStatus Status, DeliverySpeed Speed), MarkerStyle> _styles = new();

    public MarkerStyle GetStyle(ParcelStatus status, DeliverySpeed speed)
    {
        // ...reject undefined enum values

        return _styles.GetOrAdd((status, speed), key => CreateStyle(key.Status, key.Speed));
    }
}
```

**The context.** One per parcel. It holds the unique data and a **reference** to a shared style:

```csharp
public sealed class ParcelMarker
{
    public string ParcelId { get; }
    public double Latitude { get; }
    public double Longitude { get; }
    public MarkerStyle Style { get; private set; }

    public void ChangeStyle(MarkerStyle style)
        => Style = style ?? throw new ArgumentNullException(nameof(style));

    public string Draw() => Style.Draw(ParcelId, Latitude, Longitude);
}
```

**The client.** `DeliveryMap` keeps the markers and asks the factory for every style. When a status changes, the marker gets **another** style. The old one is never edited:

```csharp
public void UpdateStatus(string parcelId, ParcelStatus status)
{
    // ...find the marker

    marker.ChangeStyle(_styleFactory.GetStyle(status, marker.Style.Speed));
}
```

### Project Structure

```text
Flyweight/
├── Flyweight/                         # console app
│   ├── Models/          ParcelStatus, DeliverySpeed
│   ├── Icons/           IIconLoader, SimulatedIconLoader        (the expensive part)
│   ├── Styles/          MarkerStyle, MarkerStyleFactory         (what is shared)
│   ├── Map/             ParcelMarker, DeliveryMap               (what is unique)
│   └── Program.cs
├── Flyweight.Tests/                   # xUnit tests, hand-written fakes (no mocking library)
│   ├── Styles/          MarkerStyleTests, MarkerStyleFactoryTests
│   ├── Map/             ParcelMarkerTests, DeliveryMapTests
│   └── Fakes/           FakeIconLoader, CultureScope
└── README.md
```

`Flyweight` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Structural/Flyweight/Flyweight
dotnet test Structural/Flyweight/Flyweight.Tests
```

The demo waits for **Enter** at the end. It shows two parcels sharing a style, then one of them changing status, then the memory held by 10,000 markers with and without sharing. The megabytes are measured, so they can differ slightly on your machine. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═══════════════════════════════════════════╗
║  Flyweight Pattern: Delivery Map Markers  ║
╚═══════════════════════════════════════════╝

▶ Same status and speed: one shared style
────────────────────────────────────────
  Marker          : [Blue, Express] PKG-001 at (14.5995, 120.9842)
  Marker          : [Blue, Express] PKG-002 at (10.3157, 123.8854)
  Same style?     : True
  Styles created  : 1

▶ PKG-001 is delivered: it switches style, PKG-002 is untouched
────────────────────────────────────────
  Marker          : [Green, Express] PKG-001 at (14.5995, 120.9842)
  Marker          : [Blue, Express] PKG-002 at (10.3157, 123.8854)
  Same style?     : False
  Styles created  : 2

▶ Memory held by 10,000 markers
────────────────────────────────────────
  Approach         Styles  Memory
  ----------------------------------
  Without sharing  10000   40.7 MB
  With flyweight   5       0.9 MB


Press Enter to exit...
```

</details>

The last table shows 5 styles, not 10, because that part of the demo uses standard delivery only.

## 5. How It Works

```mermaid
classDiagram
    class DeliveryMap {
        +AddParcel(parcelId, latitude, longitude, status, speed) ParcelMarker
        +UpdateStatus(parcelId, status)
    }
    class ParcelMarker {
        +ParcelId string
        +Latitude double
        +Longitude double
        +Style MarkerStyle
        +ChangeStyle(style)
        +Draw() string
    }
    class MarkerStyleFactory {
        -styles ConcurrentDictionary
        +StyleCount int
        +GetStyle(status, speed) MarkerStyle
    }
    class MarkerStyle {
        +Status ParcelStatus
        +Speed DeliverySpeed
        +Color string
        +Icon ReadOnlyMemory~byte~
        +Draw(parcelId, latitude, longitude) string
    }
    class IIconLoader {
        <<interface>>
        +Load(status, speed) byte[]
    }
    class SimulatedIconLoader

    DeliveryMap *-- "many" ParcelMarker
    DeliveryMap --> MarkerStyleFactory : asks for styles
    ParcelMarker "many" --> "1" MarkerStyle : shares
    MarkerStyleFactory o-- "at most 10" MarkerStyle : caches
    MarkerStyleFactory --> IIconLoader : loads once per style
    IIconLoader <|.. SimulatedIconLoader
```

| Participant | Responsibility |
|---|---|
| `MarkerStyle` (flyweight) | Holds the shared, unchangeable data. Draws a marker from the unique values it is given. |
| `MarkerStyleFactory` (flyweight factory) | Creates each style once and returns the same instance for the same key. |
| `ParcelMarker` (context) | Holds the unique data and a reference to a shared style. |
| `DeliveryMap` (client) | Keeps the markers and gets every style from the factory. |
| `IIconLoader`, `SimulatedIconLoader` | Load an icon. A separate interface, so tests can count the loads. |
| `Program` | Runs the demo and measures the memory. |

**Flow**

```mermaid
sequenceDiagram
    participant Map as DeliveryMap
    participant Factory as MarkerStyleFactory
    participant Loader as IIconLoader

    Map->>Factory: GetStyle(InTransit, Express) for PKG-001
    Factory->>Loader: Load(InTransit, Express)
    Loader-->>Factory: icon bytes
    Factory-->>Map: new style, now cached
    Map->>Factory: GetStyle(InTransit, Express) for PKG-002
    Factory-->>Map: the same style, nothing loaded
```

1. The map asks the factory for the style of a status and speed.
2. The first time, the factory loads the icon, creates the style and stores it.
3. Every later request with the same status and speed gets the **same object** back.
4. The map creates a `ParcelMarker` with the unique data and that style.
5. `marker.Draw()` passes its own id and position to the shared style, which uses them and forgets them.
6. When the status changes, the marker points to another style. Other markers keep theirs.

**Design choices worth noting**

- **The flyweight is immutable.** Thousands of markers use the same object, so one change would show up on all of them. There are no setters, and the constructor copies the icon array so the loader cannot change it later.
- **Only the factory should create styles.** The constructor is `internal`, so code in other projects has to use the factory. A `new MarkerStyle(...)` elsewhere would silently skip the sharing.
- **The key contains exactly what the style depends on.** With the parcel id in the key, every parcel would get its own style and nothing would be shared. Without the speed, express parcels could get the standard icon.
- **The key is a tuple.** Tuples compare by value, so two separate `(InTransit, Express)` tuples find the same dictionary entry.
- **The cache cannot grow forever.** Undefined values such as `(ParcelStatus)99` are rejected, so there are never more than 10 styles.
- **The factory is safe to use from several threads.** With `GetOrAdd`, two threads may both load a missing icon, but only one style is stored and both receive it. The occasional extra load is accepted to keep the code simple.
- **A failed load is not cached.** If the icon is missing, the call throws and the next one tries again.
- **The factory is a normal object, not a static class.** The app creates one and passes it to every map. That gives the same sharing and keeps tests independent of each other.
- **Coordinates are formatted with the invariant culture**, so the text is `14.5995` on every server, never `14,5995`.

**Testing** uses xUnit with hand-written fakes. 41 test cases (each `[InlineData]` row counts). The tests were also checked by putting 23 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| Sharing | Same key gives the same instance and one load, every key has its own style, 1,000 parallel requests get one instance, 10,000 parcels use 10 styles and 10 loads, two maps with one factory share styles |
| Independence | Markers with the same style keep their own id and position, a status change affects one marker only, a style remembers nothing between draws |
| Immutability | Changing the loader's array does not change the style |
| Style content | The color of each status, decimal point on a comma-decimal culture |
| Factory failures | Undefined status or speed is rejected before anything is loaded, null or empty icon throws and the next call tries again, null loader |
| Marker and map rules | Position limits and `NaN`, blank ids, null style, duplicate parcel, unknown parcel, a failed update keeps the old style |

There is no test on the number of megabytes, because it depends on the runtime. The tests count instances and loads instead, which is what causes the saving.

## 6. When to Use It

Use it when **all** of these are true:

- The application holds **a very large number** of similar objects at the same time.
- Those objects use **a noticeable amount of memory**. Measure first.
- Much of their data is **the same** and can be separated from the unique part.
- The shared part can be **immutable**.

Typical examples: map pins, characters in a text editor, trees or bullets in a game, product icons in a large list.

Skip it when:

- There are only **a few objects**. The extra classes cost more than they save.
- **Almost every object is different.** There is nothing to share.
- The shared data is **tiny**. A reference takes 8 bytes on a 64-bit system, so sharing a single `int` saves nothing.
- The data is loaded slowly but only a few times. A simple **cache** is enough.

**Common pitfalls**

1. **A mutable flyweight.** Changing "one" marker's color changes thousands.
2. **Unique data inside the flyweight**, such as the parcel id. The last marker to write wins.
3. **Unique data in the key**, so every object gets its own "shared" instance.
4. **Going around the factory** with `new`.
5. **A key with unlimited values**, for example free text, so the cache becomes a memory leak.
6. **Optimizing without measuring.**

## 7. Pros and Cons

**Pros**

- **Much less memory** when many objects look alike: 40.7 MB became 0.9 MB in the demo.
- **Less loading:** each icon is loaded once, not once per marker.
- **Memory grows slowly:** one more parcel costs an id, a position and a reference.

**Cons**

- One class becomes several, and the reader has to know which data is where.
- The shared object can never be customized for a single user of it.
- The factory keeps its styles in memory for as long as it lives.
- No benefit, only extra code, when there are few objects.

**Known limits**

- **Icons are simulated.** Real ones come from files or the network, and loading would probably be `async`.
- **Styles are never removed.** That is fine for at most 10. A large or unlimited set of keys needs a cache that can evict entries.
- **`DeliveryMap` is not thread-safe.** Only the factory is.
- **`Draw` returns text** instead of drawing on a real map.

## 8. Alternatives

| Approach | Difference |
|---|---|
| One full object per marker | Simplest, and right for small numbers. Memory grows with every copy. |
| Singleton | **One** instance of a class. Flyweight has **one instance per key**, and exists to save memory. |
| Cache (`IMemoryCache`) | Saves **time**, and entries may expire. A flyweight saves **memory** while many objects hold the same instance. |
| Object pool (`ArrayPool<T>`) | Lends an object to **one user at a time**, who returns it. A flyweight is used by **many at once**, so it must be immutable. |
| Prototype | **Copies** an object. Flyweight avoids copies. |
| Factory Method | Decides **which class** to create. A flyweight factory decides **whether** to create at all. |
| `static readonly` fields | Good for a small, fixed set known when you write the code. The factory creates styles only when they are needed. |

Flyweight combines well with **Composite**: when a tree has thousands of leaves, the leaves can share their common data.

> **You already use this idea in .NET:** identical string literals in your code share one `string` object (string interning). It is safe for the same reason as here: strings are immutable.

## 9. Key Takeaways

- Split the data: **intrinsic** (same for many, shared) and **extrinsic** (unique, passed in).
- A shared object must be **immutable**.
- The **factory** guarantees sharing: same key, same instance.
- To change one object, point it to **another** flyweight. Never edit the shared one.
- Keep unique data out of the flyweight **and** out of its key.
- It is an **optimization**. Use it for large numbers of objects, and measure before and after.
- **Adapter translates. Decorator adds. Facade simplifies. Proxy guards. Composite nests. Bridge splits. Flyweight shares.**

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Flyweight](https://refactoring.guru/design-patterns/flyweight)
- [Microsoft Learn: `ConcurrentDictionary.GetOrAdd`](https://learn.microsoft.com/dotnet/api/system.collections.concurrent.concurrentdictionary-2.getoradd)
- [Microsoft Learn: `String.Intern`](https://learn.microsoft.com/dotnet/api/system.string.intern)
