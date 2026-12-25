```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean             | Error          | StdDev         | Median           | Ratio  | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |----------- |--------------- |------------ |------------ |-----------------:|---------------:|---------------:|-----------------:|-------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Hash 100 rows&#39;                            | DefaultJob | Default        | Default     | Default     |    55,673.288 ns |    190.6564 ns |    169.0120 ns |    55,610.221 ns |  1.000 |    0.00 |    6 |  0.8545 |      - |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | DefaultJob | Default        | Default     | Default     |   597,749.539 ns |  1,253.6669 ns |  1,046.8686 ns |   598,039.903 ns | 10.737 |    0.04 |    7 |  7.8125 |      - |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | DefaultJob | Default        | Default     | Default     | 3,236,140.990 ns | 25,558.4601 ns | 22,656.9092 ns | 3,227,621.859 ns | 58.128 |    0.43 |    8 | 39.0625 | 7.8125 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | DefaultJob | Default        | Default     | Default     |         9.269 ns |      0.1796 ns |      0.1996 ns |         9.311 ns |  0.000 |    0.00 |    3 |  0.0014 |      - |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | DefaultJob | Default        | Default     | Default     |         6.864 ns |      0.0050 ns |      0.0039 ns |         6.863 ns |  0.000 |    0.00 |    1 |       - |      - |         - |       0.000 |
| Registry.GetConfiguration                  | DefaultJob | Default        | Default     | Default     |         8.509 ns |      0.0556 ns |      0.0493 ns |         8.505 ns |  0.000 |    0.00 |    2 |       - |      - |         - |       0.000 |
| Registry.GetAllConfigurations              | DefaultJob | Default        | Default     | Default     |       100.142 ns |      0.4797 ns |      0.4252 ns |       100.040 ns |  0.002 |    0.00 |    5 |  0.0067 |      - |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | DefaultJob | Default        | Default     | Default     |        14.004 ns |      0.0553 ns |      0.0432 ns |        13.978 ns |  0.000 |    0.00 |    4 |       - |      - |         - |       0.000 |
|                                            |            |                |             |             |                  |                |                |                  |        |         |      |         |        |           |             |
| &#39;Hash 100 rows&#39;                            | MediumRun  | 15             | 2           | 10          |    55,532.669 ns |    154.8011 ns |    222.0112 ns |    55,574.686 ns |  1.000 |    0.00 |    6 |  0.8545 |      - |   14544 B |       1.000 |
| &#39;Hash 1000 rows&#39;                           | MediumRun  | 15             | 2           | 10          |   593,502.084 ns |  5,647.7773 ns |  7,917.3956 ns |   587,699.230 ns | 10.688 |    0.15 |    7 |  7.8125 |      - |  140544 B |       9.663 |
| &#39;Hash 5000 rows&#39;                           | MediumRun  | 15             | 2           | 10          | 3,192,863.378 ns | 16,243.9967 ns | 23,296.6565 ns | 3,192,801.453 ns | 57.496 |    0.47 |    8 | 39.0625 | 7.8125 |  700544 B |      48.167 |
| &#39;Hash empty collection&#39;                    | MediumRun  | 15             | 2           | 10          |         9.706 ns |      0.4639 ns |      0.6943 ns |         9.433 ns |  0.000 |    0.00 |    3 |  0.0014 |      - |      24 B |       0.002 |
| &#39;Registry.IsRegistered (hit)&#39;              | MediumRun  | 15             | 2           | 10          |         6.844 ns |      0.0063 ns |      0.0084 ns |         6.842 ns |  0.000 |    0.00 |    1 |       - |      - |         - |       0.000 |
| Registry.GetConfiguration                  | MediumRun  | 15             | 2           | 10          |         8.481 ns |      0.0347 ns |      0.0498 ns |         8.500 ns |  0.000 |    0.00 |    2 |       - |      - |         - |       0.000 |
| Registry.GetAllConfigurations              | MediumRun  | 15             | 2           | 10          |       101.702 ns |      1.8141 ns |      2.7153 ns |       102.105 ns |  0.002 |    0.00 |    5 |  0.0067 |      - |     112 B |       0.008 |
| &#39;EntityMetadataCache.GetOrCreate (cached)&#39; | MediumRun  | 15             | 2           | 10          |        13.988 ns |      0.0094 ns |      0.0129 ns |        13.984 ns |  0.000 |    0.00 |    4 |       - |      - |         - |       0.000 |
