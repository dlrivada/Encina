```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.81GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean             | Error           | StdDev         | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------- |----------- |--------------- |------------ |------------ |-----------------:|----------------:|---------------:|-------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Hash 100 rows&#39;                            | DefaultJob | Default        | Default     | Default     |    51,421.869 ns |     924.4843 ns |    819.5313 ns |  1.000 |    0.00 |    6 | 0.1221 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | DefaultJob | Default        | Default     | Default     |   540,887.879 ns |  10,515.8634 ns |  9,322.0390 ns | 10.521 |    0.24 |    7 | 0.9766 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | DefaultJob | Default        | Default     | Default     | 3,018,391.528 ns |  39,564.6369 ns | 37,008.7860 ns | 58.712 |    1.14 |    8 | 7.8125 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | DefaultJob | Default        | Default     | Default     |        11.943 ns |       0.1955 ns |      0.1733 ns |  0.000 |    0.00 |    3 | 0.0003 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | DefaultJob | Default        | Default     | Default     |         7.572 ns |       0.1484 ns |      0.2266 ns |  0.000 |    0.00 |    1 |      - |         - |       0.000 |
| Registry.GetConfiguration                  | DefaultJob | Default        | Default     | Default     |         8.639 ns |       0.1199 ns |      0.1122 ns |  0.000 |    0.00 |    2 |      - |         - |       0.000 |
| Registry.GetAllConfigurations              | DefaultJob | Default        | Default     | Default     |        94.403 ns |       1.8676 ns |      2.2936 ns |  0.002 |    0.00 |    5 | 0.0013 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | DefaultJob | Default        | Default     | Default     |        13.955 ns |       0.2599 ns |      0.2669 ns |  0.000 |    0.00 |    4 |      - |         - |       0.000 |
|                                            |            |                |             |             |                  |                 |                |        |         |      |        |           |             |
| &#39;Hash 100 rows&#39;                            | ShortRun   | 3              | 1           | 3           |    51,330.973 ns |  22,720.5138 ns |  1,245.3880 ns |  1.000 |    0.00 |    5 | 0.1221 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | ShortRun   | 3              | 1           | 3           |   555,287.465 ns | 184,763.0314 ns | 10,127.4852 ns | 10.822 |    0.29 |    6 | 0.9766 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | ShortRun   | 3              | 1           | 3           | 2,973,301.038 ns | 631,055.0662 ns | 34,590.2577 ns | 57.947 |    1.36 |    7 | 7.8125 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | ShortRun   | 3              | 1           | 3           |        11.317 ns |       1.8115 ns |      0.0993 ns |  0.000 |    0.00 |    2 | 0.0003 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | ShortRun   | 3              | 1           | 3           |         7.496 ns |       0.8001 ns |      0.0439 ns |  0.000 |    0.00 |    1 |      - |         - |       0.000 |
| Registry.GetConfiguration                  | ShortRun   | 3              | 1           | 3           |         8.666 ns |       1.8258 ns |      0.1001 ns |  0.000 |    0.00 |    1 |      - |         - |       0.000 |
| Registry.GetAllConfigurations              | ShortRun   | 3              | 1           | 3           |        91.351 ns |       7.8024 ns |      0.4277 ns |  0.002 |    0.00 |    4 | 0.0013 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | ShortRun   | 3              | 1           | 3           |        14.425 ns |       3.9987 ns |      0.2192 ns |  0.000 |    0.00 |    3 |      - |         - |       0.000 |
