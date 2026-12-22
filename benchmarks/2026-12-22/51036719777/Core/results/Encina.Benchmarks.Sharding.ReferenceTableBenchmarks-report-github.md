```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean             | Error           | StdDev         | Median           | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------- |----------- |--------------- |------------ |------------ |-----------------:|----------------:|---------------:|-----------------:|-------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Hash 100 rows&#39;                            | DefaultJob | Default        | Default     | Default     |    48,823.746 ns |     956.5896 ns |  1,243.8368 ns |    48,243.089 ns |  1.000 |    0.00 |    6 | 0.1221 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | DefaultJob | Default        | Default     | Default     |   517,363.947 ns |   3,799.6760 ns |  2,966.5371 ns |   516,979.829 ns | 10.603 |    0.26 |    7 | 0.9766 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | DefaultJob | Default        | Default     | Default     | 2,844,795.627 ns |  54,194.7288 ns | 55,653.9964 ns | 2,822,790.410 ns | 58.302 |    1.79 |    8 | 7.8125 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | DefaultJob | Default        | Default     | Default     |        10.583 ns |       0.1971 ns |      0.1539 ns |        10.536 ns |  0.000 |    0.00 |    3 | 0.0003 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | DefaultJob | Default        | Default     | Default     |         7.364 ns |       0.1265 ns |      0.1600 ns |         7.288 ns |  0.000 |    0.00 |    1 |      - |         - |       0.000 |
| Registry.GetConfiguration                  | DefaultJob | Default        | Default     | Default     |         8.212 ns |       0.1557 ns |      0.3386 ns |         8.038 ns |  0.000 |    0.00 |    2 |      - |         - |       0.000 |
| Registry.GetAllConfigurations              | DefaultJob | Default        | Default     | Default     |        92.276 ns |       1.8439 ns |      3.5963 ns |        91.048 ns |  0.002 |    0.00 |    5 | 0.0013 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | DefaultJob | Default        | Default     | Default     |        13.201 ns |       0.0481 ns |      0.0376 ns |        13.194 ns |  0.000 |    0.00 |    4 |      - |         - |       0.000 |
|                                            |            |                |             |             |                  |                 |                |                  |        |         |      |        |           |             |
| &#39;Hash 100 rows&#39;                            | ShortRun   | 3              | 1           | 3           |    48,105.297 ns |  27,813.6701 ns |  1,524.5611 ns |    47,231.222 ns |  1.000 |    0.00 |    4 | 0.1221 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | ShortRun   | 3              | 1           | 3           |   530,034.595 ns | 570,025.2372 ns | 31,245.0068 ns |   512,410.223 ns | 11.025 |    0.64 |    5 | 0.9766 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | ShortRun   | 3              | 1           | 3           | 3,205,887.858 ns | 753,692.2778 ns | 41,312.4171 ns | 3,189,665.148 ns | 66.687 |    1.95 |    6 | 7.8125 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | ShortRun   | 3              | 1           | 3           |        11.454 ns |       8.3817 ns |      0.4594 ns |        11.347 ns |  0.000 |    0.00 |    2 | 0.0003 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | ShortRun   | 3              | 1           | 3           |         6.965 ns |       3.6075 ns |      0.1977 ns |         6.870 ns |  0.000 |    0.00 |    1 |      - |         - |       0.000 |
| Registry.GetConfiguration                  | ShortRun   | 3              | 1           | 3           |         8.141 ns |       2.8623 ns |      0.1569 ns |         8.189 ns |  0.000 |    0.00 |    1 |      - |         - |       0.000 |
| Registry.GetAllConfigurations              | ShortRun   | 3              | 1           | 3           |        88.727 ns |      30.7746 ns |      1.6869 ns |        89.259 ns |  0.002 |    0.00 |    3 | 0.0013 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | ShortRun   | 3              | 1           | 3           |        13.489 ns |       6.2892 ns |      0.3447 ns |        13.492 ns |  0.000 |    0.00 |    2 |      - |         - |       0.000 |
