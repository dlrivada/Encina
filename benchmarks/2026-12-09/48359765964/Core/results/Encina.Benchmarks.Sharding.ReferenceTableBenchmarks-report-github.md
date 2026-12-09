```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean             | Error           | StdDev         | Ratio  | RatioSD | Rank | Gen0    | Allocated | Alloc Ratio |
|------------------------------------------- |----------- |--------------- |------------ |------------ |-----------------:|----------------:|---------------:|-------:|--------:|-----:|--------:|----------:|------------:|
| &#39;Hash 100 rows&#39;                            | DefaultJob | Default        | Default     | Default     |    78,367.183 ns |     363.6303 ns |    322.3488 ns |  1.000 |    0.00 |    5 |  0.8545 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | DefaultJob | Default        | Default     | Default     |   822,962.920 ns |   6,853.8804 ns |  6,411.1239 ns | 10.502 |    0.09 |    6 |  7.8125 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | DefaultJob | Default        | Default     | Default     | 4,442,196.245 ns |  65,106.6308 ns | 60,900.7829 ns | 56.685 |    0.79 |    7 | 39.0625 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | DefaultJob | Default        | Default     | Default     |        10.646 ns |       0.2127 ns |      0.2089 ns |  0.000 |    0.00 |    2 |  0.0014 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | DefaultJob | Default        | Default     | Default     |         8.791 ns |       0.0297 ns |      0.0248 ns |  0.000 |    0.00 |    1 |       - |         - |       0.000 |
| Registry.GetConfiguration                  | DefaultJob | Default        | Default     | Default     |        10.316 ns |       0.0148 ns |      0.0124 ns |  0.000 |    0.00 |    2 |       - |         - |       0.000 |
| Registry.GetAllConfigurations              | DefaultJob | Default        | Default     | Default     |       125.494 ns |       1.0284 ns |      0.9117 ns |  0.002 |    0.00 |    4 |  0.0067 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | DefaultJob | Default        | Default     | Default     |        17.918 ns |       0.1455 ns |      0.1361 ns |  0.000 |    0.00 |    3 |       - |         - |       0.000 |
|                                            |            |                |             |             |                  |                 |                |        |         |      |         |           |             |
| &#39;Hash 100 rows&#39;                            | ShortRun   | 3              | 1           | 3           |    76,667.987 ns |   2,724.0192 ns |    149.3127 ns |  1.000 |    0.00 |    4 |  0.8545 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | ShortRun   | 3              | 1           | 3           |   812,130.528 ns |  47,700.2982 ns |  2,614.6143 ns | 10.593 |    0.03 |    5 |  7.8125 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | ShortRun   | 3              | 1           | 3           | 4,353,746.654 ns | 132,190.0287 ns |  7,245.7816 ns | 56.787 |    0.13 |    6 | 39.0625 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | ShortRun   | 3              | 1           | 3           |        10.319 ns |       1.0521 ns |      0.0577 ns |  0.000 |    0.00 |    1 |  0.0014 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | ShortRun   | 3              | 1           | 3           |         8.735 ns |       0.1562 ns |      0.0086 ns |  0.000 |    0.00 |    1 |       - |         - |       0.000 |
| Registry.GetConfiguration                  | ShortRun   | 3              | 1           | 3           |        10.326 ns |       0.1996 ns |      0.0109 ns |  0.000 |    0.00 |    1 |       - |         - |       0.000 |
| Registry.GetAllConfigurations              | ShortRun   | 3              | 1           | 3           |       128.622 ns |       9.6126 ns |      0.5269 ns |  0.002 |    0.00 |    3 |  0.0067 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | ShortRun   | 3              | 1           | 3           |        17.780 ns |       0.3105 ns |      0.0170 ns |  0.000 |    0.00 |    2 |       - |         - |       0.000 |
