```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.90GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.94 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean             | Error             | StdDev          | Median           | Ratio  | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |----------- |--------------- |------------ |------------ |-----------------:|------------------:|----------------:|-----------------:|-------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Hash 100 rows&#39;                            | DefaultJob | Default        | Default     | Default     |    49,026.338 ns |       717.9989 ns |     671.6166 ns |    49,189.629 ns |  1.000 |    0.00 |    6 |  0.8545 |      - |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | DefaultJob | Default        | Default     | Default     |   518,719.784 ns |     6,293.9898 ns |   5,887.4019 ns |   518,160.856 ns | 10.582 |    0.18 |    7 |  7.8125 |      - |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | DefaultJob | Default        | Default     | Default     | 2,822,334.672 ns |    55,805.9639 ns | 125,963.3700 ns | 2,867,527.316 ns | 57.578 |    2.66 |    8 | 39.0625 | 7.8125 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | DefaultJob | Default        | Default     | Default     |         8.569 ns |         0.1406 ns |       0.1246 ns |         8.575 ns |  0.000 |    0.00 |    3 |  0.0014 |      - |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | DefaultJob | Default        | Default     | Default     |         5.941 ns |         0.0300 ns |       0.0281 ns |         5.937 ns |  0.000 |    0.00 |    1 |       - |      - |         - |       0.000 |
| Registry.GetConfiguration                  | DefaultJob | Default        | Default     | Default     |         6.773 ns |         0.0995 ns |       0.0931 ns |         6.749 ns |  0.000 |    0.00 |    2 |       - |      - |         - |       0.000 |
| Registry.GetAllConfigurations              | DefaultJob | Default        | Default     | Default     |        81.007 ns |         0.4336 ns |       0.3621 ns |        81.073 ns |  0.002 |    0.00 |    5 |  0.0067 |      - |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | DefaultJob | Default        | Default     | Default     |        12.688 ns |         0.1760 ns |       0.1646 ns |        12.750 ns |  0.000 |    0.00 |    4 |       - |      - |         - |       0.000 |
|                                            |            |                |             |             |                  |                   |                 |                  |        |         |      |         |        |           |             |
| &#39;Hash 100 rows&#39;                            | ShortRun   | 3              | 1           | 3           |    48,707.958 ns |    12,632.2602 ns |     692.4168 ns |    48,361.467 ns |  1.000 |    0.00 |    5 |  0.8545 |      - |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | ShortRun   | 3              | 1           | 3           |   548,030.262 ns |   202,959.3745 ns |  11,124.8882 ns |   544,106.657 ns | 11.253 |    0.24 |    6 |  7.8125 |      - |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | ShortRun   | 3              | 1           | 3           | 2,817,875.038 ns | 1,591,294.3668 ns |  87,224.2142 ns | 2,777,872.426 ns | 57.860 |    1.70 |    7 | 39.0625 | 7.8125 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | ShortRun   | 3              | 1           | 3           |         8.439 ns |         7.8656 ns |       0.4311 ns |         8.302 ns |  0.000 |    0.00 |    2 |  0.0014 |      - |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | ShortRun   | 3              | 1           | 3           |         5.863 ns |         0.9552 ns |       0.0524 ns |         5.833 ns |  0.000 |    0.00 |    1 |       - |      - |         - |       0.000 |
| Registry.GetConfiguration                  | ShortRun   | 3              | 1           | 3           |         7.313 ns |         5.3553 ns |       0.2935 ns |         7.250 ns |  0.000 |    0.00 |    2 |       - |      - |         - |       0.000 |
| Registry.GetAllConfigurations              | ShortRun   | 3              | 1           | 3           |        96.044 ns |         9.2306 ns |       0.5060 ns |        96.277 ns |  0.002 |    0.00 |    4 |  0.0067 |      - |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | ShortRun   | 3              | 1           | 3           |        11.756 ns |         2.3435 ns |       0.1285 ns |        11.719 ns |  0.000 |    0.00 |    3 |       - |      - |         - |       0.000 |
