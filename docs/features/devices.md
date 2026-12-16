# Smart things

Smart things is a preview. To try it, tap your picture on Home and turn on **Beta**. Use a test device you own. A sensor reading and a command that changes a setting require different permissions.

## From a code to a device

[ThingRegistryOrchestratorService](../../NeuroAccessMaui/Services/ThingRegistries/ThingRegistryOrchestratorService.cs) handles claim, search and device reference links. Follow `OpenClaimDevice` to [ViewClaimThing](../../NeuroAccessMaui/UI/Pages/Things/ViewClaimThing) when a scanned code starts a claim. Use [MyThings](../../NeuroAccessMaui/UI/Pages/Things/MyThings) and [ViewThing](../../NeuroAccessMaui/UI/Pages/Things/ViewThing) for devices already associated with the account.

## Check an access request

| Request | Review the permission | Follow the operation |
| --- | --- | --- |
| Read sensor data | [CanRead](../../NeuroAccessMaui/UI/Pages/Things/CanRead) | [ReadSensor](../../NeuroAccessMaui/UI/Pages/Things/ReadSensor) |
| Change a setting | [CanControl](../../NeuroAccessMaui/UI/Pages/Things/CanControl) | [ControlForm](../../NeuroAccessMaui/UI/Pages/Things/ControlForm) |

Check [ThingAccess](../../NeuroAccessMaui/UI/Pages/Things/ThingAccess) for existing permissions. When changing the list of fields a user can grant, test both a request for specific names and one with no field list. The [access rules tests](../../tests/NeuroAccessMaui.UnitTests/Things/ThingAccessRulesTests.cs) cover which options to offer and which names to send back.

---

[All documentation](../README.md)
