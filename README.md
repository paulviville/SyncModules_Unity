# SyncModules - C#

C# port of [SyncModules](https://github.com/paulviville/SyncModules): modules holding a piece of state, synchronized between peers. Same API, same messages, so C# and JS clients can share an instance of SyncModules_Server.

Meant to be used as a git submodule, in Unity, Godot or a .NET project. There is no `.csproj` and no dependency (no System.Text.Json): the host project compiles the `.cs` files.

```csharp
var registry = new ModulesRegistry( payload => Send( payload ) ); // payloads to send to the other peers

var scalar = ( ScalarModule ) registry.AddModule( ScalarModule.ModuleType, Guid.NewGuid( ), sync: true )!;
Action unsubscribe = scalar.SetOnChange( ScalarModule.Commands.updateValue, data => Console.WriteLine( data ) );
scalar.UpdateValue( 3.5, true ); // true: also sent to the other peers

// received payloads, wrapped in an IPayload
registry.GetModule( payload.GetGuid( "moduleUUID" ) )?.Input( payload );
```

The library does no networking and no JSON:
- Received messages come in through `IPayload` (`Core/IPayload.cs`). Write an adapter over the JSON library of the host (System.Text.Json, Newtonsoft, Godot `Json`, ...). SyncModulesCs_Client has `JsonPayload`, over System.Text.Json.
- Sent payloads are plain objects (anonymous types, dictionaries, arrays). Serialize them without NaN: the server drops those messages.
- SyncModulesCs_Client has example `ClientNetwork` and `ClientManager` classes to connect to the server.

## Layout

Same folders as the JS SyncModules. Types are registered automatically (`ModuleTypes`, by reflection); mark a class `[SkipModuleRegistration]` to leave it out.

| Folder | Content |
|---|---|
| `Core/` | `ModuleCore`, `ModuleTypes`, `ModulesRegistry`, `IPayload`, `Clock` |
| `values/` | Boolean, Color, File, Note, Ping, Scalar, Switch, TextLog, Text, Trigger, Vector3 |
| `menu/` | Menu, Button, ColorPicker, Label, Selector, Slider, TextInput, Toggle |
| `objects/` | Avatar, BezierCurve, BezierPatch, Displays, GLTF, Image360, Image, Mesh, OCamera, OPrimitive, Object, Points, Primitive, Skeleton, Transform |
| `lights/` | Light (abstract), AmbientLight, DirectionalLight, PointLight, SpotLight |
| `audio/` | Audio, PositionalAudio |
| `legacy/` | Camera, Line |

42 types, as in JS SyncModules `fb44c28`. SwitchModule is deprecated: use BooleanModule ( ToggleModule in menus ). File, GLTF, Points, BezierCurve, BezierPatch, Primitive and Skeleton are JS legacy types, ported for wire compatibility.

Every module has tags: `AddTag( tag, sync )`, `RemoveTag( tag, sync )`, `HasTag( tag )`, `Tags`. Adding a present tag or removing a missing one does nothing. A tag that is not a string is ignored with a warning. `tags` is in the state only when not empty.

`Input` and `Output` go through `Decode( payload )` and `Encode( command, data )`: placeholders as in JS, for later changes of the data format. Override them in a subclass, not in the callers.

Time comes from `Clock.Now( )` (ms, as `Date.now( )`). Tests pin it with `Clock.Set( ( ) => 1000 )`, `Clock.Set( null )` restores the real clock.

## Differences with JS

- Change callbacks take `( data )` or `( data, change )`.
- UUIDs are `Guid`; the root and the registry UUID is `Guid.Empty`. An ATTACH_CAMERA with an invalid UUID is ignored.
- Conventions are those of three.js: quaternions are `[ x, y, z, w ]` (Unity: same order, but left handed, Z forward), Y is up, matrices are flat and column by column.
