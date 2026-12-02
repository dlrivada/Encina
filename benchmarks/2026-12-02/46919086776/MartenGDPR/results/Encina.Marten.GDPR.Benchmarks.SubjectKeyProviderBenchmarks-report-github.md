```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean       | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |-----------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **222.8 ns** |    **22.91 ns** |   **1.26 ns** |  **0.99** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,760.0 ns | 3,687.90 ns | 202.15 ns | 16.68 |    0.80 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |   112.1 ns |    11.29 ns |   0.62 ns |  0.50 |    0.01 |    1 | 0.0062 |      - |     104 B |        0.33 |
| GetExistingKey         | 10           |   225.4 ns |    58.22 ns |   3.19 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |            |             |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **224.4 ns** |   **101.55 ns** |   **5.57 ns** |  **0.90** |    **0.03** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,508.5 ns | 1,350.70 ns |  74.04 ns | 14.07 |    0.36 |    3 | 0.0534 | 0.0458 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |   109.0 ns |     6.93 ns |   0.38 ns |  0.44 |    0.01 |    1 | 0.0062 |      - |     104 B |        0.33 |
| GetExistingKey         | 100          |   249.4 ns |    94.20 ns |   5.16 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
