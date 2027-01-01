# Third-Party Notices

This project includes or derives from MIT-licensed CS2 UI binding helper code.

## UI binding helper code

Files:
- `AllSpeedLimits/Extensions/EnumReader.cs`
- `AllSpeedLimits/Extensions/ExtendedInfoSectionBase.cs`
- `AllSpeedLimits/Extensions/ExtendedUISystemBase.cs`
- `AllSpeedLimits/Extensions/GenericUIReader.cs`
- `AllSpeedLimits/Extensions/GenericUIWriter.cs`
- `AllSpeedLimits/Extensions/ValueBindingHelper.cs`
- `AllSpeedLimits/Extensions/ReflectionExtensions.cs`

Upstream sources and attribution history:
- [yenyang / Tree Controller](https://github.com/yenyang/Tree_Controller)
- [Luca Rager / CS2-LucaModsCommon](https://github.com/lucarager/CS2-LucaModsCommon)

The local files have been modified for Adjust All Speed Limits.

## Global pathway speed controls

`AllSpeedLimits/Systems/Runtime/GlobalPathSpeedSystem.cs` adapts pathway-prefab,
composition and runtime-lane scaling from
[River-Mochi / CS2-Bikes-Paths](https://github.com/River-Mochi/CS2-Bikes-Paths),
licensed under the MIT License. Copyright (c) 2026 River-Mochi.

`AllSpeedLimits/Systems/Runtime/BicycleSpeedSystem.cs` also adapts the bicycle
prefab maximum-speed, acceleration and braking tuning from CS2-Bikes-Paths.

The personal vehicle status snapshot, cached Options rows, localization helper,
and hidden-car diagnostic report also adapt MIT-licensed CS2-Bikes-Paths code.

The bicycle/car instance and citizen vehicle eligibility diagnostics also adapt
MIT-licensed CS2-Bikes-Paths code.

## Roadside prop culling filter

`AllSpeedLimits/Systems/Rendering/RoadPropRenderFilterSystem.cs` uses the technique of
clearing `NearCamera` on the culling system's change list, learned from
[NO MORE SIGNS](https://github.com/zacumyou/NO-MORE-SIGNS) (MIT), whose render filter is
adapted from [NoSpeedLimitMarkings](https://github.com/anonymousprime2020/NoSpeedLimitMarkings)
(MIT). The ASL systems, object classification, ownership rules, redraw queue and street
light filter were written for ASL.

## MIT License

Copyright (c) 2024 yenyang

Copyright (c) 2026 Luca Rager

Copyright (c) 2026 River-Mochi

Copyright (c) 2026 zacumyou

Copyright (c) 2026 No Speed Limit Marking Decals contributors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
