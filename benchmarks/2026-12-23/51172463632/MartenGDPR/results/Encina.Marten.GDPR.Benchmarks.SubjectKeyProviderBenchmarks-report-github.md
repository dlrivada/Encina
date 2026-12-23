```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.85GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **177.81 ns** |    **19.41 ns** |  **1.064 ns** |  **0.96** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,397.95 ns | 1,619.35 ns | 88.762 ns | 18.28 |    0.42 |    3 | 0.0534 | 0.0458 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    91.74 ns |    15.45 ns |  0.847 ns |  0.49 |    0.00 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   185.91 ns |    14.97 ns |  0.820 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |             |             |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **173.21 ns** |    **13.51 ns** |  **0.741 ns** |  **0.85** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,622.72 ns | 1,134.44 ns | 62.183 ns | 17.86 |    0.32 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    89.18 ns |    28.13 ns |  1.542 ns |  0.44 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   202.87 ns |    42.79 ns |  2.346 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
