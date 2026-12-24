```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.75GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean             | Error           | StdDev         | Median           | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------- |----------- |--------------- |------------ |------------ |-----------------:|----------------:|---------------:|-----------------:|-------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Hash 100 rows&#39;                            | DefaultJob | Default        | Default     | Default     |    53,365.356 ns |     892.8365 ns |    835.1599 ns |    53,046.166 ns |  1.000 |    0.00 |    6 | 0.1221 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | DefaultJob | Default        | Default     | Default     |   578,468.820 ns |   9,528.3510 ns |  8,912.8254 ns |   580,756.237 ns | 10.842 |    0.23 |    7 | 0.9766 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | DefaultJob | Default        | Default     | Default     | 3,129,690.601 ns |  45,184.1367 ns | 42,265.2695 ns | 3,121,186.590 ns | 58.660 |    1.17 |    8 | 7.8125 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | DefaultJob | Default        | Default     | Default     |        11.151 ns |       0.1551 ns |      0.1451 ns |        11.157 ns |  0.000 |    0.00 |    3 | 0.0003 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | DefaultJob | Default        | Default     | Default     |         7.994 ns |       0.1598 ns |      0.2078 ns |         7.849 ns |  0.000 |    0.00 |    1 |      - |         - |       0.000 |
| Registry.GetConfiguration                  | DefaultJob | Default        | Default     | Default     |         8.853 ns |       0.0501 ns |      0.0419 ns |         8.858 ns |  0.000 |    0.00 |    2 |      - |         - |       0.000 |
| Registry.GetAllConfigurations              | DefaultJob | Default        | Default     | Default     |        93.953 ns |       0.8696 ns |      0.7261 ns |        93.615 ns |  0.002 |    0.00 |    5 | 0.0013 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | DefaultJob | Default        | Default     | Default     |        14.967 ns |       0.1571 ns |      0.1470 ns |        15.020 ns |  0.000 |    0.00 |    4 |      - |         - |       0.000 |
|                                            |            |                |             |             |                  |                 |                |                  |        |         |      |        |           |             |
| &#39;Hash 100 rows&#39;                            | ShortRun   | 3              | 1           | 3           |    53,020.476 ns |   1,444.3161 ns |     79.1678 ns |    53,000.115 ns |  1.000 |    0.00 |    4 | 0.1221 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | ShortRun   | 3              | 1           | 3           |   597,822.164 ns | 168,773.4319 ns |  9,251.0413 ns |   601,171.078 ns | 11.275 |    0.15 |    5 | 0.9766 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | ShortRun   | 3              | 1           | 3           | 3,103,140.220 ns | 195,387.0928 ns | 10,709.8259 ns | 3,098,408.520 ns | 58.527 |    0.19 |    6 | 7.8125 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | ShortRun   | 3              | 1           | 3           |        12.512 ns |       0.7557 ns |      0.0414 ns |        12.498 ns |  0.000 |    0.00 |    2 | 0.0003 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | ShortRun   | 3              | 1           | 3           |         7.608 ns |       1.0068 ns |      0.0552 ns |         7.578 ns |  0.000 |    0.00 |    1 |      - |         - |       0.000 |
| Registry.GetConfiguration                  | ShortRun   | 3              | 1           | 3           |         8.906 ns |       1.1606 ns |      0.0636 ns |         8.885 ns |  0.000 |    0.00 |    1 |      - |         - |       0.000 |
| Registry.GetAllConfigurations              | ShortRun   | 3              | 1           | 3           |        94.926 ns |       1.9541 ns |      0.1071 ns |        94.901 ns |  0.002 |    0.00 |    3 | 0.0013 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | ShortRun   | 3              | 1           | 3           |        14.431 ns |       9.2945 ns |      0.5095 ns |        14.194 ns |  0.000 |    0.00 |    2 |      - |         - |       0.000 |
