# bam.theme

A brand's theme values and the checks that keep them safe, shared by a website and its phone app.

## Overview

`bam.theme` holds values and checks only: no Razor, ASP.NET Core or MAUI types. A site serves its theme as CSS
custom properties; a phone app reads the same values from its settings, so the two can't drift.

Design: [threeheadz-tracker#103](https://github.com/BryanApellanes/threeheadz-tracker/issues/103) (white-label social
app, slice 4). Story: [bamtk#549](https://github.com/BryanApellanes/bamtk/issues/549).
