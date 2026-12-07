```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.33 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean       | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |-----------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **230.3 ns** |  **14.06 ns** |  **0.77 ns** |  **1.01** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,411.7 ns | 946.81 ns | 51.90 ns | 14.90 |    0.22 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |   115.0 ns |  10.98 ns |  0.60 ns |  0.50 |    0.00 |    1 | 0.0062 |      - |     104 B |        0.33 |
| GetExistingKey         | 10           |   229.0 ns |  29.21 ns |  1.60 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |            |           |          |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **224.6 ns** |  **33.64 ns** |  **1.84 ns** |  **0.98** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,431.4 ns | 369.25 ns | 20.24 ns | 14.92 |    0.08 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |   114.8 ns |  28.48 ns |  1.56 ns |  0.50 |    0.01 |    1 | 0.0062 |      - |     104 B |        0.33 |
| GetExistingKey         | 100          |   230.0 ns |   3.81 ns |  0.21 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
