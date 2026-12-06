```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.2 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                 | SubjectCount | Mean       | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |-----------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **225.3 ns** |   **2.42 ns** |   **3.55 ns** |  **0.97** |    **0.04** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,743.1 ns |  86.71 ns | 124.36 ns | 16.07 |    0.77 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |   116.1 ns |   2.04 ns |   3.00 ns |  0.50 |    0.02 |    1 | 0.0062 |      - |     104 B |        0.33 |
| GetExistingKey         | 10           |   233.2 ns |   5.58 ns |   8.35 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |            |           |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **224.5 ns** |   **2.37 ns** |   **3.55 ns** |  **0.98** |    **0.02** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,732.8 ns | 104.21 ns | 149.45 ns | 16.32 |    0.72 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |   110.8 ns |   0.61 ns |   0.90 ns |  0.48 |    0.01 |    1 | 0.0062 |      - |     104 B |        0.33 |
| GetExistingKey         | 100          |   228.8 ns |   3.06 ns |   4.58 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
