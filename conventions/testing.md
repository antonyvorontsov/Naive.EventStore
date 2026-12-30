# Test design

Use xUnit v3 and Shouldly. Put tests first, then helpers and lifecycle methods. Keep test aggregates, events and converters in `Domains/{Domain}/` and setup, enrichers and database utilities in `Infrastructure/`.

- Use `{MethodName}_{Scenario}_{ExpectedResult}`. Separate conditions with underscores. In repository tests use `{MethodName}_{DomainName}_{StateUnderTest}_{ExpectedResult}`.
- Give every test separate `// Arrange`, `// Act` and `// Assert` sections. Prepare scenario data in the test. Hide DI setup and custom SQL behind named helpers.
- Split cases that require different steps. Use `Theory` and `InlineData` when only inputs and expected results change. Supply expectations directly.
- Cover conversion, registration and guards in unit tests. Use real PostgreSQL for SQL, rollback, concurrency, replay and partition routing.

## ✅ Do

```csharp
[Theory]
[InlineData(0, true)]
[InlineData(1, false)]
public void IsNew_ExpectedVersion_ReturnsTrueOnlyForZero(long value, bool expected)
{
    // Arrange
    var version = new StreamVersion(value);

    // Act
    var isNew = version.IsNew;

    // Assert
    isNew.ShouldBe(expected);
}
```

## ❌ Avoid

```csharp
[Theory]
[InlineData(0)]
[InlineData(1)]
public void TestVersion(long value)
{
    var version = new StreamVersion(value);
    version.IsNew.ShouldBe(version.Value == 0);
}
```

The second assertion reconstructs the implementation. A wrong assumption about what zero means can enter both production and test code.

## Aggregate behavior

Use Given–When–Then for aggregate unit tests. Replay committed events in `Given`, call one domain operation in `When`, and check state and pending events separately. Keep repository tests focused on persistence.

### ✅ Do

```csharp
// Arrange
var scenario = AggregateScenario<Cart, int>.Given(new CartCreated(42));

// Act
scenario.When(cart => cart.Delete());

// Assert
scenario.ThenAggregate(cart => cart.IsDeleted.ShouldBeTrue());
scenario.ThenEvents(events => events.Single().ShouldBeOfType<CartDeleted>().CartId.ShouldBe(42));
```

### ❌ Avoid

```csharp
var cart = new Cart { Id = 42, IsDeleted = true };
cart.Delete();
```

Setting fields directly bypasses replay and can create states that no event history could produce.
