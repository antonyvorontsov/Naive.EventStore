# Naive.EventStore

An event store keeps the history of changes from which an application can reconstruct an aggregate's state.

## Language

**Aggregate**:
The part of a domain model that makes decisions and enforces business rules as a unit.

**Event**:
A fact about a change that has already occurred in the domain.

**Occurrence time**:
The instant a domain event happened. An event may be recorded in the store later.

**Event type name**:
The stable name used to identify the kind of event in a stream. Earlier names may remain valid for reading historical events.

**Pending event**:
An event that has changed the aggregate's in-memory state and still awaits a successful append.

**Replay**:
The reconstruction of aggregate state by applying recorded events in order. Replayed events never become pending events.

**Historical state**:
The state of an aggregate after replay through a specified event number, inclusive.

**Stream**:
An ordered history of events for a single aggregate.
_Avoid_: Topic, subscription

**Stream ID**:
The stable identifier of a stream within an event store. Different aggregates must have distinct stream IDs even when their local identifiers coincide.

**Event number**:
The position of an event within its stream. Numbers start at one and increase by one with each event.

**Stream version**:
The number of the last recorded event in a stream. Before the first event, the version is zero.

**Expected version**:
The stream version that a writer assumes when appending events. A mismatch means the writer's view of the stream is out of date.

**Append**:
An operation that adds a batch of events to the end of one stream. Either the entire batch becomes part of the history or the history stays unchanged.

**Snapshot**:
An optional copy of an aggregate's state at a particular stream version. Replaying subsequent events brings that state up to date.
_Avoid_: Read model

**Event metadata**:
Context recorded alongside an event, such as the identity of the actor who initiated the change.
