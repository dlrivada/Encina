```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean             | Error           | StdDev         | Ratio  | RatioSD | Rank | Gen0    | Allocated | Alloc Ratio |
|------------------------------------------- |----------- |--------------- |------------ |------------ |-----------------:|----------------:|---------------:|-------:|--------:|-----:|--------:|----------:|------------:|
| &#39;Hash 100 rows&#39;                            | DefaultJob | Default        | Default     | Default     |    77,042.672 ns |     676.6751 ns |    632.9623 ns |  1.000 |    0.00 |    5 |  0.8545 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | DefaultJob | Default        | Default     | Default     |   835,155.986 ns |   6,218.0762 ns |  5,512.1626 ns | 10.841 |    0.11 |    6 |  7.8125 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | DefaultJob | Default        | Default     | Default     | 4,394,754.087 ns |   6,314.9398 ns |  4,930.2896 ns | 57.047 |    0.46 |    7 | 39.0625 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | DefaultJob | Default        | Default     | Default     |         9.901 ns |       0.0969 ns |      0.0809 ns |  0.000 |    0.00 |    2 |  0.0014 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | DefaultJob | Default        | Default     | Default     |         8.488 ns |       0.0500 ns |      0.0417 ns |  0.000 |    0.00 |    1 |       - |         - |       0.000 |
| Registry.GetConfiguration                  | DefaultJob | Default        | Default     | Default     |        10.034 ns |       0.0192 ns |      0.0160 ns |  0.000 |    0.00 |    2 |       - |         - |       0.000 |
| Registry.GetAllConfigurations              | DefaultJob | Default        | Default     | Default     |       129.144 ns |       0.8776 ns |      0.7328 ns |  0.002 |    0.00 |    4 |  0.0067 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | DefaultJob | Default        | Default     | Default     |        17.841 ns |       0.0262 ns |      0.0245 ns |  0.000 |    0.00 |    3 |       - |         - |       0.000 |
|                                            |            |                |             |             |                  |                 |                |        |         |      |         |           |             |
| &#39;Hash 100 rows&#39;                            | ShortRun   | 3              | 1           | 3           |    77,442.700 ns |   1,348.7765 ns |     73.9310 ns |  1.000 |    0.00 |    4 |  0.8545 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | ShortRun   | 3              | 1           | 3           |   836,857.369 ns |  12,909.4736 ns |    707.6118 ns | 10.806 |    0.01 |    5 |  7.8125 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | ShortRun   | 3              | 1           | 3           | 4,438,946.388 ns | 850,191.2279 ns | 46,601.8502 ns | 57.319 |    0.52 |    6 | 39.0625 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | ShortRun   | 3              | 1           | 3           |         9.859 ns |       1.5384 ns |      0.0843 ns |  0.000 |    0.00 |    1 |  0.0014 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | ShortRun   | 3              | 1           | 3           |         8.450 ns |       0.1493 ns |      0.0082 ns |  0.000 |    0.00 |    1 |       - |         - |       0.000 |
| Registry.GetConfiguration                  | ShortRun   | 3              | 1           | 3           |         9.998 ns |       0.0904 ns |      0.0050 ns |  0.000 |    0.00 |    1 |       - |         - |       0.000 |
| Registry.GetAllConfigurations              | ShortRun   | 3              | 1           | 3           |       130.967 ns |      14.5287 ns |      0.7964 ns |  0.002 |    0.00 |    3 |  0.0067 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | ShortRun   | 3              | 1           | 3           |        17.805 ns |       0.3110 ns |      0.0170 ns |  0.000 |    0.00 |    2 |       - |         - |       0.000 |
