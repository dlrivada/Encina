```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean             | Error          | StdDev          | Median           | Ratio  | RatioSD | Rank | Gen0    | Allocated | Alloc Ratio |
|------------------------------------------- |----------- |--------------- |------------ |------------ |-----------------:|---------------:|----------------:|-----------------:|-------:|--------:|-----:|--------:|----------:|------------:|
| &#39;Hash 100 rows&#39;                            | DefaultJob | Default        | Default     | Default     |    79,401.756 ns |    809.9350 ns |     757.6137 ns |    79,029.717 ns |  1.000 |    0.00 |    5 |  0.8545 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | DefaultJob | Default        | Default     | Default     |   826,661.606 ns |  4,851.2073 ns |   4,537.8223 ns |   824,960.498 ns | 10.412 |    0.11 |    6 |  7.8125 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | DefaultJob | Default        | Default     | Default     | 4,849,851.983 ns | 16,053.6171 ns |  12,533.6083 ns | 4,850,642.855 ns | 61.085 |    0.58 |    7 | 39.0625 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | DefaultJob | Default        | Default     | Default     |        10.215 ns |      0.2013 ns |       0.1785 ns |        10.130 ns |  0.000 |    0.00 |    2 |  0.0014 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | DefaultJob | Default        | Default     | Default     |         8.785 ns |      0.0167 ns |       0.0130 ns |         8.784 ns |  0.000 |    0.00 |    1 |       - |         - |       0.000 |
| Registry.GetConfiguration                  | DefaultJob | Default        | Default     | Default     |        10.319 ns |      0.0299 ns |       0.0233 ns |        10.314 ns |  0.000 |    0.00 |    2 |       - |         - |       0.000 |
| Registry.GetAllConfigurations              | DefaultJob | Default        | Default     | Default     |       124.341 ns |      1.3282 ns |       1.1774 ns |       124.573 ns |  0.002 |    0.00 |    4 |  0.0067 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | DefaultJob | Default        | Default     | Default     |        17.895 ns |      0.1753 ns |       0.1640 ns |        17.796 ns |  0.000 |    0.00 |    3 |       - |         - |       0.000 |
|                                            |            |                |             |             |                  |                |                 |                  |        |         |      |         |           |             |
| &#39;Hash 100 rows&#39;                            | MediumRun  | 15             | 2           | 10          |    77,992.527 ns |  2,463.0677 ns |   3,452.8772 ns |    80,966.236 ns |  1.000 |    0.00 |    5 |  0.8545 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | MediumRun  | 15             | 2           | 10          |   821,296.889 ns |  8,544.3485 ns |  11,695.6016 ns |   827,375.640 ns | 10.550 |    0.48 |    6 |  7.8125 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | MediumRun  | 15             | 2           | 10          | 4,519,755.071 ns | 69,209.2026 ns | 101,445.9602 ns | 4,579,505.703 ns | 58.061 |    2.84 |    7 | 39.0625 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | MediumRun  | 15             | 2           | 10          |        10.235 ns |      0.0677 ns |       0.0992 ns |        10.248 ns |  0.000 |    0.00 |    2 |  0.0014 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | MediumRun  | 15             | 2           | 10          |         8.894 ns |      0.0794 ns |       0.1113 ns |         8.941 ns |  0.000 |    0.00 |    1 |       - |         - |       0.000 |
| Registry.GetConfiguration                  | MediumRun  | 15             | 2           | 10          |        10.326 ns |      0.0209 ns |       0.0287 ns |        10.321 ns |  0.000 |    0.00 |    2 |       - |         - |       0.000 |
| Registry.GetAllConfigurations              | MediumRun  | 15             | 2           | 10          |       119.735 ns |      0.4545 ns |       0.6371 ns |       119.644 ns |  0.002 |    0.00 |    4 |  0.0067 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | MediumRun  | 15             | 2           | 10          |        17.787 ns |      0.0175 ns |       0.0245 ns |        17.786 ns |  0.000 |    0.00 |    3 |       - |         - |       0.000 |
