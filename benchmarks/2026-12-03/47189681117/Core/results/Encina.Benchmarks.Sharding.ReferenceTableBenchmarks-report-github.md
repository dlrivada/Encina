```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.76GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.37 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean             | Error           | StdDev         | Ratio  | RatioSD | Rank | Gen0    | Allocated | Alloc Ratio |
|------------------------------------------- |----------- |--------------- |------------ |------------ |-----------------:|----------------:|---------------:|-------:|--------:|-----:|--------:|----------:|------------:|
| &#39;Hash 100 rows&#39;                            | DefaultJob | Default        | Default     | Default     |    77,562.055 ns |     333.1516 ns |    295.3302 ns |  1.000 |    0.00 |    5 |  0.8545 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | DefaultJob | Default        | Default     | Default     |   824,098.054 ns |   1,587.1869 ns |  1,239.1711 ns | 10.625 |    0.04 |    6 |  7.8125 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | DefaultJob | Default        | Default     | Default     | 4,451,912.879 ns |  27,809.6765 ns | 24,652.5539 ns | 57.399 |    0.37 |    7 | 39.0625 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | DefaultJob | Default        | Default     | Default     |         9.775 ns |       0.0963 ns |      0.0901 ns |  0.000 |    0.00 |    2 |  0.0014 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | DefaultJob | Default        | Default     | Default     |         8.469 ns |       0.0509 ns |      0.0476 ns |  0.000 |    0.00 |    1 |       - |         - |       0.000 |
| Registry.GetConfiguration                  | DefaultJob | Default        | Default     | Default     |        10.045 ns |       0.0450 ns |      0.0421 ns |  0.000 |    0.00 |    2 |       - |         - |       0.000 |
| Registry.GetAllConfigurations              | DefaultJob | Default        | Default     | Default     |       129.271 ns |       1.0959 ns |      1.0251 ns |  0.002 |    0.00 |    4 |  0.0067 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | DefaultJob | Default        | Default     | Default     |        17.817 ns |       0.0169 ns |      0.0132 ns |  0.000 |    0.00 |    3 |       - |         - |       0.000 |
|                                            |            |                |             |             |                  |                 |                |        |         |      |         |           |             |
| &#39;Hash 100 rows&#39;                            | ShortRun   | 3              | 1           | 3           |    78,031.619 ns |   6,091.9159 ns |    333.9185 ns |  1.000 |    0.00 |    4 |  0.8545 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | ShortRun   | 3              | 1           | 3           |   810,604.774 ns |  60,002.8973 ns |  3,288.9613 ns | 10.388 |    0.05 |    5 |  7.8125 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | ShortRun   | 3              | 1           | 3           | 4,370,082.047 ns | 671,483.0229 ns | 36,806.2505 ns | 56.005 |    0.46 |    6 | 39.0625 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | ShortRun   | 3              | 1           | 3           |         9.842 ns |       0.5603 ns |      0.0307 ns |  0.000 |    0.00 |    1 |  0.0014 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | ShortRun   | 3              | 1           | 3           |         8.473 ns |       0.4558 ns |      0.0250 ns |  0.000 |    0.00 |    1 |       - |         - |       0.000 |
| Registry.GetConfiguration                  | ShortRun   | 3              | 1           | 3           |        10.072 ns |       0.2587 ns |      0.0142 ns |  0.000 |    0.00 |    1 |       - |         - |       0.000 |
| Registry.GetAllConfigurations              | ShortRun   | 3              | 1           | 3           |       125.898 ns |      21.9888 ns |      1.2053 ns |  0.002 |    0.00 |    3 |  0.0067 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | ShortRun   | 3              | 1           | 3           |        17.930 ns |       3.0664 ns |      0.1681 ns |  0.000 |    0.00 |    2 |       - |         - |       0.000 |
