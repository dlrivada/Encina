```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.07GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean             | Error          | StdDev         | Median           | Ratio  | RatioSD | Rank | Gen0    | Allocated | Alloc Ratio |
|------------------------------------------- |----------- |--------------- |------------ |------------ |-----------------:|---------------:|---------------:|-----------------:|-------:|--------:|-----:|--------:|----------:|------------:|
| &#39;Hash 100 rows&#39;                            | DefaultJob | Default        | Default     | Default     |    78,493.329 ns |    111.0049 ns |    103.8341 ns |    78,498.540 ns |  1.000 |    0.00 |    6 |  0.8545 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | DefaultJob | Default        | Default     | Default     |   837,104.701 ns |  2,649.6036 ns |  2,212.5390 ns |   836,798.194 ns | 10.665 |    0.03 |    7 |  7.8125 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | DefaultJob | Default        | Default     | Default     | 4,484,964.335 ns | 56,056.3023 ns | 52,435.1000 ns | 4,482,380.242 ns | 57.138 |    0.65 |    8 | 39.0625 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | DefaultJob | Default        | Default     | Default     |        10.444 ns |      0.1078 ns |      0.1009 ns |        10.473 ns |  0.000 |    0.00 |    3 |  0.0014 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | DefaultJob | Default        | Default     | Default     |         8.454 ns |      0.0233 ns |      0.0207 ns |         8.451 ns |  0.000 |    0.00 |    1 |       - |         - |       0.000 |
| Registry.GetConfiguration                  | DefaultJob | Default        | Default     | Default     |        10.049 ns |      0.0474 ns |      0.0420 ns |        10.025 ns |  0.000 |    0.00 |    2 |       - |         - |       0.000 |
| Registry.GetAllConfigurations              | DefaultJob | Default        | Default     | Default     |       132.654 ns |      0.6481 ns |      0.5412 ns |       132.814 ns |  0.002 |    0.00 |    5 |  0.0067 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | DefaultJob | Default        | Default     | Default     |        17.949 ns |      0.1809 ns |      0.1692 ns |        17.822 ns |  0.000 |    0.00 |    4 |       - |         - |       0.000 |
|                                            |            |                |             |             |                  |                |                |                  |        |         |      |         |           |             |
| &#39;Hash 100 rows&#39;                            | MediumRun  | 15             | 2           | 10          |    77,399.746 ns |    251.7182 ns |    352.8737 ns |    77,309.838 ns |  1.000 |    0.00 |    5 |  0.8545 |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | MediumRun  | 15             | 2           | 10          |   813,508.718 ns |  8,549.7928 ns | 11,703.0539 ns |   821,701.340 ns | 10.511 |    0.16 |    6 |  7.8125 |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | MediumRun  | 15             | 2           | 10          | 4,443,252.032 ns | 12,954.6820 ns | 18,160.6565 ns | 4,443,440.656 ns | 57.408 |    0.34 |    7 | 39.0625 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | MediumRun  | 15             | 2           | 10          |        10.395 ns |      0.2104 ns |      0.3084 ns |        10.429 ns |  0.000 |    0.00 |    2 |  0.0014 |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | MediumRun  | 15             | 2           | 10          |         8.444 ns |      0.0182 ns |      0.0255 ns |         8.438 ns |  0.000 |    0.00 |    1 |       - |         - |       0.000 |
| Registry.GetConfiguration                  | MediumRun  | 15             | 2           | 10          |        10.039 ns |      0.0400 ns |      0.0573 ns |        10.015 ns |  0.000 |    0.00 |    2 |       - |         - |       0.000 |
| Registry.GetAllConfigurations              | MediumRun  | 15             | 2           | 10          |       132.250 ns |      1.0395 ns |      1.5238 ns |       132.616 ns |  0.002 |    0.00 |    4 |  0.0067 |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | MediumRun  | 15             | 2           | 10          |        19.014 ns |      0.0869 ns |      0.1160 ns |        19.045 ns |  0.000 |    0.00 |    3 |       - |         - |       0.000 |
